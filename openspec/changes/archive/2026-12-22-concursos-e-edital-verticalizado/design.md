# Design

## Context

A fundação técnica da aplicação (`src/Nomine.slnx`, `src/Nomine.Web/`, SQL Server 2022 via Docker, ASP.NET Core Identity com `Usuario`, `ApplicationDbContext`, `IDbContextFactory<ApplicationDbContext>`, `IUsuarioAtualService`, exceções customizadas e layout Bootstrap 5.3) já está implementada e arquivada na change anterior. Para motivação, escopo e critérios comportamentais desta change, ver `proposal.md` e as specs em `specs/concursos/*/spec.md`.

Restrições arquiteturais aplicáveis (`openspec/project.md` e `docs/PRD.md`):
- Vertical Slice Architecture em `Features/Concursos/{Funcionalidade}/`, fluxo rigoroso `Tela (.razor/.razor.cs) -> Service -> Repository -> EF Core`.
- `IDbContextFactory<ApplicationDbContext>` com `await using`, `AsNoTracking()` em leituras e filtro obrigatório por `UsuarioId` em todas as consultas e mutações.
- Bootstrap 5.3 exclusivo (nenhuma biblioteca JS/UI externa).
- Hierarquia de até 3 níveis (**Matéria → Tópico → Subtópico**) com autorrelacionamento `TopicoPaiId` em `Topico`.
- Limite máximo de **10 MB** para upload de PDF com fallback manual (RNF-03) e leitura do Edital Verticalizado sem N+1 (RNF-05).

## Goals / Non-Goals

**Goals:**
- Modelar `Concurso`, `Materia` e `Topico` no SQL Server com integridade referencial segura, índice único filtrado de concurso ativo por usuário e índices de leitura que eliminem N+1.
- Abstrair a extração de edital em `Infrastructure/IA/IExtratorEditalService` com implementação `ExtratorEditalMockService` pronta para troca futura por provedor real de IA.
- Entregar as fatias verticais de Gestão de Concursos (`/concursos`), Importação e Revisão de Edital (`/concursos/importar`) e Edital Verticalizado (`/edital`) totalmente em português e isoladas por `UsuarioId`.
- Preparar o contrato de métricas consolidadas (`MetricasNivelResponse`) no Edital Verticalizado para evolução direta pelos módulos de Materiais e Sessões sem refatorar a estrutura da árvore.

**Non-Goals:**
- Integrar SDK ou chave de API de provedor real de IA nesta etapa.
- Criar tabelas ou entidades de Ciclo de Estudos, Materiais ou Sessões de Estudo.
- Adicionar bibliotecas frontend/JS (Chart.js e SortableJS permanecem fora desta change).
- Criar projetos ou arquivos de testes unitários.

## Decisions

### 1. Modelagem de Dados e Regras de Exclusão Segura no SQL Server
- **Entidades em `src/Nomine.Web/Data/Entities/`:**
  - `Concurso`: `Id` (`int`, PK), `UsuarioId` (`string`, FK → `Usuario.Id`, máx. 450, obrigatório), `Nome` (`string`, máx. 150, obrigatório), `CargoOrgao` (`string`, máx. 150, obrigatório), `Banca` (`string?`, máx. 100), `DataProva` (`DateOnly?`), `Ativo` (`bool`), `CriadoEmUtc` (`DateTime`), `AtualizadoEmUtc` (`DateTime`), navegação `ICollection<Materia> Materias`.
  - `Materia`: `Id` (`int`, PK), `ConcursoId` (`int`, FK → `Concurso.Id`, obrigatório), `Nome` (`string`, máx. 120, obrigatório), `Sigla` (`string`, máx. 15, obrigatório), `Peso` (`int`, faixa 1..5), `Ordem` (`int`), navegação `Concurso` e `ICollection<Topico> Topicos`.
  - `Topico`: `Id` (`int`, PK), `MateriaId` (`int`, FK → `Materia.Id`, obrigatório), `TopicoPaiId` (`int?`, FK autorrelacionada → `Topico.Id`), `Titulo` (`string`, máx. 200, obrigatório), `Ordem` (`int`), navegações `Materia`, `Topico? TopicoPai` e `ICollection<Topico> Subtopicos`.
- **Concurso ativo único por usuário:** Índice único filtrado no SQL Server em `ConcursoConfiguration`:
  `HasIndex(c => c.UsuarioId).IsUnique().HasFilter("[Ativo] = 1").HasDatabaseName("IX_Concursos_UsuarioId_Ativo")`.
  - **Motivo:** Garante integridade no próprio banco de dados (no máximo um concurso ativo por usuário) sem criar referência circular em `AspNetUsers`.
  - **Alternativa descartada:** Guardar `ConcursoAtivoId` em `Usuario` — criaria dependência cíclica de FK entre `AspNetUsers` e `Concursos` e exigiria atualizações no `UserManager`.
- **Autorrelacionamento `TopicoPaiId` e restrição de cascata do SQL Server:**
  - O SQL Server proíbe `ON DELETE CASCADE` em chaves estrangeiras autorrelacionadas (erro 1785 — múltiplos caminhos de cascata).
  - **Decisão:** Configurar `Usuario → Concurso` e `Concurso → Materia` e `Materia → Topico` com `DeleteBehavior.Cascade`, e `Topico.TopicoPaiId → Topico.Id` com `DeleteBehavior.Restrict` (`NO ACTION`). Nas operações de exclusão (`ExcluirTopicoAsync`, `ExcluirMateriaAsync` e `ExcluirConcursoAsync`), o Repository executa dentro de uma transação explícita a remoção prévia dos subtópicos (`TopicoPaiId != null`) antes dos tópicos raiz e da entidade pai, evitando qualquer erro de FK no SQL Server. Em `ExcluirConcursoAsync`, a promoção automática do concurso restante mais recente ocorre **somente quando o concurso excluído era o ativo** (`Ativo == true`), preservando o concurso ativo atual caso um concurso inativo seja excluído.
- **Persistência atômica na importação de edital:** Em `ImportarEditalRepository`, dentro de uma transação explícita (`BeginTransactionAsync`), desativar previamente qualquer concurso ativo atual do `UsuarioId` (`Ativo = false`) antes de inserir o novo `Concurso` com `Ativo = true` (respeitando `IX_Concursos_UsuarioId_Ativo`), e vincular explicitamente tanto `TopicoPai` quanto `Materia` (ou `MateriaId`) em cada subtópico para garantir integridade de FK na gravação da árvore.
- **Índices para RNF-05:**
  - `Concursos`: `(UsuarioId)`, único filtrado `(UsuarioId) WHERE [Ativo] = 1`.
  - `Materias`: `(ConcursoId, Ordem)`.
  - `Topicos`: `(MateriaId, Ordem)` e `(TopicoPaiId)`.

### 2. Consulta sem N+1 para o Edital Verticalizado (RNF-05)
- **Decisão:** Em `EditalVerticalizadoRepository.ObterEditalAtivoAsync(usuarioId)`, abrir um `ApplicationDbContext` curto (`await using`) com `AsNoTracking()` e executar **no máximo 3 consultas planas indexadas** (sem `Include` aninhado de múltiplos níveis):
  1. Projeção do concurso ativo (`Where(c => c.UsuarioId == usuarioId && c.Ativo)`).
  2. Projeção das matérias do concurso (`Where(m => m.ConcursoId == concursoId).OrderBy(m => m.Ordem).ThenBy(m => m.Id)`).
  3. Projeção de todos os tópicos do concurso (`Where(t => t.Materia.ConcursoId == concursoId).OrderBy(t => t.Ordem).ThenBy(t => t.Id)`).
- A montagem da árvore de 3 níveis (`Matéria → Tópico → Subtópico`) é feita em memória em `O(N)` no Service, calculando `EhNoFolha` e preenchendo `MetricasNivelResponse` (tempo estudado `0`, questões feitas `0`, taxa de acerto `0`, conclusão de materiais `0` nesta fase).
- **Motivo:** Elimina N+1 e evita explosão cartesiana de joins aninhados, mantendo resposta muito abaixo de 500ms mesmo em editais extensos.

### 3. Infraestrutura de Extração de Edital via IA (`Infrastructure/IA/`)
- **Decisão:** Criar `IExtratorEditalService` e DTOs `sealed record` (`EditalExtraidoDto`, `MateriaExtraidaDto`, `TopicoExtraidoDto`) em `src/Nomine.Web/Infrastructure/IA/`:
  - `ExtrairDePdfAsync(Stream arquivoPdf, string nomeArquivo, long tamanhoBytes, CancellationToken ct = default)`
  - `ExtrairDeTextoAsync(string textoConteudoProgramatico, CancellationToken ct = default)`
- **Implementação `ExtratorEditalMockService`:**
  - Valida extensão `.pdf`, cabeçalho mágico `%PDF-` e limite máximo de **10 MB** (`10 * 1024 * 1024` bytes) no servidor, além da validação prévia na UI antes do `OpenReadStream`.
  - No modo PDF, simula breve processamento assíncrono e devolve uma estrutura realista de concurso (múltiplas matérias com siglas, pesos 1..5, tópicos e subtópicos) para validar o fluxo completo de revisão. Se o nome do arquivo contiver `"falha"` ou o stream estiver corrompido/vazio, lança `RegraNegocioException` para exercitar o fallback manual (RNF-03).
  - No modo texto colado, realiza parsing heurístico determinístico por linhas (identificando cabeçalhos de matérias, tópicos numerados/principais e subtópicos recuados ou com marcador, gerando siglas automáticas e peso padrão 3) e trata entradas inválidas/vazias com erro amigável.
- **Alternativa descartada:** Acoplar cliente HTTP/SDK de LLM já nesta change — viola `openspec/project.md`, que determina iniciar com Mock desacoplado em desenvolvimento.

### 4. Mapeamento das Fatias Verticais (`Features/Concursos/`) e Contratos
Todas as telas usam `@attribute [Authorize]`, `@rendermode InteractiveServer`, code-behind (`.razor` + `.razor.cs`) e `IUsuarioAtualService` nos Services (nunca recebendo `UsuarioId` da UI):

| Fatia (`Features/Concursos/{Funcionalidade}/`) | Rota | Contratos (`Request` / `Response`) | Fluxo e Responsabilidades |
|---|---|---|---|
| `ListarConcursos/` | `/concursos` | `CriarConcursoRequest`, `EditarConcursoRequest` (DataAnnotations em pt-BR) / `ConcursoResumoResponse` e `ConcursoAtivoResponse` (`sealed record`, incluindo `TotalMaterias` e `TotalTopicos` via projeção SQL sem N+1) | Tela → `IListarConcursosService` → `IListarConcursosRepository` (`IDbContextFactory`). Lista concursos do usuário, cria manualmente (ativando se for o 1º), edita metadados, exclui com promoção automática somente quando o excluído era o ativo e alterna concurso ativo em transação. |
| `ImportarEdital/` | `/concursos/importar` | `ExtrairEditalTextoRequest`, `SalvarEditalImportadoRequest` (com lista de matérias, tópicos e subtópicos) / `EditalRascunhoResponse`, `ConcursoImportadoResponse` (`sealed record`) | Tela → `IImportarEditalService` → `IExtratorEditalService` + `IImportarEditalRepository` (`IDbContextFactory`). Faz upload PDF (≤ 10 MB) ou texto, exibe revisão interativa pré-criação (editar, adicionar, remover, mesclar matérias origem→destino anexando tópicos/subtópicos ao final da matéria destino e renumerando `Ordem` ao salvar, máx. 3 níveis), oferece fallback manual abrindo a etapa de edição manual na própria tela preservando os metadados já digitados, e persiste toda a árvore atomicamente ativando o novo concurso. |
| `EditalVerticalizado/` | `/edital` | `SalvarMateriaRequest`, `SalvarTopicoRequest` / `EditalVerticalizadoResponse`, `MateriaEditalResponse`, `TopicoEditalResponse`, `MetricasNivelResponse` (`sealed record`) | Tela → `IEditalVerticalizadoService` → `IEditalVerticalizadoRepository` (`IDbContextFactory`). Carrega árvore do concurso ativo sem N+1, filtra por busca textual preservando pais, permite CRUD completo de matérias (peso 1..5), tópicos e subtópicos bloqueando 4º nível e validando propriedade por `UsuarioId`. |

### 5. Integração com Navegação (`NavMenu`) e Página Inicial (`/`)
- **Decisão:**
  - Atualizar `Components/Layout/NavMenu.razor` (área `<Authorized>`) incluindo links para **Início** (`/`), **Edital** (`/edital`), **Concursos** (`/concursos`) e **Preferências** (`/conta/preferencias`), mantendo o layout compatível com páginas Static SSR e Interactive Server.
  - Adicionar um componente de leitura enxuto `Components/Layout/ConcursoAtivoBadge.razor` (`.razor.cs` injetando `IListarConcursosService`, nunca Repository/DbContext) exibindo o nome do concurso ativo atual com link direto para `/concursos` para alternância rápida.
  - Evoluir `Components/Pages/Home.razor` (`.razor.cs` injetando `IUsuarioAtualService` e `IListarConcursosService`) para exibir o card do concurso ativo com acesso direto ao `/edital`, contagem de matérias/tópicos e atalho para `/concursos`, ou convite direto para `/concursos/importar` e `/concursos` quando o usuário ainda não tiver concursos.

## Risks / Trade-offs

- **[Restrição de cascata em autorrelacionamento no SQL Server]** → Excluir `Concurso`, `Materia` ou `Topico` pai com `TopicoPaiId` preenchido causaria erro de FK se dependesse de cascata automática do banco. **Mitigação:** `DeleteBehavior.Restrict` em `TopicoPaiId` combinado com remoção explícita em ordem (subtópicos → tópicos raiz → entidade pai) dentro de transação no Repository.
- **[Upload de PDF grande no Blazor Interactive Server]** → Arquivos acima de 10 MB poderiam esgotar memória ou estourar `IOException` no `InputFile`. **Mitigação:** Validar `file.Size > 10 * 1024 * 1024` e extensão `.pdf` antes de chamar `OpenReadStream(10 * 1024 * 1024)` na UI e revalidar o tamanho e assinatura `%PDF-` no `ExtratorEditalMockService`.
- **[Inconsistência de `Ativo = 1` em concorrência]** → Dois cliques simultâneos para ativar concursos diferentes poderiam violar o índice único filtrado. **Mitigação:** Executar a desativação do concurso anterior e ativação do novo dentro de uma mesma transação (`BeginTransactionAsync`) no Repository e desabilitar botões durante operações assíncronas na UI.
- **[Estado do indicador de concurso ativo no `NavMenu` após troca em `/concursos`]** → Como `MainLayout` e `NavMenu` executam em **Static SSR** (compatibilidade com rotas de autenticação), `ConcursoAtivoBadge` não receberia eventos C# de um circuito Interactive Server. **Mitigação:** Manter `ConcursoAtivoBadge` em Static SSR e acionar `NavigationManager.NavigateTo(..., forceLoad: true)` em todas as ações que alteram o concurso ativo (criar 1º concurso, alternar concurso ativo, excluir concurso ativo em `/concursos` e finalizar importação em `/concursos/importar`), garantindo atualização imediata e determinística da barra superior.

## Migration Plan

1. Adicionar entidades (`Concurso`, `Materia`, `Topico`), configurations Fluent API e `DbSet<>` em `ApplicationDbContext`.
2. Gerar a migration `AdicionarConcursosEEditalVerticalizado` via `dotnet tool run dotnet-ef migrations add AdicionarConcursosEEditalVerticalizado --project src/Nomine.Web/Nomine.Web.csproj --output-dir Data/Migrations`.
3. Aplicar a migration no SQL Server local (Docker) via `dotnet tool run dotnet-ef database update --project src/Nomine.Web/Nomine.Web.csproj` e confirmar tabelas e índices (incluindo o índice único filtrado `IX_Concursos_UsuarioId_Ativo`).
4. **Rollback:** Reverter para a migration anterior com `dotnet tool run dotnet-ef database update InicialIdentidadeEPreferencias --project src/Nomine.Web/Nomine.Web.csproj`.
