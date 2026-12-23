# Design

## Context

O repositório atualmente contém apenas a documentação de produto (`docs/PRD.md`) e as definições arquiteturais (`openspec/project.md`), com `src/` vazio e ambiente local utilizando .NET SDK 10.0.405 e Docker 29.x. Para motivação e escopo funcional, ver `proposal.md` e as especificações em `specs/conta/autenticacao/spec.md` e `specs/conta/preferencias-estudo/spec.md`.

Restrições arquiteturais determinantes para este design (`openspec/project.md`):
- .NET 10 com Blazor Web App em modo **Interactive Server**.
- **Bootstrap 5.3 exclusivo** para layout, estilos e componentes (nenhuma biblioteca frontend/JS adicional).
- **Vertical Slice Architecture** com fluxo unidirecional rigoroso (`Tela -> Service -> Repository -> EF Core`).
- Repositories utilizando `IDbContextFactory<ApplicationDbContext>` (`await using` e `AsNoTracking()` em leituras), convivendo com o `DbContext` scoped exigido pelo ASP.NET Core Identity.
- Isolamento estrito por `UsuarioId` em todas as consultas e alterações.

## Goals / Non-Goals

**Goals:**
- Estruturar `src/Nomine.slnx` e `src/Nomine.Web/` prontos para evoluir por fatias verticais em `Features/{Modulo}/{Funcionalidade}/`.
- Prover ambiente SQL Server 2022 reproduzível via Docker Compose sem segredos hardcoded no Git.
- Integrar ASP.NET Core Identity com Blazor Interactive Server garantindo escrita segura de cookies de autenticação e convivência limpa com `IDbContextFactory<ApplicationDbContext>`.
- Implementar o Módulo Conta (`Features/Conta/`) com contratos tipados (`Request`/`Response`), validações em português, exceções customizadas e consultas sem N+1.

**Non-Goals:**
- Criar abstrações genéricas de repositório (`IRepository<T>`) ou camadas horizontais separadas por projeto.
- Criar entidades de domínio de módulos futuros (`Concurso`, `Materia`, `Topico`, `Material`, `Sessao`).
- Configurar envio real de e-mail SMTP/transacional (permanece desacoplado via `IEmailSender` Mock/Dev).
- Criar projetos de testes automatizados nesta fase.

## Decisions

### 1. Modo de renderização: Static SSR nas rotas de cookie de autenticação + Interactive Server nas telas autenticadas
- **Decisão:** Configurar as telas que alteram cookies HTTP via `SignInManager` (`Login`, `Cadastrar` e endpoint/ação `Sair`) para executar em **Static SSR** (requisição HTTP padrão com antiforgery), enquanto as telas autenticadas interativas (como `PreferenciasEstudo` e módulos futuros) executam em **Interactive Server** (`@rendermode InteractiveServer`).
- **Motivo:** No Blazor Interactive Server, o circuito roda sobre SignalR (WebSocket) e não permite modificar cabeçalhos `Set-Cookie` da resposta HTTP após o handshake. Executar login/cadastro/logout em Static SSR segue o padrão oficial do Blazor Web App .NET 10 com ASP.NET Core Identity, evitando exceções de headers read-only e preservando proteção antiforgery.
- **Alternativa descartada:** Manter `@rendermode InteractiveServer` global no `Routes.razor` e criar endpoints auxiliares separados para cada tela de auth — adicionaria redirecionamentos extras e complexidade desnecessária.

### 2. Convivência entre `IDbContextFactory<ApplicationDbContext>` e ASP.NET Core Identity
- **Decisão:** Registrar `AddDbContextFactory<ApplicationDbContext>(options => options.UseSqlServer(connectionString))` (com lifetime padrão compatível) e registrar `AddScoped(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext())` para satisfazer `AddEntityFrameworkStores<ApplicationDbContext>()` do Identity.
- **Motivo:** Os Repositories da aplicação sempre injetam `IDbContextFactory<ApplicationDbContext>` e abrem um `ApplicationDbContext` curto (`await using`) por operação (evitando concorrência de `DbContext` no circuito Blazor Server), enquanto o Identity continua recebendo um `ApplicationDbContext` scoped em requisições HTTP de autenticação sem conflito de escopo no container de DI.
- **Alternativa descartada:** Usar apenas `AddDbContext` scoped — viola `openspec/project.md` e causa falhas de concorrência em componentes Interactive Server.

### 3. Separação de `Usuario` (Identity) e `PreferenciaEstudo` (1:1 por `UsuarioId`)
- **Decisão:** Estender `IdentityUser` na entidade `Usuario` (`Data/Entities/Usuario.cs`) apenas com metadados de identidade (`Nome`, `DataCriacaoUtc`) e propriedade de navegação `PreferenciaEstudo?`, mapeados via `Data/Configurations/UsuarioConfiguration.cs` (`Nome` obrigatório, máx. 120; `DataCriacaoUtc` obrigatório). Modelar as preferências do RF-02 na entidade dedicada `PreferenciaEstudo` (`Data/Entities/PreferenciaEstudo.cs`), com método de fábrica `PreferenciaEstudo.CriarPadrao()`, relacionamento 1:1 obrigatório com `Usuario` (`UsuarioId` como chave estrangeira com índice único) e mapeamento via `IEntityTypeConfiguration<PreferenciaEstudo>` em `Data/Configurations/PreferenciaEstudoConfiguration.cs`.
- **Campos de `PreferenciaEstudo`:**
  - `Id` (`int`, PK)
  - `UsuarioId` (`string`, FK única para `Usuario.Id`, obrigatório)
  - `MetaTaxaAcerto` (`decimal(5,2)`, padrão `75.00m`, faixa 1..100)
  - `ModoDisponibilidade` (`ModoDisponibilidadeSemanal`: `TotalSemanal = 1`, `PorDiaSemana = 2`)
  - `HorasSemanaisTotais` (`decimal(5,2)`, sempre consolidado; no modo `PorDiaSemana` é a soma exata dos 7 dias)
  - `HorasSegunda`, `HorasTerca`, `HorasQuarta`, `HorasQuinta`, `HorasSexta`, `HorasSabado`, `HorasDomingo` (`decimal(4,2)`, zerados quando `ModoDisponibilidade == TotalSemanal`)
  - `AtualizadoEmUtc` (`DateTime`)
- **Motivo:** Evita acoplar mutações de preferências de estudo aos stamps de segurança do `UserManager<Usuario>`, simplifica consultas isoladas por `UsuarioId` via `IDbContextFactory` (consulta única indexada, sem `Include` nem N+1) e entrega `HorasSemanaisTotais` pronto para leitura direta pelo futuro Ciclo de Estudos (RF-07).
- **Alternativa descartada:** Adicionar todas as colunas de disponibilidade diretamente na tabela `AspNetUsers` — mistura responsabilidades de autenticação com regras de estudo e força updates via `UserManager`.

### 4. Mapeamento das Fatias Verticais (`Features/Conta/`) e Contratos
Todas as telas utilizam code-behind (`.razor` + `.razor.cs`), sem injetar `ApplicationDbContext`, `Repository`, `UserManager` ou `SignInManager` diretamente em componentes Blazor:

| Fatia (`Features/Conta/{Funcionalidade}/`) | Rota | Contratos (`Request` / `Response`) | Fluxo |
|---|---|---|---|
| `Cadastrar/` | `/conta/cadastrar` | `CadastrarRequest` (`Nome`, `Email`, `Senha`, `ConfirmarSenha` com DataAnnotations em pt-BR) / `CadastrarResponse` (`sealed record`) | Tela -> `ICadastrarService` -> `UserManager`/`SignInManager` (inicializando `Usuario.PreferenciaEstudo = PreferenciaEstudo.CriarPadrao()` atomicamente na mesma transação) |
| `Login/` | `/conta/entrar` | `LoginRequest` (`Email`, `Senha`, `LembrarMe`) / `LoginResponse` (`sealed record`) | Tela -> `ILoginService` -> `SignInManager` (validação de `returnUrl` via `NavigationManager`/URI local) |
| `Sair/` | `POST /conta/sair` | Endpoint mínimo com validação antiforgery | Form POST no `NavMenu` -> `ISairService` -> `SignInManager.SignOutAsync()` -> redirect `/conta/entrar` |
| `EsqueciSenha/` | `/conta/esqueci-senha` | `EsqueciSenhaRequest` (`Email`) / `EsqueciSenhaResponse` (`sealed record`) | Tela -> `IEsqueciSenhaService` -> `UserManager` + `IEmailSender<Usuario>` (Mock/Dev loga link com token codificado em Base64Url) |
| `RedefinirSenha/` | `/conta/redefinir-senha` | `RedefinirSenhaRequest` (`Email`, `Token`, `NovaSenha`, `ConfirmarNovaSenha`) / `RedefinirSenhaResponse` (`sealed record`) | Tela -> `IRedefinirSenhaService` -> `UserManager.ResetPasswordAsync` |
| `PreferenciasEstudo/` | `/conta/preferencias` (`[Authorize]`, Interactive Server) | `SalvarPreferenciasEstudoRequest` (`MetaTaxaAcerto`, `ModoDisponibilidade`, `HorasSemanaisTotais`, `HorasSegunda`..`HorasDomingo`) / `PreferenciasEstudoResponse` (`sealed record`) | Tela -> `IPreferenciasEstudoService` -> `IPreferenciasEstudoRepository` (`IDbContextFactory<ApplicationDbContext>`) |

- **Política do Identity e Claims de Identidade:** Configurar explicitamente `SignIn.RequireConfirmedAccount = false`, `User.RequireUniqueEmail = true` e política mínima de senha (mínimo 8 caracteres, exigindo dígito, letra maiúscula e letra minúscula, sem exigir caractere especial obrigatório para reduzir atrito, alinhada ao `IdentityErrorDescriberPortugues`). Registrar `UsuarioClaimsPrincipalFactory : UserClaimsPrincipalFactory<Usuario>` (em `Infrastructure/Autenticacao/`) para incluir a claim de nome (`ClaimTypes.GivenName`) no cookie de autenticação, permitindo exibir `Usuario.Nome` no `NavMenu` e na página inicial sem consultas adicionais ao banco. Registrar `EmailSenderDev : IEmailSender<Usuario>` (`Microsoft.AspNetCore.Identity.IEmailSender<Usuario>`).

- **Identidade do usuário autenticado:** Criar um serviço transversal `IUsuarioAtualService` / `UsuarioAtualService` (em `Infrastructure/Autenticacao/`, registrado como `Scoped`) que lê `ClaimTypes.NameIdentifier` via `AuthenticationStateProvider` e lança `AcessoNegadoException` se o usuário não estiver autenticado. Assim, `PreferenciasEstudoService` obtém o `UsuarioId` sempre da sessão autenticada (nunca de parâmetros manipuláveis pela UI).
- **Consultas EF Core sem N+1:** `PreferenciasEstudoRepository` executa:
  - Leitura: consulta única filtrada por `UsuarioId` usando `await using var context = await _contextFactory.CreateDbContextAsync(ct)` com `AsNoTracking()` e projeção direta para entidade/DTO sem carregar `Usuario`.
  - Escrita (upsert): busca por `UsuarioId` no mesmo `DbContext` curto, insere ou atualiza os campos e executa `SaveChangesAsync(ct)`.
- **Página inicial autenticada (`/`):** Tela inicial mínima protegida por `[Authorize]` apresentando boas-vindas ao estudante e atalho para Preferências de Estudo, pronta para ser evoluída pelo Painel Inicial / Concurso Ativo nas próximas changes.

### 5. Exceções Customizadas e Tratamento na UI
- **Decisão:** Criar `RegraNegocioException`, `RecursoNaoEncontradoException` e `AcessoNegadoException` em `Exceptions/`. Os Services lançam essas exceções em violações de domínio e os `.razor.cs` capturam explicitamente exibindo alertas Bootstrap 5.3 amigáveis em português sem vazar stack traces ou detalhes técnicos.

### 6. Ambiente SQL Server via Docker e Gestão de Segredos
- **Decisão:**
  - `docker-compose.yml` na raiz com imagem `mcr.microsoft.com/mssql/server:2022-latest`, `MSSQL_PID=Developer`, volume nomeado `nomine_sqlserver_data`, porta `${SQL_PORT:-1433}:1433`, senha lida de `${SA_PASSWORD}` e `healthcheck` via `/opt/mssql-tools18/bin/sqlcmd` com `-C`.
  - `.env.example` versionado com instruções de preenchimento; `.env` listado no `.gitignore`.
  - `appsettings.Development.json` contendo apenas template sem senha real (ou `ConnectionStrings:DefaultConnection` vazia/placeholder) e documentação para configurar a connection string via `dotnet user-secrets` no projeto `Nomine.Web`.
- **Motivo:** Garante zero credenciais sensíveis no Git e reprodutibilidade rápida em qualquer máquina com Docker.

## Risks / Trade-offs

- **[Mistura de Static SSR e Interactive Server no layout]** → Em páginas Static SSR (`Login`, `Cadastrar`, `EsqueciSenha`, `RedefinirSenha`), eventos `@onclick` de Blazor não disparam. **Mitigação:** Manter formulários dessas páginas usando `<EditForm FormName="..." Method="post">` nativo do Blazor SSR, botão de Logout como `<form method="post" action="/conta/sair">` com `<AntiforgeryToken />`, e menu responsivo usando exclusivamente o colapso nativo do Bootstrap 5.3 (`data-bs-toggle="collapse"`).
- **[`NavigationManager.NavigateTo` em Static SSR]** → Em requisições Static SSR, `NavigateTo` lança `NavigationException` internamente para emitir o redirecionamento HTTP 302; um bloco `catch (Exception)` amplo ao redor do redirecionamento quebraria a navegação. **Mitigação:** Chamar `NavigateTo` fora de blocos `try/catch` (capturando apenas exceções customizadas de negócio durante a chamada ao Service).
- **[Conflito de validação condicional em `PreferenciasEstudo`]** → Alternar entre `TotalSemanal` e `PorDiaSemana` pode deixar campos do modo inativo inconsistentes. **Mitigação:** Validar coerentemente no `PreferenciasEstudoService` conforme `ModoDisponibilidade`: no modo `PorDiaSemana`, exigir cada dia em `[0, 24]` e soma em `(0, 168]` gravando a soma em `HorasSemanaisTotais`; no modo `TotalSemanal`, exigir `HorasSemanaisTotais` em `(0, 168]` e zerar os campos diários antes de persistir.
- **[Token de recuperação de senha na query string]** → Tokens do Identity contêm caracteres `+`, `/` e `=` que podem ser corrompidos na URL. **Mitigação:** Codificar com `WebEncoders.Base64UrlEncode` ao gerar o link em `EsqueciSenhaService` e decodificar com `WebEncoders.Base64UrlDecode` em `RedefinirSenhaService`, tratando erros de decodificação como token inválido com mensagem amigável.
- **[Mensagens padrão do Identity em inglês]** → `IdentityErrorDescriber` padrão retorna erros em inglês. **Mitigação:** Registrar um `IdentityErrorDescriberPortugues` customizado no `AddIdentityCore` / `AddIdentity` mapeando os códigos comuns (`DuplicateEmail`, `DuplicateUserName`, `PasswordTooShort`, `PasswordRequiresDigit`, `PasswordRequiresUpper`, `PasswordRequiresLower`, `PasswordRequiresNonAlphanumeric`, `InvalidToken`) para mensagens claras em português.

## Migration Plan

1. Copiar `.env.example` para `.env`, definir uma `SA_PASSWORD` forte local e subir o banco com `docker compose up -d`.
2. Configurar a connection string no `Nomine.Web` via `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..."` apontando para o container SQL Server local.
3. Gerar a migration inicial (`InicialIdentidadeEPreferencias`) via `dotnet ef migrations add` em `Data/Migrations/` e aplicar com `dotnet ef database update`.
4. **Rollback:** Como se trata do schema inicial (greenfield), rollback consiste em reverter o banco com `dotnet ef database update 0` ou recriar o volume Docker (`docker compose down -v`).
