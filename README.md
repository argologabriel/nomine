# Nomine

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Blazor](https://img.shields.io/badge/Blazor-Interactive%20Server-512BD4?logo=blazor&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver&logoColor=white)
![Architecture](https://img.shields.io/badge/Architecture-Vertical%20Slice-0A66C2)
![Workflow](https://img.shields.io/badge/Workflow-SDD%20%2F%20OpenSpec-16A34A)
![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)

> Plataforma web para planejamento, registro detalhado e acompanhamento individual de estudos para concursos públicos — desenvolvida em **.NET 10 + Blazor** com **Vertical Slice Architecture** e conduzida na prática com **Spec-Driven Development (SDD)** usando **OpenSpec** e **Antigravity CLI**.

---

## 🎯 Sobre o Projeto

### Para estudantes de concursos públicos
Estudar para concursos exige constância e clareza sobre o que falta cobrir no edital. Na prática, muitos candidatos perdem horas montando planilhas manuais, esquecem em qual página de um PDF pararam, não conseguem acompanhar cadernos de questões resolvidos parcialmente e não têm visibilidade real do próprio ritmo.

A **Nomine** nasce para eliminar o atrito entre o planejamento (edital) e a execução diária (teoria e questões), oferecendo um ambiente focado em **evolução individual** — sem rankings públicos, comparações externas ou distrações sociais.

### Como projeto de engenharia e portfólio
Além de resolver um problema real, a Nomine é um projeto prático para consolidar e demonstrar escolhas de arquitetura e engenharia de software moderna:

- **Ecossistema .NET 10** com **Blazor Web App (Interactive Server)**, **EF Core 10** e **ASP.NET Core Identity**.
- **Vertical Slice Architecture** com fronteiras claras por funcionalidade, sem camadas genéricas artificiais.
- **Spec-Driven Development (SDD)** com **OpenSpec** + **Antigravity CLI**, tratando especificações vivas como fonte da verdade antes de escrever código.

---

## 🗺️ Funcionalidades e Status do MVP

O escopo completo do produto está documentado em [`docs/PRD.md`](docs/PRD.md).

### Implementado (MVP 100% concluído)
- [x] **Autenticação e Conta:** cadastro, login, logout, recuperação/redefinição de senha (ASP.NET Core Identity com mensagens em português) e preferências de estudo (meta de taxa de acerto e disponibilidade semanal).
- [x] **Múltiplos Concursos Independentes:** criação, edição, exclusão e alternância de concurso ativo com isolamento total por usuário.
- [x] **Edital Verticalizado Interativo:** estrutura hierárquica em até 3 níveis (**Matéria → Tópico → Subtópico**) com busca, edição contínua, gestão inline de materiais nos nós folha e métricas reais consolidadas por nível (tempo, questões, taxa de acerto e conclusão de materiais).
- [x] **Importação Inteligente de Edital via IA:** upload de PDF (até 10 MB) ou colagem de texto programático, extração estruturada via **Google Gemini** (com provedor `Mock` para desenvolvimento offline) e tela de revisão pré-criação.
- [x] **Ciclo de Estudos e Rotação Guiada:** geração automática proporcional aos pesos e horas semanais (blocos múltiplos de 15 min entre 30 e 90 min, divididos e intercalados), personalização com arrastar-e-soltar via **SortableJS** + controles acessíveis, preservação de edições manuais, regeração explícita e tela `/estudar` com sugestão do próximo tópico folha e material pendente, cronômetro integrado e avanço circular.
- [x] **Materiais e Registro Detalhado de Sessões:** vínculo de materiais de teoria (PDF/aula por página, sem regressão em releituras) e cadernos de questões (parciais ou completos, exibindo total real acima da meta com barra limitada a 100%) aos nós folha, registro rápido/avulso (`/sessoes/registrar` e `/estudar`) e cronômetro auxiliar 100% client-side em JS puro (`wwwroot/js/cronometroEstudo.js`).
- [x] **Histórico e Auditoria de Registros:** listagem paginada (`/sessoes/historico`) com filtros combináveis (matéria, tipo de atividade, intervalo de datas, busca textual insensível a acentos e ordenação), resumo do recorte filtrado, edição inline com validação compartilhada e exclusão com confirmação recalculando automaticamente o progresso dos materiais e do Edital Verticalizado.
- [x] **Painel Inicial e Desempenho Individual:** cartões de resumo rápido na página inicial `/` (contagem regressiva para a prova, horas na semana atual, taxa de acerto geral e sequência de dias consecutivos) e painel `/desempenho` com recortes temporais (**Hoje**, **7 dias**, **30 dias**, **Todo o período**), variação frente ao período anterior e 3 gráficos analíticos com **Chart.js** (Volume diário, Acerto por matéria e Evolução do acerto frente à meta).

### Evolução futura (Versões 2 e 3 — Referência no PRD)
- [ ] **Versão 2 (Retenção e Inteligência):** revisão espaçada automática (24h/7d/30d), projeção de fechamento do edital, diário de erros por tópico, simulados completos, Modo Reta Final e reaproveitamento entre concursos.
- [ ] **Versão 3 (Ecossistema e Produtividade):** catálogo compartilhado de editais verticalizados e extensão de navegador para captura de questões.

---

## 🏗️ Arquitetura e Decisões Técnicas

As convenções e restrições arquiteturais completas estão documentadas em [`openspec/project.md`](openspec/project.md).

### Vertical Slice Architecture
Em vez de separar o código por camadas horizontais monolíticas, cada funcionalidade agrupa sua UI, contratos (`Request`/`Response`), regra de negócio (`Service`) e acesso a dados (`Repository`) na mesma pasta, seguindo um fluxo unidirecional rigoroso:

```text
Tela (.razor / .razor.cs) ➔ Service ➔ Repository ➔ EF Core / SQL Server
```

### Decisões de engenharia em destaque
- **EF Core seguro em circuitos longos do Blazor Server:** os `Repositories` utilizam `IDbContextFactory<ApplicationDbContext>` criando contextos curtos (`await using`) por operação e `AsNoTracking()` em leituras, evitando conflitos de concorrência e acúmulo no `ChangeTracker`.
- **Separação de responsabilidades na UI:** arquivos `.razor` concentram marcação HTML/Bootstrap 5.3 e bindings simples, enquanto o code-behind (`.razor.cs`) gerencia estado, chamadas assíncronas e tratamento de exceções customizadas de domínio (`RegraNegocioException`, `RecursoNaoEncontradoException`, `AcessoNegadoException`).
- **Segurança e isolamento por padrão:** todas as rotas autenticadas exigem `[Authorize]` e todas as consultas/operações filtram explicitamente pelo `UsuarioId` do usuário autenticado.
- **Integração com IA desacoplada:** abstração `IExtratorEditalService` selecionável por configuração (`IA:Provedor` = `Gemini` ou `Mock`), com normalização defensiva da resposta e credenciais isoladas via `User Secrets`.
- **UI enxuta:** uso prioritário de **Bootstrap 5.3** nativo, restringindo JS Interop estritamente ao que exige bibliotecas especializadas (Chart.js, SortableJS e cronômetro client-side).

---

## 📐 Spec-Driven Development (SDD) com OpenSpec + Antigravity CLI

Este repositório adota **Spec-Driven Development** para alinhar negócio, arquitetura e implementação com assistência de IA (**Antigravity CLI**), mantendo rastreabilidade total das decisões:

1. **Fonte da verdade:** [`docs/PRD.md`](docs/PRD.md) define requisitos de negócio e [`openspec/project.md`](openspec/project.md) estabelece padrões e restrições técnicas.
2. **Planejamento por Change:** cada entrega nasce com artefatos estruturados (`proposal`, `specs`, `design` e `tasks`) revisados antes da implementação.
3. **Implementação guiada e versionada:** o código é entregue de forma incremental seguindo *Conventional Commits* em português (ex.: `feat(concursos): ...`).
4. **Especificações vivas:** ao concluir uma entrega, a change é arquivada em [`openspec/changes/archive/`](openspec/changes/archive/) e os requisitos consolidados passam a compor [`openspec/specs/`](openspec/specs/).

---

## 🛠️ Stack Tecnológica

| Camada / Área | Tecnologia |
| :--- | :--- |
| **Runtime & Linguagem** | .NET 10, C# (`Nullable` e `ImplicitUsings` habilitados, solução `.slnx`) |
| **Frontend / Web** | Blazor Web App (Interactive Server), Bootstrap 5.3, SortableJS e Chart.js (JS Interop) |
| **Persistência** | SQL Server 2022 (Docker), Entity Framework Core 10 (Fluent API) |
| **Autenticação** | ASP.NET Core Identity |
| **Extração de Editais (IA)** | Google Gemini API (HTTP + JSON) com fallback `Mock` |
| **Fluxo de Engenharia** | OpenSpec (SDD) + Antigravity CLI |

---

## 📁 Estrutura do Repositório

```text
Nomine/
├── docs/
│   └── PRD.md                          # Documento de Requisitos do Produto
├── openspec/
│   ├── project.md                      # Contexto técnico, padrões e restrições
│   ├── specs/                          # Especificações vivas consolidadas
│   └── changes/archive/                # Histórico auditável de changes entregues
├── src/
│   ├── Nomine.slnx
│   └── Nomine.Web/
│       ├── Components/                 # Layout, rotas e componentes compartilhados (JS Interop)
│       ├── Data/                       # DbContext, Entities, Fluent API e Migrations
│       ├── Exceptions/                 # Exceções customizadas de domínio
│       ├── Features/                   # Fatias verticais por módulo e funcionalidade
│       │   ├── Conta/
│       │   ├── Concursos/
│       │   ├── Ciclo/
│       │   ├── Sessoes/
│       │   └── Desempenho/
│       ├── Infrastructure/             # Autenticação, E-mail (dev) e Extrator de IA
│       ├── wwwroot/                    # Assets locais (Bootstrap, SortableJS, Chart.js) e módulos JS Interop
│       └── Program.cs
├── docker-compose.yml                  # SQL Server 2022 para desenvolvimento local
├── dotnet-tools.json                   # Ferramenta local dotnet-ef 10
└── .env.example                        # Modelo de variáveis do Docker Compose
```

---

## 🚀 Como Executar Localmente

### Pré-requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (ou Docker Engine com Compose)

### Passo a passo

1. **Clone o repositório:**
   ```bash
   git clone https://github.com/argologabriel/nomine.git
   cd nomine
   ```

2. **Configure o arquivo `.env` e suba o SQL Server via Docker:**
   ```bash
   cp .env.example .env
   # Edite o arquivo .env se desejar alterar SA_PASSWORD ou SQL_PORT
   docker compose up -d
   ```

3. **Configure os segredos locais (`User Secrets`):**
   Substitua `<SUA_SA_PASSWORD>` pela senha definida no `.env`:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=NomineDb;User Id=sa;Password=<SUA_SA_PASSWORD>;TrustServerCertificate=True;" --project src/Nomine.Web
   ```

   **Configuração da IA (importação de edital):**
   - Para usar a **Google Gemini API**, adicione sua chave via User Secrets:
     ```bash
     dotnet user-secrets set "IA:Gemini:ApiKey" "<SUA_GEMINI_API_KEY>" --project src/Nomine.Web
     ```
   - Para rodar **sem chave de API** (modo offline/simulado), defina o provedor como `Mock`:
     ```bash
     dotnet user-secrets set "IA:Provedor" "Mock" --project src/Nomine.Web
     ```

4. **Restaure a ferramenta local do EF Core e aplique as migrations:**
   ```bash
   dotnet tool restore
   dotnet ef database update --project src/Nomine.Web
   ```

5. **Execute a aplicação:**
   ```bash
   dotnet run --project src/Nomine.Web
   ```

---

## 📄 Licença

Este projeto está licenciado sob a licença **MIT** — consulte o arquivo [LICENSE](LICENSE) para mais detalhes.
