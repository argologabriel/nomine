# Design

## Context

O projeto utiliza .NET 10, Blazor Web App (Interactive Server), Bootstrap 5.3, SQL Server 2022 com EF Core 10 (`IDbContextFactory<ApplicationDbContext>`) e Vertical Slice Architecture (`Tela -> Service -> Repository -> EF Core`). Para motivação e escopo de negócio, veja [`proposal.md`](./proposal.md) e [`specs/sessoes/historico-sessoes/spec.md`](./specs/sessoes/historico-sessoes/spec.md).

No estado atual do código (após o Módulo 4):
- A tabela `SessoesEstudo` já possui `ConcursoId`, `TopicoId`, `MaterialEstudoId`, `TipoAtividade`, `DataSessao`, `DuracaoMinutos`, `PaginaInicial`, `PaginaFinal`, `QuestoesFeitas`, `QuestoesAcertadas`, `CriadoEmUtc` e `AtualizadoEmUtc`, além dos índices `IX_SessoesEstudo_ConcursoId_DataSessao` (`ConcursoId`, `DataSessao` DESC), `IX_SessoesEstudo_ConcursoId_TopicoId` e `IX_SessoesEstudo_MaterialEstudoId`.
- Todo cálculo de progresso de materiais (`GerenciarMateriaisService`, `RegistrarSessaoService`), agregação do Edital Verticalizado (`EditalVerticalizadoService`) e sugestão de próximo tópico/material pendente (`RotacaoGuiadaService`) já é **100% derivado** das linhas em `SessoesEstudo` via `CalculadorMetricasEstudo`.
- As regras de validação de `SessaoEstudo` hoje residem dentro de `RegistrarSessaoService`.

## Goals / Non-Goals

**Goals:**
- Entregar listagem paginada no SQL Server com filtros combináveis, busca textual, ordenação determinística e resumo agregado do recorte sem N+1 e dentro do orçamento de desempenho para até 5.000 sessões (`RNF-05`).
- Garantir paridade total entre criação e edição de sessões extraindo um validador de domínio puro compartilhado (`ValidadorSessaoEstudo`).
- Garantir isolamento estrito por `UsuarioId` e `Concurso.Ativo` em todas as leituras, edições e exclusões.
- Manter interface limpa e responsiva exclusivamente com Bootstrap 5.3 (`RNF-02`), sem novas dependências NuGet ou JS.

**Non-Goals:**
- Não alterar esquema de banco nem criar novas migrations (a modelagem do Módulo 4 já atende integralmente ao Módulo 5).
- Não implementar métricas comparativas entre períodos ou gráficos Chart.js (Módulo 6) nem exportação CSV/PDF.

## Decisions

### 1. Recálculo Consistente por Derivação (Sem Colunas Denormalizadas)

- **Decisão:** Não manter contadores mutáveis em `MaterialEstudo`, `Topico` ou `Materia`. Editar ou excluir uma linha em `SessoesEstudo` faz com que todas as leituras subsequentes de `/edital`, `/estudar`, `/sessoes/registrar` e `/sessoes/historico` reflitam imediatamente os valores recalculados por `CalculadorMetricasEstudo` (incluindo retorno a `0` em teoria quando a última sessão do material é excluída).
- **Alternativas consideradas:**
  - *Atualizar campos de cache em `MaterialEstudo` após cada edição/exclusão*: descartado por duplicar estado e introduzir risco de inconsistência numérica (violando o Critério de Sucesso #3 do PRD).

### 2. Extração de Validação Pura Compartilhada (`ValidadorSessaoEstudo`)

- **Decisão:** Criar `src/Nomine.Web/Features/Sessoes/ValidadorSessaoEstudo.cs` contendo um método puro `ValidarENormalizar(...)` que recebe os dados da sessão (duração, data, tipo de atividade, páginas, questões e `MaterialProgressoBruto?`) e retorna um `DadosSessaoValidados` (`sealed record`) ou lança `RegraNegocioException`:
  - `DuracaoMinutos`: obrigatório entre `1` e `1440`.
  - `DataSessao`: não pode ser maior que `DateOnly.FromDateTime(DateTime.Today)`.
  - Com `MaterialEstudo` do tipo `Teoria`: força `TipoAtividade = Teoria`, exige `PaginaInicial >= 0`, `PaginaFinal >= 1`, `PaginaFinal >= PaginaInicial`, `PaginaFinal <= material.TotalUnidades` e zera `QuestoesFeitas`/`QuestoesAcertadas`.
  - Com `MaterialEstudo` do tipo `CadernoQuestoes`: força `TipoAtividade = Questoes`, exige `QuestoesFeitas >= 1`, `0 <= QuestoesAcertadas <= QuestoesFeitas` e zera `PaginaInicial`/`PaginaFinal`.
  - Sem material (`MaterialEstudoId == null` — avulso): valida `Enum.IsDefined(TipoAtividade)`; se `Questoes`, exige `QuestoesFeitas >= 1` e `0 <= QuestoesAcertadas <= QuestoesFeitas` (zerando páginas); nos demais tipos (`Teoria`, `Revisao`, `LeiSeca`), zera páginas e questões.
  - Refatorar `RegistrarSessaoService` para delegar essa validação ao `ValidadorSessaoEstudo` e reutilizá-lo integralmente em `ListarHistoricoService.EditarSessaoAsync`.
- **Alternativas consideradas:**
  - *Duplicar a validação dentro de `ListarHistoricoService`*: descartado pelo risco de divergência entre regras de criação e edição.

### 3. Estrutura da Fatia Vertical `Features/Sessoes/ListarHistorico/` e Consultas Sem N+1

Seguindo `openspec/project.md`:

- **Contratos:**
  - `OrdenacaoHistorico`: `DataMaisRecente = 1`, `DataMaisAntiga = 2`, `MaiorTempo = 3`, `MenorTempo = 4`.
  - `ListarHistoricoRequest`: `MateriaId?`, `TipoAtividade?`, `DataInicial?`, `DataFinal?`, `TermoBusca?`, `Ordenacao` (padrão `DataMaisRecente`), `Pagina` (padrão `1`), `TamanhoPagina` (padrão `20`, limitado entre `5` e `50`).
  - `EditarSessaoRequest` (classe com `DataAnnotations` em português): `SessaoId`, `MateriaId`, `TopicoId`, `MaterialEstudoId?`, `TipoAtividade`, `DataSessao`, `DuracaoMinutos`, `PaginaInicial?`, `PaginaFinal?`, `QuestoesFeitas?`, `QuestoesAcertadas?`.
  - `ListarHistoricoResponse` (`sealed record`): `PossuiConcursoAtivo`, `ConcursoId`, `NomeConcurso`, `CargoOrgao`, `TotalSessoesNoConcurso`, `ResumoFiltro` (`ResumoHistoricoResponse`), `PaginaAtual`, `TamanhoPagina`, `TotalPaginas`, `Itens` (`IReadOnlyList<ItemHistoricoSessaoResponse>`), `MateriasFiltro` (`IReadOnlyList<MateriaFiltroHistoricoResponse>`).
  - `ItemHistoricoSessaoResponse` (`sealed record`): `Id`, `DataSessao`, `MateriaId`, `SiglaMateria`, `NomeMateria`, `TopicoId`, `TopicoPaiTitulo`, `TopicoTitulo`, `CaminhoTopico`, `MaterialEstudoId`, `NomeMaterial`, `TipoMaterial`, `TipoAtividade`, `DuracaoMinutos`, `PaginaInicial`, `PaginaFinal`, `QuestoesFeitas`, `QuestoesAcertadas`, `TaxaAcertoPercentual`.
- **Consultas no `ListarHistoricoRepository` (`IDbContextFactory<ApplicationDbContext>` + `AsNoTracking`):**
  - Em `ObterHistoricoAsync(usuarioId, filtro)`:
    1. Consulta o concurso ativo do `usuarioId`. Se inexistente, retorna `null`.
    2. Carrega as matérias do concurso ativo (para o filtro) e o total geral de sessões do concurso (`CountAsync` usando `IX_SessoesEstudo_ConcursoId_DataSessao`).
    3. Monta um único `IQueryable<SessaoEstudo>` filtrado por `s.ConcursoId == concurso.Id` + filtros opcionais (`MateriaId`, `TipoAtividade`, `DataInicial`, `DataFinal` e `TermoBusca` aplicando `EF.Functions.Collate(campo, "Latin1_General_CI_AI").Contains(termo)` sobre `s.Topico.Titulo`, `s.Topico.TopicoPai!.Titulo` e `s.MaterialEstudo!.Nome`, mantendo busca *case-insensitive* e *accent-insensitive* executada 100% no SQL Server).
    4. Executa 1 consulta agregada SQL (`GroupBy(_ => 1)`) sobre o `IQueryable` filtrado para obter `TotalRegistros`, `TempoTotalMinutos`, `QuestoesFeitas` e `QuestoesAcertadas` sem carregar linhas em memória.
    5. Calcula `TotalPaginas = Math.Max(1, (int)Math.Ceiling(totalRegistros / (double)tamanhoPagina))` e ajusta `paginaEfetiva = Math.Clamp(pagina, 1, TotalPaginas)` (resolvendo automaticamente a exclusão do último item da última página).
    6. Aplica ordenação determinística (sempre com desempate por `Id`: `DataSessao DESC, Id DESC`, `DataSessao ASC, Id ASC`, `DuracaoMinutos DESC, DataSessao DESC, Id DESC` ou `DuracaoMinutos ASC, DataSessao DESC, Id DESC`) e `.Skip(...).Take(...)` projetando diretamente para `ItemHistoricoBruto` (1 SQL com LEFT JOIN em `TopicoPai` e `MaterialEstudo`, zero N+1).
  - Em `ObterContextoEdicaoAsync(usuarioId, sessaoId, topicoId, materialEstudoId)`:
    - Valida em leituras curtas `AsNoTracking` que a sessão pertence ao `usuarioId` e ao concurso ativo, que `topicoId` pertence ao mesmo concurso ativo e é nó folha (`!t.Subtopicos.Any()`), e que `materialEstudoId` (quando informado) pertence ao `topicoId`.
  - Em `AtualizarSessaoAsync(usuarioId, sessaoId, dados)` e `ExcluirSessaoAsync(usuarioId, sessaoId)`:
    - Filtram explicitamente por `s.Id == sessaoId && s.Concurso.UsuarioId == usuarioId && s.Concurso.Ativo`, garantindo isolamento mesmo em chamadas concorrentes ou tentativas diretas de manipulação de IDs.
- **Validação defensiva no `ListarHistoricoService`:**
  - Rejeitar `DataInicial > DataFinal` e `TipoAtividade` inválido (quando informado) com `RegraNegocioException`, e normalizar `Ordenacao` inválida para `OrdenacaoHistorico.DataMaisRecente`.

### 4. Interface Responsiva e Fluxo de Edição/Exclusão (`ListarHistorico.razor` / `.razor.cs`)

- **Decisão:**
  - Rota `@page "/sessoes/historico"`, protegida com `@attribute [Authorize]` e `@rendermode InteractiveServer`.
  - Atalho `Histórico` adicionado em `Components/Layout/NavMenu.razor` logo após `Registrar`.
  - Injeção de `IListarHistoricoService` e `IRegistrarSessaoService` no `.razor.cs` (ambos `Services`, respeitando rigorosamente `Tela -> Service -> Repository`); `IRegistrarSessaoService.ObterOpcoesAsync()` carrega sob demanda a árvore de matérias/nós folha/materiais ao abrir o formulário de edição.
  - Exibição dos itens do histórico em cartões/lista responsivos do Bootstrap 5.3 (`list-group` com layout flex responsivo) para evitar rolagem horizontal em celulares/tablets (`RNF-02`) mantendo leitura escaneável em desktop.
  - Formulário de edição inline (card Bootstrap no topo da lista, seguindo o padrão visual já adotado no `/edital`) e confirmação inline de exclusão no próprio item (`alert-warning` com `Sim, excluir` e `Cancelar`), sem modais JS extras.
  - Indicação clara de sessões cujo material foi excluído anteriormente (`MaterialEstudoId == null && PaginaFinal.HasValue` exibindo badge `"Teoria (material removido)"` + intervalo de páginas; e `"Registro avulso"` nos demais casos sem material). Ao abrir esse tipo de sessão para edição, exibir aviso informativo discreto explicando que salvar sem vincular um novo material converterá o lançamento para registro avulso (sem intervalo de páginas).

## Risks / Trade-offs

- **[Busca textual em SQL Server com `Collate("Latin1_General_CI_AI")` e `Contains` pode fazer scan dentro do escopo do concurso]** → Mitigado porque a consulta já reduz o escopo pelo índice `IX_SessoesEstudo_ConcursoId_DataSessao` (no máximo 5.000 sessões por concurso no escopo do MVP — `RNF-05`), entregando busca sem diferenciação de acentos/maiúsculas em `pt-BR` abaixo de 500 ms sem carregar entidades inteiras em memória.
- **[Sessão editada após exclusão prévia do material vinculado]** → Mitigado tratando `MaterialEstudoId == null` como modo avulso no formulário de edição (permitindo manter avulso — limpando páginas ao salvar — ou vincular a outro material existente do nó folha).
- **[Sessão movida de um tópico/material para outro na edição]** → Mitigado porque `ValidadorSessaoEstudo` valida a compatibilidade com o novo nó folha e novo material e o cálculo derivado recalcula automaticamente tanto a origem quanto o destino na próxima leitura.
- **[Mudança de filtro enquanto o usuário está em uma página > 1]** → Mitigado reiniciando `Pagina = 1` ao aplicar ou limpar filtros/ordenação, além do clamp defensivo no `Repository`.

## Migration Plan

Nenhuma migration de banco de dados é necessária. Todas as tabelas e índices utilizados (`SessoesEstudo`, `MateriaisEstudo`, `Topicos`, `Materias`, `Concursos` e `IX_SessoesEstudo_ConcursoId_DataSessao`) já existem no banco após o Módulo 4.
