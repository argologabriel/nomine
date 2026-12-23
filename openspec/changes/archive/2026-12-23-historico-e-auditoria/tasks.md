# Tasks

## 1. Validador Compartilhado de Sessões (`ValidadorSessaoEstudo`)

- [x] 1.1 Criar `src/Nomine.Web/Features/Sessoes/ValidadorSessaoEstudo.cs` com as regras puras de validação e normalização de sessão (`DuracaoMinutos` entre 1 e 1440, `DataSessao` não futura, páginas em material de teoria respeitando `TotalUnidades`, questões/acertos em caderno e avulso, limpeza de campos não aplicáveis) e refatorar `RegistrarSessaoService` para delegar ao validador; verificar compilação com `dotnet build src/Nomine.slnx --no-restore`.

## 2. Contratos e Repository da Fatia `ListarHistorico`

- [x] 2.1 Criar `OrdenacaoHistorico`, `ListarHistoricoRequest`, `EditarSessaoRequest` (com `DataAnnotations` em português) e `ListarHistoricoResponse` (`sealed record` com `ResumoHistoricoResponse`, `ItemHistoricoSessaoResponse` e `MateriaFiltroHistoricoResponse`) em `src/Nomine.Web/Features/Sessoes/ListarHistorico/`; verificar compilação com `dotnet build src/Nomine.slnx --no-restore`.
- [x] 2.2 Implementar `IListarHistoricoRepository` e `ListarHistoricoRepository` usando `IDbContextFactory<ApplicationDbContext>` com `await using` e `AsNoTracking()` nas leituras: consulta paginada no banco com filtros combináveis (matéria, tipo de atividade, intervalo de datas e busca textual *case/accent-insensitive* via `EF.Functions.Collate(..., "Latin1_General_CI_AI")` em tópico/subtópico/material), ordenação determinística (desempate por `Id`), resumo agregado SQL em consulta única sem N+1, clamp defensivo de página, validação de contexto de edição (sessão + nó folha + material no concurso ativo do `UsuarioId`), atualização e exclusão isoladas por `UsuarioId` e `Concurso.Ativo`; verificar compilação com `dotnet build src/Nomine.slnx --no-restore`.

## 3. Service e Injeção de Dependência

- [x] 3.1 Implementar `IListarHistoricoService` e `ListarHistoricoService` validando intervalo de datas (`DataInicial <= DataFinal`), validando `TipoAtividade` quando informado e normalizando `Ordenacao` (fallback para `DataMaisRecente`) e paginação/busca, calculando taxa de acerto do resumo e de cada item com `CalculadorMetricasEstudo`, aplicando `ValidadorSessaoEstudo` na edição e lançando `RegraNegocioException` ou `RecursoNaoEncontradoException` quando aplicável, e registrar `IListarHistoricoRepository` e `IListarHistoricoService` como `Scoped` em `src/Nomine.Web/Program.cs`; verificar compilação com `dotnet build src/Nomine.slnx --no-restore`.

## 4. Interface de Histórico, Edição Inline e Navegação (`/sessoes/historico`)

- [x] 4.1 Implementar `ListarHistorico.razor` e `ListarHistorico.razor.cs` em `src/Nomine.Web/Features/Sessoes/ListarHistorico/` com `@page "/sessoes/historico"`, `@attribute [Authorize]` e `@rendermode InteractiveServer`, consumindo apenas `IListarHistoricoService` e `IRegistrarSessaoService`: estados vazios orientativos (sem concurso ativo, sem sessões, filtros sem resultados), cartões de resumo do recorte, barra de filtros combináveis + ordenação + botão limpar filtros, listagem responsiva em Bootstrap 5.3 exibindo todos os metadados da sessão (inclusive indicação de registro avulso ou material removido), controles de paginação, card inline de edição (com aviso informativo ao editar sessão de teoria cujo material foi removido) e confirmação inline de exclusão com recarga consistente da página; verificar compilação com `dotnet build src/Nomine.slnx --no-restore`.
- [x] 4.2 Adicionar o link `Histórico` (`/sessoes/historico`) em `src/Nomine.Web/Components/Layout/NavMenu.razor` e verificar compilação com `dotnet build src/Nomine.slnx --no-restore`.

## 5. Verificação Integrada e Validação Final

- [x] 5.1 Executar `dotnet build src/Nomine.slnx --no-restore`, smoke test de inicialização e proteção `[Authorize]` em `/sessoes/historico` e validar manualmente o fluxo ponta a ponta na aplicação (`dotnet run --project src/Nomine.Web`): filtros combinados (matéria, tipo, intervalo de datas, busca por tópico/material), ordenação, paginação, edição de sessão de teoria/questões/avulsa (inclusive mudança de tópico/material), exclusão com confirmação (incluindo exclusão da última sessão de um material de teoria voltando a 0% e exclusão do último item da página 2 ajustando para página 1), conferência do reflexo imediato no `/edital` e `/estudar`, e checagem visual responsiva (`RNF-02`).
- [x] 5.2 Revisar conformidade arquitetural com `openspec/project.md` (nenhum `DbContext`/Repository em `.razor`/`.razor.cs`, `IDbContextFactory` + `AsNoTracking`, isolamento por `UsuarioId` e concurso ativo, Bootstrap 5.3 exclusivo sem libs JS extras, domínio/mensagens em pt-BR) e validar a change com `openspec validate historico-e-auditoria --strict`.

## Workflow follow-up

- Revisar a change com a skill `change-review` antes de iniciar a implementação e antes do arquivamento.
- Arquivar a change (`openspec archive`) após a implementação e validação estarem concluídas, sincronizando a spec em `openspec/specs/`.
