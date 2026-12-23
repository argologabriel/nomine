# Proposal

## Why

O repositório do Nomine possui apenas a documentação inicial (`docs/PRD.md`) e as definições arquiteturais (`openspec/project.md`), sem solução executável nem banco de dados local configurado. Estabelecer a fundação técnica da aplicação web (.NET 10 / Blazor Interactive Server, SQL Server via Docker e ASP.NET Core Identity) junto com o Módulo 1 (**Autenticação e Conta — RF-01 e RF-02**) desbloqueia todos os módulos de negócio subsequentes com isolamento de dados por usuário (`UsuarioId`) desde o primeiro commit de código.

## What Changes

- **Ambiente local e configuração do repositório (raiz):**
  - Criação de `.gitignore` adequado para projetos .NET/Blazor e arquivos locais sensíveis (`.env`, `bin/`, `obj/`, `.vs/`).
  - Criação de `docker-compose.yml` para SQL Server 2022 em desenvolvimento com volume persistente, porta configurável (padrão `1433`) e `healthcheck`.
  - Criação de `.env.example` documentando as variáveis de ambiente necessárias para o banco local (`SA_PASSWORD` e porta), sem credenciais reais versionadas.
- **Fundação técnica em `src/`:**
  - Criação da solução `src/Nomine.slnx` e do projeto `src/Nomine.Web/Nomine.Web.csproj` em .NET 10 (Blazor Web App em modo Interactive Server).
  - Configuração de Bootstrap 5.3 exclusivo com layout responsivo (`MainLayout`, `NavMenu` com estado de autenticação condicional e páginas de erro/não encontrado).
  - Configuração do `ApplicationDbContext` com EF Core (.NET 10) e ASP.NET Core Identity sobre a entidade customizada `Usuario`, registrando `AddDbContextFactory<ApplicationDbContext>` para uso nos Repositories mantendo compatibilidade com o `DbContext` scoped do Identity, connection string via `appsettings.Development.json` / User Secrets e migration inicial.
  - Criação das exceções customizadas de negócio em `Exceptions/` (`RegraNegocioException`, `RecursoNaoEncontradoException`, `AcessoNegadoException`).
  - Criação da implementação Mock/Dev de `IEmailSender<Usuario>` em `Infrastructure/Email/` registrando no log/console os links de recuperação de senha.
- **Módulo 1 — Autenticação e Conta (`Features/Conta/` em Vertical Slice):**
  - Implementação do **RF-01 (Acesso):** cadastro de usuário, login, logout e fluxo completo de recuperação de senha (solicitar recuperação e redefinir senha), com rotas, validações e mensagens em português e proteção `[Authorize]` nas áreas autenticadas com redirecionamento para login.
  - Implementação do **RF-02 (Preferências de Estudo):** tela autenticada para consultar e salvar a meta padrão de taxa de acerto (%) e a disponibilidade de horas semanais (por dia da semana ou total semanal), isoladas por `UsuarioId`.

### Fora de Escopo

Para manter o recorte enxuto e aderente ao MVP de `docs/PRD.md`, esta change **não** inclui:
- Criação e gestão de concursos, Edital Verticalizado e importação inteligente via IA (`IExtratorEditalService`) — RF-03 a RF-06.
- Ciclo de Estudos, geração automática ou arrastar-e-soltar (SortableJS) — RF-07 a RF-09.
- Materiais de estudo, registro de sessões, cronômetro client-side, histórico e painel/gráficos de desempenho (Chart.js) — RF-10 a RF-19.
- Recursos de V2/V3 (revisão espaçada, simulados, catálogo compartilhado, extensão) ou itens fora de escopo do produto (rankings e recursos sociais).
- Integração com provedor real de envio de e-mail SMTP/transacional (somente implementação Mock/Dev).
- Projetos ou arquivos de testes unitários automatizados.

## Capabilities

### New Capabilities

- `conta/autenticacao`: Fluxo de cadastro, login, logout, recuperação e redefinição de senha via ASP.NET Core Identity (com `IEmailSender` desacoplado), controle de acesso por `[Authorize]` com redirecionamento para login e navegação condicional no layout responsivo.
- `conta/preferencias-estudo`: Consulta e atualização das preferências individuais de estudo do usuário autenticado (meta padrão de taxa de acerto e disponibilidade semanal de horas por dia da semana ou total semanal), com isolamento estrito por `UsuarioId`.

### Modified Capabilities

*(Nenhuma — primeira change do projeto.)*

## Impact

- **Repositório (raiz):** adição de `.gitignore`, `docker-compose.yml` e `.env.example`.
- **Código (`src/`):** criação da solução `src/Nomine.slnx`, projeto `src/Nomine.Web/`, estrutura base (`Components/Layout/`, `Data/`, `Exceptions/`, `Infrastructure/Email/`, `Features/Conta/`), migration inicial do EF Core e configuração de DI/Identity em `Program.cs`.
- **Dependências NuGet (.NET 10):** pacotes oficiais Microsoft para EF Core SQL Server, EF Core Tools/Design e ASP.NET Core Identity EF Core.
- **Dependências Frontend:** exclusivamente Bootstrap 5.3 (sem pacotes JS externos nesta change).
- **Infraestrutura local:** container Docker do SQL Server 2022 acessível localmente pela porta configurada no `.env` (padrão `1433`).
