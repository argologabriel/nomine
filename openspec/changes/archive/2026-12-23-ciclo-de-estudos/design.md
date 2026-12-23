# Design

## Context

Veja `proposal.md` (seção *Why*) para a motivação de negócio. No estado atual da aplicação:
- `PreferenciaEstudo` já persiste `ModoDisponibilidade` (`TotalSemanal` ou `PorDiaDaSemana`) e mantém `HorasSemanaisTotais` sincronizado com a soma dos dias (iniciando em `0m` antes da primeira configuração).
- `Concurso` possui `Ativo` e `UsuarioId`; `Materia` possui `ConcursoId`, `Nome`, `Sigla`, `Peso` (`1..5`) e `Ordem`; `Topico` modela até 3 níveis via `TopicoPaiId` (`DeleteBehavior.Restrict`).
- `EditalVerticalizadoRepository.ExcluirMateriaAsync` e `ListarConcursosRepository.ExcluirAsync` executam exclusões explícitas em transação via `ExecuteDeleteAsync` para respeitar as restrições de múltiplos caminhos de cascata do SQL Server.
- O projeto adota Vertical Slice Architecture (`Tela -> Service -> Repository -> IDbContextFactory<ApplicationDbContext>`), Bootstrap 5.3 nativo e permite **SortableJS** via Blazor JS Interop em `Components/Shared/`.

## Goals / Non-Goals

**Goals:**
- Modelar `CicloEstudo` e `BlocoCiclo` com integridade referencial segura para SQL Server (sem múltiplos caminhos de cascata) e isolamento estrito por `UsuarioId`.
- Implementar um motor determinístico puro de geração e intercalação de blocos (`GeradorCicloEstudos`) que cumpra integralmente RF-07 (múltiplos de 15 min, piso 30 min, teto 90 min, divisão e intercalação).
- Entregar duas fatias verticais coesas em `Features/Ciclo/`: `GerenciarCiclo` (`/ciclo`) e `RotacaoGuiada` (`/estudar`), sem consultas N+1 e sem lógica de negócio em componentes Razor.
- Encapsular SortableJS de forma segura para o modelo de reconciliação DOM do Blazor Interactive Server, mantendo paridade funcional com controles acessíveis de subir/descer.
- Preparar o layout e os contratos de `/estudar` para acoplar materiais, registro de sessões e cronômetro na próxima entrega sem retrabalho estrutural.

**Non-Goals:**
- Persistir histórico de sessões, materiais (PDFs/cadernos) ou métricas de desempenho (Módulos 4–6).
- Implementar cronômetro client-side ou gráficos Chart.js.
- Alterar as regras existentes de `PreferenciasEstudo` ou da árvore de 3 níveis do Edital Verticalizado.

## Decisions

### 1. Modelagem de Dados e Segurança contra Múltiplos Caminhos de Cascata no SQL Server
- **Decisão:**
  - Criar `CicloEstudo` (relação 1:1 com `Concurso`, índice único em `ConcursoId`, `DeleteBehavior.Cascade` em `ConcursoId`), contendo `Id`, `ConcursoId`, `BlocoAtualId` (`int?`, ponteiro escalar sem FK circular), `NumeroVolta` (`int`, padrão `1`) e `AtualizadoEmUtc` (`DateTime`).
  - Criar `BlocoCiclo` (relação N:1 com `CicloEstudo` via `DeleteBehavior.Cascade`, e N:1 com `Materia` via **`DeleteBehavior.Restrict`**), contendo `Id`, `CicloEstudoId`, `MateriaId`, `DuracaoMinutos` (`int`), `Ordem` (`int`) e índice composto `IX_BlocosCiclo_CicloEstudoId_Ordem`.
  - Adicionar `bool PausadaNoCiclo { get; set; }` (valor padrão `false`) diretamente na entidade `Materia`.
- **Justificativa:**
  - No SQL Server, combinar `Concurso -> Materias (Cascade)` + `Concurso -> CiclosEstudo -> BlocosCiclo (Cascade)` com `Materias -> BlocosCiclo (Cascade)` falha na migration com o erro 1785 (*multiple cascade paths*). Usar `DeleteBehavior.Restrict` em `BlocoCiclo.MateriaId` e remover os blocos explicitamente dentro das transações já existentes de `EditalVerticalizadoRepository.ExcluirMateriaAsync` (incluindo limpeza de `BlocoAtualId` quando afetado e renumeração sequencial `1..N` da coluna `Ordem` dos blocos restantes) e `ListarConcursosRepository.ExcluirAsync` elimina o problema mantendo atomicidade.
  - Manter `BlocoAtualId` como ponteiro escalar (`int?`) evita referência circular entre `CiclosEstudo` e `BlocosCiclo` e permite autorrecuperação determinística no serviço caso o bloco atual seja pausado ou excluído.
  - Armazenar `PausadaNoCiclo` em `Materia` evita uma tabela auxiliar 1:1 redundante, já que cada `Materia` pertence exclusivamente a um `Concurso` (que possui no máximo um `CicloEstudo`) e já carrega o `Peso` usado pelo ciclo.
- **Alternativas consideradas:**
  - *Tabela separada `MateriaCicloConfig`*: rejeitada por duplicar cardinalidade 1:1 com `Materia` e aumentar joins sem ganho de domínio.
  - *FK explícita de `CicloEstudo.BlocoAtualId` para `BlocosCiclo.Id`*: rejeitada por criar ciclo de dependência no SQL Server e exigir duas etapas de update/delete em toda exclusão ou regeração.

### 2. Algoritmo Determinístico de Geração, Divisão e Intercalação (`GeradorCicloEstudos`)
- **Decisão:** Criar classe pura `GeradorCicloEstudos` em `Features/Ciclo/` responsável por:
  1. Calcular a carga semanal efetiva em minutos a partir de `PreferenciaEstudo` (usando a soma dos dias quando `ModoDisponibilidade == PorDiaDaSemana`, ou `HorasSemanaisTotais` quando `TotalSemanal`).
  2. Distribuir os minutos proporcionalmente ao `Peso` (`1..5`) das matérias ativas (`!PausadaNoCiclo`), arredondando cada matéria ao múltiplo de `15 min` mais próximo (`MidpointRounding.AwayFromZero`) com piso mínimo de `30 min`.
  3. Dividir qualquer matéria com carga `> 90 min` em `qtdBlocos = Ceiling(minutos / 90.0)` blocos balanceados em múltiplos de `15 min`: dados `slots = minutos / 15`, os primeiros `slots % qtdBlocos` blocos recebem `(slots / qtdBlocos + 1) * 15` min e os demais `(slots / qtdBlocos) * 15` min. Isso garante matematicamente que todo bloco resultante fique entre `45` e `90 min`, múltiplo de `15 min`, sem perda de soma.
  4. Intercalar os blocos com estratégia gulosa por maior quantidade de blocos restantes, evitando repetir a matéria imediatamente anterior (desempate determinístico por `Peso` desc, `Ordem` asc, `Id` asc); quando apenas a matéria anterior possuir blocos restantes (ex.: concurso com 1 única matéria), aloca sequencialmente sem falhar.
  5. Fornecer método auxiliar para calcular a duração inicial de uma nova matéria anexada incrementalmente ao final de um ciclo existente (`Clamp(Round15(cargaProporcional), 30, 90)`, ou `60 min` caso não haja horas configuradas).
- **Justificativa:** Isolar o algoritmo em classe pura sem dependência de banco facilita manutenção, garante previsibilidade e permite reutilização consistente tanto na geração inicial quanto na regeração explícita e na sincronização incremental.
- **Alternativas consideradas:**
  - *Round-robin simples*: rejeitado porque matérias com muitos blocos acabam agrupadas consecutivamente ao final da fila; a seleção por maior contagem restante maximiza o espaçamento.

### 3. Preservação de Edições Manuais e Regeração Explícita
- **Decisão:**
  - Ao carregar o ciclo em `/ciclo` ou `/estudar`:
    - Se o concurso ativo ainda não possui `CicloEstudo` e existem matérias ativas e horas semanais `> 0`, o sistema gera e persiste o ciclo inicial automaticamente.
    - Se o `CicloEstudo` já existe, o sistema verifica apenas se há matérias ativas sem nenhum bloco na fila; para cada uma delas (em ordem de `Ordem`, `Id`), anexa 1 bloco ao final da fila preservando integralmente ordem, durações e pausas existentes.
    - Se `BlocoAtualId` não corresponder a um bloco de matéria ativa, reposiciona para o primeiro bloco de matéria ativa (ou `null` se todas estiverem pausadas).
  - Alterar o peso de uma matéria em `/ciclo` atualiza `Materia.Peso` diretamente (mantendo sincronia com o Edital Verticalizado), sem recriar os blocos existentes.
  - Pausar uma matéria marca `Materia.PausadaNoCiclo = true`, mantendo seus blocos visíveis na fila (com badge "Pausada") e pulando-os na rotação. Ao reativar uma matéria que não possua blocos (ex.: foi pausada antes de uma regeração), anexa 1 bloco válido ao final da fila.
  - A ação **"Regerar ciclo"** exige confirmação explícita na UI, valida que há disponibilidade semanal `> 0` e ao menos uma matéria ativa (lançando `RegraNegocioException` em caso contrário sem alterar o estado atual) e substitui transacionalmente todos os blocos de `CicloEstudo` usando apenas as matérias ativas atuais e a disponibilidade semanal vigente, reiniciando `BlocoAtualId` para o primeiro bloco gerado e `NumeroVolta = 1`.
  - Na reordenação (`ReordenarBlocosCicloRequest`), o serviço valida que `BlocosIdsOrdenados` é uma permutação exata dos blocos pertencentes ao `CicloEstudo` do concurso ativo do usuário (mesma contagem, sem duplicatas e sem IDs externos), lançando `RegraNegocioException` em caso de inconsistência.
- **Justificativa:** Atende literalmente RF-08 evitando perda acidental de customizações manuais e evita que matérias pausadas consumam o orçamento semanal de horas em uma regeração.

### 4. Mapeamento das Fatias Verticais, Contratos e Consultas sem N+1
Seguindo `openspec/project.md`:

- **Fatia 1: `Features/Ciclo/GerenciarCiclo/` (Rota `/ciclo`, `[Authorize]`)**
  - Arquivos: `GerenciarCiclo.razor`, `GerenciarCiclo.razor.cs`, `GerenciarCicloRequest.cs`, `GerenciarCicloResponse.cs`, `IGerenciarCicloService.cs`, `GerenciarCicloService.cs`, `IGerenciarCicloRepository.cs`, `GerenciarCicloRepository.cs`.
  - **Contratos (`Request` com DataAnnotations em pt-BR / `sealed record` para `Response`):**
    - `ReordenarBlocosCicloRequest` (`List<int> BlocosIdsOrdenados`)
    - `AtualizarDuracaoBlocoRequest` (`int BlocoId`, `[Range(30, 90)] int DuracaoMinutos`)
    - `AtualizarPesoMateriaCicloRequest` (`int MateriaId`, `[Range(1, 5)] int Peso`)
    - `AlternarPausaMateriaCicloRequest` (`int MateriaId`, `bool Pausada`)
    - `CicloEstudoResponse` (`int? ConcursoId`, `string? NomeConcurso`, `decimal HorasSemanaisConfiguradas`, `bool PossuiConcursoAtivo`, `bool PossuiMaterias`, `bool PossuiDisponibilidadeConfigurada`, `int? BlocoAtualId`, `int NumeroVolta`, `int TotalMinutosAtivos`, `IReadOnlyList<BlocoCicloItemResponse> Blocos`, `IReadOnlyList<MateriaCicloResumoResponse> Materias`)
  - **Consultas via `IDbContextFactory<ApplicationDbContext>`:**
    - Carregamento em consultas projetadas `AsNoTracking()` (concurso ativo do `UsuarioId`, preferência de estudo do `UsuarioId`, matérias do concurso, `CicloEstudo` + `BlocosCiclo` com `OrderBy(b => b.Ordem)`), em lote único sem lazy loading nem loops de consulta (zero N+1).
    - Escritas (`Reordenar`, `AtualizarDuracao`, `AtualizarPeso`, `AlternarPausa`, `Regerar`) sempre validam propriedade pelo `UsuarioId` na cláusula `Where` e executam em transação quando alteram múltiplos registros.

- **Fatia 2: `Features/Ciclo/RotacaoGuiada/` (Rota `/estudar`, `[Authorize]`)**
  - Arquivos: `Estudar.razor`, `Estudar.razor.cs`, `EstudarRequest.cs`, `EstudarResponse.cs`, `IRotacaoGuiadaService.cs`, `RotacaoGuiadaService.cs`, `IRotacaoGuiadaRepository.cs`, `RotacaoGuiadaRepository.cs`.
  - **Contratos:**
    - `AvancarBlocoCicloRequest` (`int BlocoId`, `bool Concluido`)
    - `RotacaoGuiadaResponse` (`bool PossuiConcursoAtivo`, `string? NomeConcurso`, `bool PossuiCicloDisponivel`, `string? MotivoIndisponibilidade`, `int NumeroVolta`, `int PosicaoBlocoAtual`, `int TotalBlocosAtivos`, `BlocoAtualEstudoResponse? BlocoAtual`, `IReadOnlyList<TopicoSugeridoResponse> TopicosFolhaMateria`, `TopicoSugeridoResponse? TopicoSugerido`, `IReadOnlyList<ProximoBlocoFilaResponse> ProximosBlocos`)
  - **Sincronização inicial e sugestão de próximo tópico folha (sem N+1):**
    - Antes de resolver o bloco atual, `RotacaoGuiadaService` + `RotacaoGuiadaRepository` reutilizam `GeradorCicloEstudos` para garantir a mesma política de inicialização/sincronização de `/ciclo`: gerar o ciclo inicial automaticamente quando ainda não existir (e houver matérias ativas e horas semanais `> 0`), anexar novas matérias ativas ao final da fila preservando edições manuais e autorrecuperar `BlocoAtualId` caso aponte para bloco pausado ou excluído.
    - Uma única consulta `AsNoTracking()` busca todos os `Topicos` da `MateriaId` do bloco atual (apenas `Id`, `TopicoPaiId`, `Titulo`, `Ordem`). Em memória, o serviço filtra os nós folha (subtópicos ou tópicos raiz sem filhos) na ordem hierárquica do edital (`Ordem` do tópico raiz -> `Ordem` do subtópico) e destaca o primeiro nó folha com seu caminho (`TopicoPaiTitulo` quando existir), disponibilizando também a lista de nós folha da matéria para seleção rápida apenas em estado efêmero de UI (preparado para pré-preencher o formulário de registro de sessão no Módulo 4, sem persistência prematura de progresso de tópicos).
  - **Avanço circular:**
    - Concluir ou pular valida que o `BlocoId` pertence ao `CicloEstudo` do concurso ativo do `UsuarioId`, localiza o próximo bloco cuja matéria não esteja pausada na ordenação da fila (envolvendo para o primeiro bloco ativo e incrementando `NumeroVolta` ao completar a volta) e persiste o novo `BlocoAtualId`.

### 5. Encapsulamento do SortableJS com Blazor Interactive Server
- **Decisão:**
  - Hospedar localmente o bundle oficial do **SortableJS `1.15.x`** em `src/Nomine.Web/wwwroot/lib/sortablejs/Sortable.min.js` (mesmo padrão do Bootstrap local em `wwwroot/lib/bootstrap/`, sem dependência de CDN externa).
  - Criar módulo ES em `src/Nomine.Web/wwwroot/js/listaOrdenavel.js` e componente Blazor reutilizável `Components/Shared/ListaOrdenavel.razor` + `ListaOrdenavel.razor.cs` com parâmetro `Desabilitado` propagado ao SortableJS (`sortable.option('disabled', ...)`), bloqueando arrastes concorrentes durante salvamentos assíncronos ou quando houver menos de 2 itens.
  - Configurar `Sortable.create(elemento, { handle: '.drag-handle', animation: 150, ghostClass: 'opacity-50', onEnd })`.
  - **Reconciliação segura de DOM:** dentro de `onEnd(evt)`, o módulo JS lê a nova lista ordenada de `data-item-id`, **restaura o nó DOM movido à posição original** (`evt.oldIndex`) e então invoca `dotNetRef.invokeMethodAsync('AoReordenarAsync', idsOrdenados)`. O Blazor atualiza o estado via `Service` e re-renderiza a lista com `@key="bloco.Id"` como única fonte da verdade do DOM.
  - Disponibilizar em paralelo botões acessíveis **Subir** e **Descer** (com `aria-label` e estado `disabled` nas extremidades) que acionam o mesmo fluxo de reordenação no `Service`.
- **Justificativa:** Previne corrupção de DOM típica da integração Blazor + SortableJS e garante acessibilidade completa por teclado/leitor de tela (RF-08).

### 6. Preparação da Navegação e da Tela `/estudar`
- **Decisão:**
  - Adicionar os links **Estudar** (`/estudar`) e **Ciclo** (`/ciclo`) no `NavMenu.razor` (área autenticada) e cartões/atalhos correspondentes em `Home.razor`.
  - Estruturar `Estudar.razor` com Bootstrap 5.3 em grade responsiva (coluna principal com o card de destaque do bloco atual, tópico sugerido e ações de concluir/pular bloco; coluna lateral com a fila dos próximos blocos ativos e atalho para editar o ciclo), pronta para receber o cronômetro e o formulário de registro de sessão na próxima change sem alterar a navegação nem a experiência da rotação.

## Risks / Trade-offs

- **[Divergência DOM entre SortableJS e Blazor Server]** → Mitigado revertendo a mutação DOM no `onEnd` antes do callback .NET, usando `@key` estável por `Bloco.Id` e tratando `JSDisconnectedException` no `DisposeAsync`.
- **[Erro de múltiplos caminhos de cascata no SQL Server ao criar migration]** → Mitigado usando `DeleteBehavior.Restrict` em `BlocoCiclo.MateriaId`, `BlocoAtualId` escalar sem FK circular e exclusão explícita de `BlocosCiclo` / `CiclosEstudo` nas transações de exclusão de matéria e concurso.
- **[Concurso com muitas matérias e poucas horas semanais (ex.: 2h para 10 matérias)]** → O piso de `30 min` por bloco (RF-07) faz com que o total do ciclo supere temporariamente a meta semanal (ex.: 5h no ciclo inteiro); isso é esperado e saudável em ciclos rotativos (o ciclo simplesmente leva mais de uma semana para dar 1 volta), e a tela `/ciclo` exibirá claramente tanto a disponibilidade semanal configurada quanto a duração total de 1 volta completa do ciclo.
- **[Sincronização concorrente na geração inicial do ciclo]** → Índice único `IX_CiclosEstudo_ConcursoId` impede duplicidade de `CicloEstudo` por concurso, com tratamento seguro no repositório caso duas abas abram simultaneamente.

## Migration Plan

1. Adicionar as entidades `CicloEstudo`, `BlocoCiclo`, a propriedade `Materia.PausadaNoCiclo` (default `false`), as configurações Fluent API e os `DbSet` no `ApplicationDbContext`.
2. Gerar migration EF Core (`AdicionarCicloEstudos`) via `dotnet ef migrations add AdicionarCicloEstudos --project src/Nomine.Web`.
3. Aplicar migration no SQL Server local (`dotnet ef database update --project src/Nomine.Web`), preservando integralmente usuários, preferências, concursos, matérias e tópicos existentes (`PausadaNoCiclo = 0` por padrão).
4. **Rollback:** `dotnet ef database update <migration-anterior> --project src/Nomine.Web` remove `BlocosCiclo`, `CiclosEstudo` e a coluna `PausadaNoCiclo` sem afetar os dados anteriores.
