# Design

## Context

O projeto utiliza .NET 10, Blazor Web App (Interactive Server), Bootstrap 5.3, SQL Server 2022 com EF Core 10 (`IDbContextFactory<ApplicationDbContext>`) e Vertical Slice Architecture (`Tela -> Service -> Repository -> EF Core`). Para motivação e escopo de negócio, veja [`proposal.md`](./proposal.md) e as specs em [`specs/`](./specs/).

No estado atual do código:
- O modelo de dados possui `Usuario`, `PreferenciaEstudo`, `Concurso`, `Materia`, `Topico` (autorrelacionamento opcional `TopicoPaiId` limitado a 3 níveis), `CicloEstudo` e `BlocoCiclo`.
- `EditalVerticalizadoService` preenche `MetricasNivelResponse.Zerada` em todos os níveis (subtópico, tópico, matéria e concurso) e já identifica nós folha via `EhNoFolha`.
- `RotacaoGuiadaService` (`/estudar`) destaca o bloco atual, lista `TopicosFolhaMateria` em ordem hierárquica e sugere `topicosFolha[0]`, sem ainda conhecer materiais ou sessões.
- `ListarConcursosRepository.ExcluirAsync`, `EditalVerticalizadoRepository.ExcluirMateriaAsync` e `EditalVerticalizadoRepository.ExcluirTopicoAsync` realizam exclusões transacionais explícitas via `ExecuteDeleteAsync` para respeitar restrições de autorrelacionamento no SQL Server.
- O padrão de JS Interop do projeto já está estabelecido em `Components/Shared/ListaOrdenavel.razor/.razor.cs` + `wwwroot/js/listaOrdenavel.js` (módulo ES importado sob demanda em `OnAfterRenderAsync(firstRender)` com `IAsyncDisposable`).

## Goals / Non-Goals

**Goals:**
- Modelar `MaterialEstudo` e `SessaoEstudo` de forma normalizada e com índices adequados para sustentar o Edital Verticalizado, o futuro Histórico/Auditoria (Módulo 5) e o Painel de Desempenho (Módulo 6) abaixo de 500 ms para até 5.000 sessões por usuário (`RNF-05`).
- Garantir que o progresso de materiais e as métricas da árvore sejam sempre **derivados das sessões** (fonte única da verdade), evitando divergência numérica agora e quando edição/exclusão de sessões entrar no Módulo 5 (`RF-16`).
- Evitar consultas N+1 nas leituras de `/edital`, `/estudar` e `/sessoes/registrar`, usando consultas em lote com `AsNoTracking()` via `IDbContextFactory<ApplicationDbContext>`.
- Implementar o cronômetro client-side com zero tráfego SignalR durante a contagem e encapsulamento limpo em `Components/Shared/CronometroEstudo`.
- Evitar erro de *multiple cascade paths* do SQL Server nas chaves estrangeiras e manter exclusões consistentes em concursos, matérias, tópicos e materiais.

**Non-Goals:**
- Não implementar tela de listagem/edição/exclusão do Histórico (Módulo 5) nem gráficos/indicadores de período (Módulo 6).
- Não criar tabelas de cache/snapshot materializado de métricas (o volume do MVP — até 5.000 sessões — é agregado em poucos milissegundos via projeções SQL enxutas + agregação em memória).
- Não adicionar bibliotecas JS externas nem pacotes NuGet novos.

## Decisions

### 1. Modelagem de Dados (`MaterialEstudo` e `SessaoEstudo`) e Políticas de Delete no SQL Server

- **Decisão:** Criar dois enums e duas entidades em `src/Nomine.Web/Data/Entities/`:
  - `TipoMaterialEstudo`: `Teoria = 1`, `CadernoQuestoes = 2`.
  - `TipoAtividadeEstudo`: `Teoria = 1`, `Questoes = 2`, `Revisao = 3`, `LeiSeca = 4`.
  - `MaterialEstudo`:
    - `Id` (PK), `TopicoId` (FK → `Topicos`), `Tipo` (`TipoMaterialEstudo`), `Nome` (`nvarchar(150)`), `TotalUnidades` (`int`, > 0 — páginas/aulas em `Teoria` ou meta de questões em `CadernoQuestoes`), `UrlExterna` (`nvarchar(500)?` — usada apenas em `CadernoQuestoes`), `Ordem` (`int`), `CriadoEmUtc` (`DateTime`), `AtualizadoEmUtc` (`DateTime`).
  - `SessaoEstudo`:
    - `Id` (PK), `ConcursoId` (FK → `Concursos`), `TopicoId` (FK → `Topicos`), `MaterialEstudoId` (FK opcional → `MateriaisEstudo`), `TipoAtividade` (`TipoAtividadeEstudo`), `DataSessao` (`DateOnly`), `DuracaoMinutos` (`int`, > 0), `PaginaInicial` (`int?`), `PaginaFinal` (`int?`), `QuestoesFeitas` (`int?`), `QuestoesAcertadas` (`int?`), `CriadoEmUtc` (`DateTime`), `AtualizadoEmUtc` (`DateTime`).
- **Política de FKs para evitar *multiple cascade paths* no SQL Server:**
  - `MaterialEstudo.TopicoId` → `Topico` com `DeleteBehavior.Cascade`.
  - `SessaoEstudo.TopicoId` → `Topico` com `DeleteBehavior.Restrict` (NoAction).
  - `SessaoEstudo.ConcursoId` → `Concurso` com `DeleteBehavior.Restrict` (NoAction).
  - `SessaoEstudo.MaterialEstudoId` → `MaterialEstudo` com `DeleteBehavior.Restrict` (NoAction).
  - Exclusões continuam explícitas e transacionais nos Repositories (padrão já adotado em `ListarConcursosRepository` e `EditalVerticalizadoRepository`):
    - Ao excluir um `MaterialEstudo`: `ExecuteUpdateAsync` zera `MaterialEstudoId = null` nas `SessoesEstudo` vinculadas e em seguida `ExecuteDeleteAsync` remove o `MaterialEstudo` (preservando o tempo e questões já registrados no tópico).
    - Ao excluir um `Topico`, `Materia` ou `Concurso`: `ExecuteDeleteAsync` remove primeiro `SessoesEstudo` do escopo, depois `MateriaisEstudo`, depois subtópicos/tópicos, matérias e concurso.
- **Índices para `RNF-05` e preparo para Módulos 5 e 6:**
  - `MateriaisEstudo`: `IX_MateriaisEstudo_TopicoId_Ordem` (`TopicoId`, `Ordem`).
  - `SessoesEstudo`:
    - `IX_SessoesEstudo_ConcursoId_TopicoId` (`ConcursoId`, `TopicoId`) — acelera agregações do Edital Verticalizado.
    - `IX_SessoesEstudo_ConcursoId_DataSessao` (`ConcursoId`, `DataSessao` DESC) — prepara filtros por período/histórico dos Módulos 5 e 6.
    - `IX_SessoesEstudo_MaterialEstudoId` (`MaterialEstudoId`) — acelera progresso por material e desvinculação na exclusão de material.
- **Alternativas consideradas:**
  - *Armazenar `PaginaAtual` / `QuestoesFeitasAcumuladas` como colunas mutáveis em `MaterialEstudo`*: descartado porque viola a fonte única da verdade e exige recálculo/sincronização frágil quando edição/exclusão de sessões entrar no Módulo 5 (`RF-16`).
  - *Omitir `ConcursoId` em `SessaoEstudo` e sempre fazer JOIN com `Topico -> Materia`*: descartado porque um índice direto em `(ConcursoId, DataSessao)` e `(ConcursoId, TopicoId)` simplifica e acelera significativamente consultas de até 5.000 sessões (`RNF-05`) em `/edital`, Histórico e Painel.

### 2. Cálculo Derivado e Agregação Hierárquica (`CalculadorMetricasEstudo`)

- **Decisão:** Centralizar todas as fórmulas puras em `src/Nomine.Web/Features/Sessoes/CalculadorMetricasEstudo.cs` (sem acesso a banco, análogo a `Features/Ciclo/GeradorCicloEstudos.cs`), consumido por `GerenciarMateriaisService`, `RegistrarSessaoService`, `EditalVerticalizadoService` e `RotacaoGuiadaService`:
  - **Material de Teoria:**
    - `PaginaAtual = sessoesDoMaterial.Where(s => s.PaginaFinal.HasValue).Select(s => s.PaginaFinal!.Value).DefaultIfEmpty(0).Max()`.
    - `PercentualConclusao = totalUnidades > 0 ? Math.Min(100m, Math.Round(PaginaAtual * 100m / totalUnidades, 1)) : 0m`.
  - **Caderno de Questões:**
    - `QuestoesFeitas = sessoesDoMaterial.Sum(s => s.QuestoesFeitas ?? 0)`.
    - `QuestoesAcertadas = sessoesDoMaterial.Sum(s => s.QuestoesAcertadas ?? 0)`.
    - `TaxaAcertoPercentual = QuestoesFeitas > 0 ? Math.Round(QuestoesAcertadas * 100m / QuestoesFeitas, 1) : 0m`.
    - `PercentualConclusao = totalUnidades > 0 ? Math.Min(100m, Math.Round(QuestoesFeitas * 100m / totalUnidades, 1)) : 0m` (barra visual limitada a 100%, mantendo `QuestoesFeitas` real visível, ex.: `35 de 30`).
  - **Agregação hierárquica (Nó Folha → Tópico Pai → Matéria → Concurso):**
    - `TempoEstudadoMinutos`: soma de `DuracaoMinutos` de todas as sessões dos nós folha descendentes.
    - `QuestoesFeitas` e `QuestoesAcertadas`: soma de questões feitas e acertadas de todas as sessões dos nós folha descendentes.
    - `TaxaAcertoPercentual`: ponderada pelo volume total (`QuestoesFeitas > 0 ? Math.Round(QuestoesAcertadas * 100m / QuestoesFeitas, 1) : 0m`).
    - `ConclusaoMateriaisPercentual`: média aritmética de `PercentualConclusao` (cada um limitado a 100%) de todos os `MaterialEstudo` vinculados aos nós folha do escopo (ou `0m` se não houver materiais).
- **Alternativas consideradas:**
  - *Média ponderada por número de páginas + questões somados*: descartado porque 1 página de PDF e 1 questão têm unidades heterogêneas e distorceriam o percentual quando um PDF tem 300 páginas e um caderno tem 20 questões. A média aritmética por material trata cada item rastreável de forma proporcional e previsível.

### 3. Organização em Vertical Slices, Contratos e Rotas

Seguindo `openspec/project.md` (`Features/{Modulo}/{Funcionalidade}/`, fluxo `Tela -> Service -> Repository`):

1. **`Features/Sessoes/CalculadorMetricasEstudo.cs`**
   - Tipos auxiliares de projeção (`ResumoSessoesMaterialBruto`, `ResumoSessoesTopicoBruto`, `MaterialCalculado`) e métodos puros de cálculo/agregação.

2. **`Features/Sessoes/GerenciarMateriais/`** (consumida dentro de `/edital`)
   - `IGerenciarMateriaisService` / `GerenciarMateriaisService`
   - `IGerenciarMateriaisRepository` / `GerenciarMateriaisRepository`
   - `SalvarMaterialRequest` (com DataAnnotations em pt-BR: `Id?`, `TopicoId`, `Tipo`, `Nome`, `TotalUnidades`, `UrlExterna?`)
   - `MaterialEstudoResponse` (`sealed record`: `Id`, `TopicoId`, `Tipo`, `Nome`, `TotalUnidades`, `UrlExterna`, `Ordem`, `UnidadesConcluidas`, `QuestoesAcertadas`, `TaxaAcertoPercentual`, `PercentualConclusao`, `Concluido`)
   - Operações: `ListarPorTopicoAsync(int topicoId)`, `SalvarMaterialAsync(SalvarMaterialRequest)`, `ExcluirMaterialAsync(int materialId)`.
   - **Consultas sem N+1:** em `EditalVerticalizadoRepository.ObterDadosEditalAtivoAsync`, carregar em 4 consultas paralelas/sequenciais no mesmo `DbContext` curto (`AsNoTracking`): (1) concurso + matérias, (2) tópicos, (3) todos os `MateriaisEstudo` do concurso, (4) agregação `GroupBy` em SQL de `SessoesEstudo` do concurso por `(TopicoId, MaterialEstudoId)` retornando `Sum(DuracaoMinutos)`, `Sum(QuestoesFeitas)`, `Sum(QuestoesAcertadas)` e `Max(PaginaFinal)`. Assim, mesmo com 5.000 sessões, apenas as linhas agregadas trafegam do SQL Server para a aplicação!

3. **`Features/Sessoes/RegistrarSessao/`**
   - `IRegistrarSessaoService` / `RegistrarSessaoService`
   - `IRegistrarSessaoRepository` / `RegistrarSessaoRepository`
   - `RegistrarSessaoRequest` (classe com DataAnnotations em pt-BR: `MateriaId`, `TopicoId`, `MaterialEstudoId?`, `TipoAtividade`, `DataSessao` padrão `DateOnly.FromDateTime(DateTime.Today)`, `DuracaoMinutos`, `PaginaInicial?`, `PaginaFinal?`, `QuestoesFeitas?`, `QuestoesAcertadas?`, `BlocoCicloIdParaConcluir?`, `ConcluirBlocoCiclo`)
   - `RegistrarSessaoResponse` (`sealed record`: `SessaoId`, `ConcursoId`, `TopicoId`, `MaterialAtualizado?`, `BlocoCicloAvancado`, `AvisoCiclo?`)
   - `OpcoesRegistroSessaoResponse` (`sealed record`: `ConcursoId`, `NomeConcurso`, lista de matérias com seus nós folha e materiais com progresso atual para preenchimento imediato sem novas idas ao banco ao trocar seleções)
   - `FormularioRegistroSessao.razor` + `FormularioRegistroSessao.razor.cs` (componente de formulário da fatia, reutilizado tanto na página dedicada `/sessoes/registrar` quanto embarcado na tela `/estudar`, sempre chamando apenas `IRegistrarSessaoService`)
   - `RegistrarSessao.razor` + `RegistrarSessao.razor.cs` (página dedicada `@page "/sessoes/registrar"` protegida com `@attribute [Authorize]`, com estados orientativos para ausência de concurso ativo ou de nós folha e suporte a query parameters `?materiaId=&topicoId=&materialId=` para links diretos vindos do `/edital` e da barra de navegação `NavMenu.razor`).
   - **Avanço seguro do bloco do ciclo sem risco de duplicação:** quando `ConcluirBlocoCiclo == true` e `BlocoCicloIdParaConcluir.HasValue`, o `RegistrarSessaoService` persiste primeiro a `SessaoEstudo` e em seguida aciona `IRotacaoGuiadaService.AvancarBlocoAsync`; caso o bloco não esteja mais disponível/ativo (ex.: pausado ou removido em outra aba, lançando `RecursoNaoEncontradoException`), o serviço captura a exceção e retorna `BlocoCicloAvancado = false` com `AvisoCiclo` informativo, preservando a sessão já salva e evitando reenvios duplicados pelo usuário.
   - **Baixo atrito (`RNF-01`):** ao vir de `/estudar` ou de um atalho de material/nó folha no `/edital`, Matéria, Nó Folha, Material (ou Tipo de Atividade), Data (hoje) e Página Inicial (última alcançada) já chegam pré-preenchidos — restando ao usuário informar o avanço/tempo e clicar em **Registrar sessão** (≤ 3 interações).

4. **Atualização em `Features/Concursos/EditalVerticalizado/`**
   - `EditalVerticalizadoResponse`: adicionar `IReadOnlyList<MaterialEstudoResponse> Materiais` e `bool PossuiSessoesOuMateriais` em `TopicoEditalResponse` para exibir materiais diretamente nos nós folha sem requisições extras ao expandir e sinalizar visualmente nós que não podem receber subtópicos.
   - `EditalVerticalizadoService.SalvarTopicoAsync`: ao criar subtópico (`TopicoPaiId.HasValue`), consultar `TopicoPossuiMateriaisOuSessoesAsync(usuarioId, topicoPaiId)` e lançar `RegraNegocioException` caso positivo.
   - `EditalVerticalizado.razor/.razor.cs`: injeta `IGerenciarMateriaisService` (além de `IEditalVerticalizadoService`) para cadastrar, editar e excluir materiais diretamente no nó folha expandido, além de link rápido "Registrar sessão" apontando para `/sessoes/registrar?materiaId=...&topicoId=...&materialId=...`.

5. **Atualização em `Features/Ciclo/RotacaoGuiada/`**
   - `RotacaoGuiadaRepository`: carregar em lote (`AsNoTracking`) os `MateriaisEstudo` dos nós folha da matéria do bloco atual e a agregação `GroupBy(MaterialEstudoId)` das `SessoesEstudo` vinculadas a esses materiais.
   - `RotacaoGuiadaService`:
     - Calcular progresso de cada material via `CalculadorMetricasEstudo`.
     - Para `TopicoSugerido`: selecionar o primeiro nó folha na ordem do edital que possua ao menos um material com `PercentualConclusao < 100m`; se nenhum tiver pendência (ou nenhum tiver material), manter o primeiro nó folha na ordem do edital.
     - Expor em `TopicoSugeridoResponse` os `Materiais` do nó e o `MaterialSugeridoId` (primeiro material com `PercentualConclusao < 100m`).
   - `Estudar.razor/.razor.cs`:
     - Exibir card do material sugerido (quando existir) com barra de progresso Bootstrap e link externo (se caderno tiver URL).
     - Embutir `<CronometroEstudo>` com `MetaMinutos="@Rotacao.BlocoAtual.DuracaoMinutos"` e chave de persistência vinculada ao concurso/bloco atual.
     - Embutir `<FormularioRegistroSessao>` pré-selecionado para a matéria, tópico e material sugeridos, recebendo o tempo transferido pelo cronômetro (sempre editável manualmente) e oferecendo checkbox `"Concluir bloco e avançar ciclo ao salvar"` (padrão marcado).

### 4. Cronômetro Client-Side via JS Interop (`CronometroEstudo`)

- **Decisão:** Criar `src/Nomine.Web/wwwroot/js/cronometroEstudo.js` (módulo ES puro, zero dependências externas) e `src/Nomine.Web/Components/Shared/CronometroEstudo.razor` + `.razor.cs`:
  - **Cálculo por timestamps:** o módulo JS mantém `{ acumuladoMs, iniciadoEmMs, rodando }` e persiste em `localStorage` sob chave `nomine:cronometro:{chavePersistencia}` (com `try/catch` defensivo caso `localStorage` esteja indisponível/bloqueado).
  - **Zero tráfego SignalR durante contagem:** um `setInterval(..., 500)` local no navegador atualiza diretamente o texto `HH:MM:SS`, a barra de progresso Bootstrap (`style.width`) e o estado dos botões no DOM do componente, sem invocar o servidor Blazor a cada segundo.
  - **Transferência explícita ao finalizar:** o botão "Finalizar e usar tempo" permanece desabilitado enquanto o tempo decorrido for zero (`segundos == 0`). Havendo contagem válida, aciona `await _moduloJs.InvokeAsync<int>("finalizar", _instanciaId)` que calcula o total exato em segundos, limpa o timer e o `localStorage`, e retorna os segundos para o `.razor.cs`, que converte para minutos (`Math.Max(1, (int)Math.Round(segundos / 60.0, MidpointRounding.AwayFromZero))`) e dispara `EventCallback<int> AoFinalizarComMinutos`.
  - **Descarte limpo:** `DisposeAsync` limpa o `setInterval` local sem apagar o `localStorage` (permitindo retomar o cronômetro ao recarregar a página, conforme `RF-14`).
- **Alternativas consideradas:**
  - *`PeriodicTimer` no servidor Blazor*: descartado — viola `openspec/project.md` e `RF-14`, consome recursos do circuito e perde contagem em quedas de conexão.

### 5. Validação de Regras de Domínio (Defesa em Profundidade)

- Validação de formulário com `DataAnnotations` em português nos `Request` + validação explícita no `Service` lançando `RegraNegocioException` ou `RecursoNaoEncontradoException`:
  - Edição de material: o `Tipo` (`Teoria` ou `CadernoQuestoes`) é imutável após a criação (rejeitando tentativa de troca na edição); em materiais de `Teoria`, bloquear redução de `TotalUnidades` abaixo da maior `PaginaFinal` já registrada nas sessões ativas.
  - URL externa de caderno de questões: aceitar apenas `Uri.TryCreate(url, UriKind.Absolute, out var uri)` com `uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps` (evitando `javascript:` / XSS).
  - Data da sessão: rejeitar `DataSessao > DateOnly.FromDateTime(DateTime.Today)`.
  - Teoria vinculada a material: `PaginaInicial >= 0`, `PaginaFinal >= 1`, `PaginaFinal >= PaginaInicial`, `PaginaFinal <= material.TotalUnidades`; força `TipoAtividade = TipoAtividadeEstudo.Teoria`.
  - Caderno de questões vinculado a material: `QuestoesFeitas >= 1`, `QuestoesAcertadas >= 0`, `QuestoesAcertadas <= QuestoesFeitas`; força `TipoAtividade = TipoAtividadeEstudo.Questoes`.
  - Registro avulso (`MaterialEstudoId == null`): exige `DuracaoMinutos >= 1`; quando `TipoAtividade == Questoes`, exige `QuestoesFeitas >= 1` e `0 <= QuestoesAcertadas <= QuestoesFeitas` (e ignora/zera páginas); nos demais tipos (`Teoria`, `Revisao`, `LeiSeca`), zera campos de questões se não aplicáveis.

## Risks / Trade-offs

- **[SQL Server multiple cascade paths ao adicionar FKs em `SessaoEstudo`]** → Mitigado configurando `DeleteBehavior.Restrict` em `SessaoEstudo` (`ConcursoId`, `TopicoId`, `MaterialEstudoId`) e executando exclusões ordenadas em transação nos repositórios de `Concurso`, `Materia`, `Topico` e `MaterialEstudo`, seguindo o padrão já provado no projeto.
- **[Divergência de fuso horário ao validar "data futura" em `DataSessao`]** → Mitigado usando `DateOnly.FromDateTime(DateTime.Today)` consistente com o servidor local (ou tolerância de data local do usuário no MVP) e deixando o padrão preenchido com hoje.
- **[Página final exceder total cadastrado em PDF quando o estudante subestimou o total]** → Mitigado rejeitando com mensagem clara orientando a ajustar o total de páginas do material antes, mantendo `0%–100%` coerente em materiais de teoria.
- **[Conflito de estado no `localStorage` ao trocar de concurso ativo ou bloco do ciclo]** → Mitigado usando chave composta `nomine:cronometro:{concursoId}:{blocoId}` e limpando o estado persistido ao reiniciar ou finalizar a contagem.
- **[Complexidade visual em `/edital` ao exibir materiais inline em árvores grandes]** → Mitigado mantendo a seção de materiais de cada nó folha recolhida por padrão (com badge indicando a quantidade de materiais e conclusão) e expandindo sob demanda ao clicar em "Materiais".

## Migration Plan

1. Adicionar as entidades `MaterialEstudo`, `SessaoEstudo`, enums `TipoMaterialEstudo`, `TipoAtividadeEstudo`, configurações Fluent API e `DbSet`s no `ApplicationDbContext`.
2. Gerar migration EF Core (`dotnet ef migrations add AdicionarMateriaisESessoesEstudo --project src/Nomine.Web`) e aplicar no banco local (`dotnet ef database update --project src/Nomine.Web`) validando ausência de erros de cascade no SQL Server.
3. Rollback, se necessário durante o desenvolvimento, via `dotnet ef database update <MigrationAnterior> --project src/Nomine.Web` e remoção da migration (tabelas são aditivas, sem quebra de dados existentes).
