# Contexto do Projeto: Nomine

## 1. Visão Geral
O **Nomine** é uma plataforma web para planejamento, registro detalhado e acompanhamento individual da evolução de estudantes para concursos públicos.
A fonte da verdade de negócio (escopo, requisitos funcionais e glossário) está definida no PRD do produto.

---

## 2. Stack Tecnológica
* **Plataforma:** .NET 10 (C#)
* **Aplicação Web:** Blazor Web App (Modo **Interactive Server**)
* **Interface / Estilização:** Bootstrap 5.3 exclusivo para layout, estilos e componentes de UI (com exceções pontuais via JS Interop apenas para **Chart.js** e **SortableJS**)
* **Banco de Dados:** SQL Server (rodando via **Docker** no ambiente de desenvolvimento, com connection string configurável em `appsettings.Development.json` / `User Secrets`)
* **Acesso a Dados (ORM):** Entity Framework Core (.NET 10) com `IDbContextFactory<ApplicationDbContext>` nos Repositories
* **Autenticação e Segurança:** ASP.NET Core Identity (gestão de usuários, cookies e hash seguro de senhas)
* **Validação:** `System.ComponentModel.DataAnnotations` nos objetos de Request

---

## 3. Arquitetura: Vertical Slice Architecture
O projeto é organizado por **funcionalidade (fatia vertical)**, evitando camadas horizontais monolíticas desnecessárias. Cada funcionalidade agrupa sua tela, contratos, regra de negócio e acesso a dados no mesmo contexto.

### Estrutura de Pastas Sugerida
```text
docs/
└── PRD.md
src/
├── Nomine.slnx
└── Nomine.Web/
    ├── Nomine.Web.csproj
    ├── Components/
    │   ├── Layout/             # MainLayout, NavMenu, componentes estruturais
    │   └── Shared/             # Componentes customizados (apenas quando o Bootstrap não atender)
    ├── Data/
    │   ├── ApplicationDbContext.cs
    │   ├── Entities/           # Entidades de domínio mapeadas pelo EF Core
    │   ├── Configurations/     # Fluent API (IEntityTypeConfiguration<T>)
    │   └── Migrations/
    ├── Exceptions/             # Exceções customizadas de negócio (ex.: RegraNegocioException, RecursoNaoEncontradoException)
    ├── Features/
    │   └── {Modulo}/           # Ex.: Concursos, Ciclo, Sessoes, Desempenho, Conta
    │       └── {Funcionalidade}/ # Ex.: ImportarEdital, RegistrarSessao, ListarHistorico
    │           ├── {Funcionalidade}.razor
    │           ├── {Funcionalidade}.razor.cs
    │           ├── {Funcionalidade}Request.cs
    │           ├── {Funcionalidade}Response.cs
    │           ├── I{Funcionalidade}Service.cs
    │           ├── {Funcionalidade}Service.cs
    │           ├── I{Funcionalidade}Repository.cs
    │           └── {Funcionalidade}Repository.cs
    ├── Infrastructure/
    │   ├── IA/                 # Interfaces e implementações de IA (ex.: IExtratorEditalService; Mock em dev)
    │   └── Email/              # Implementação de IEmailSender do Identity (Mock/log em dev)
    ├── wwwroot/
    │   └── js/                 # Módulos JS próprios (cronômetro client-side e interop de Chart.js / SortableJS)
    └── Program.cs
```

---

## 4. Fluxo de Responsabilidades

Toda funcionalidade deve respeitar rigorosamente o fluxo unidirecional abaixo:

`Tela (.razor / .razor.cs)` ➔ `Service` ➔ `Repository` ➔ `EF Core / SQL Server`

1. **Telas (`.razor` e `.razor.cs`):**
* Mínimo de código C# possível no arquivo `.razor` (apenas marcação HTML/Bootstrap e bindings simples).
* Toda lógica de interface (chamadas assíncronas, estado de carregamento, exibição de alertas e captura de exceções) deve ficar no code-behind (`.razor.cs`).
* **Proibido:** Injetar `ApplicationDbContext` ou `Repository` diretamente em componentes Blazor. Telas só conversam com `Services`.


2. **Services (`I*Service` / `*Service`):**
* Concentram 100% das regras de negócio, validações de domínio, orquestração e mapeamento entre `Request`/`Response` e entidades.
* Recebem `Request` e retornam `Response` (ou `Task` em operações sem retorno).
* Lançam **exceções customizadas** quando uma regra de negócio for violada ou um recurso não for encontrado.


3. **Repositories (`I*Repository` / `*Repository`):**
* Responsáveis exclusivamente por consultas e persistência via Entity Framework Core.
* Utilizam `IDbContextFactory<ApplicationDbContext>` para criar um `DbContext` de vida curta (`await using`) por operação, evitando conflitos de concorrência e acúmulo no `ChangeTracker` durante circuitos longos do Blazor Server.
* Utilizar `AsNoTracking()` em consultas puramente de leitura.
* Não devem conter regras de negócio.
* Sempre filtrar dados pelo `UsuarioId` autenticado para garantir isolamento.



---

## 5. Convenções de Código e Padrões

* **Idioma:** Todo o domínio (entidades, services, repositories, requests, responses, rotas, textos de tela e comentários) deve ser escrito em **português**.
* **Interface, Componentização e JS Interop:**
* Priorizar sempre os componentes prontos e utilitários nativos do **Bootstrap 5.3** (cards, accordions, tabelas, badges, modais, alertas, barras de progresso, etc.).
* Criar componentes Blazor manuais em `Components/Shared/` **somente** para o que o Bootstrap não atender diretamente ou quando houver comportamento interativo complexo que precise ser reaproveitado.
* **Exceções únicas de bibliotecas JS externas:** apenas **Chart.js** (gráficos do Painel de Desempenho) e **SortableJS** (arrastar-e-soltar do Ciclo de Estudos), sempre encapsuladas via Blazor JS Interop em `Components/Shared/`. **Nenhuma outra biblioteca frontend/JS pode ser adicionada sem comunicação e aprovação prévia.**
* **Cronômetro Client-Side:** O cronômetro de estudo roda 100% no navegador via módulo JS puro próprio em `wwwroot/js/` (calculado por timestamps, com persistência opcional em `localStorage`), sem requisições contínuas ao servidor; a comunicação com o Blazor ocorre apenas quando o usuário finaliza/confirma para preencher o formulário de registro.


* **Modelagem Hierárquica do Edital:**
* A árvore de até 3 níveis (**Matéria -> Tópico -> Subtópico**) deve ser modelada com autorrelacionamento opcional (`TopicoPaiId`) na entidade `Topico`, limitando a profundidade a 1 nível de subtópico e vinculando materiais e sessões aos nós folha.


* **Requests e Responses:**
* Utilizar `sealed record` para `Response` (imutabilidade e contrato fechado).
* Utilizar classes ou `sealed record` com propriedades `set` (compatível com `EditForm` do Blazor) e atributos de **DataAnnotations** (`[Required]`, `[Range]`, `[StringLength]`, etc.) nos `Request` com mensagens de erro em português.


* **Tratamento de Erros (Exceções Customizadas):**
* Utilizar exceções específicas em `Exceptions/` (ex.: `RegraNegocioException`, `RecursoNaoEncontradoException`, `AcessoNegadoException`).
* As telas capturam essas exceções no `.razor.cs` para exibir feedback amigável ao usuário (alertas/toasts Bootstrap) sem expor detalhes técnicos.


* **Injeção de Dependência e EF Core:**
* Registrar `Services` e `Repositories` com ciclo de vida **Scoped**.
* Registrar `AddDbContextFactory<ApplicationDbContext>` para uso nos Repositories (operações isoladas por `DbContext` curto), mantendo compatibilidade com o `DbContext` scoped utilizado pelo ASP.NET Core Identity.


* **Serviços Externos (IA e E-mail):**
* **Extração de Edital via IA (`IExtratorEditalService`):** abstraída sem acoplamento a provedor específico; iniciada com uma implementação **Mock** em desenvolvimento (provedor real será escolhido posteriormente e configurado via `User Secrets` / variáveis de ambiente). Limite de upload de PDF: **10 MB**.
* **Envio de E-mail (`IEmailSender` do Identity):** segue o mesmo padrão desacoplado — implementação **Mock/Dev** em desenvolvimento (registrando o link de recuperação de senha no log/console), pronta para plugar provedor SMTP/transacional real via configuração.


* **Testes Automatizados:**
* Não é obrigatório gerar projetos ou arquivos de testes unitários nesta fase do projeto.


* **Padrão de Commits:**
* Seguir o formato `<tipo>(<modulo>): <descricao>` (padrão Conventional Commits), como em `feat(modulo): descricao`.
* Utilizar tipos semânticos (`feat`, `fix`, `refactor`, `docs`, `style`, `chore`, etc.), indicando o módulo afetado (ex.: `concursos`, `ciclo`, `sessoes`, `desempenho`, `conta`) e uma descrição objetiva em **português** (ex.: `feat(sessoes): adicionar registro de sessão de estudo`).



---

## 6. Segurança e Isolamento

* Autenticação e criptografia/hash de senhas gerenciadas nativamente pelo **ASP.NET Core Identity**.
* Todas as telas autenticadas devem exigir usuário logado (`[Authorize]`).
* Nenhuma consulta ou alteração de concurso, matéria, tópico, material ou sessão pode ser executada sem validar que o registro pertence ao usuário autenticado.

---

## 7. Restrições (O que NÃO fazer)

* Não criar componentes Blazor customizados para elementos que o Bootstrap 5.3 já resolve nativamente.
* Não criar repositórios genéricos (`IRepository<T>`) que escondam consultas específicas do EF Core.
* Não injetar `ApplicationDbContext` diretamente em Repositories ou componentes Blazor; usar `IDbContextFactory<ApplicationDbContext>` nos Repositories.
* Não implementar comparativos com comunidade, rankings públicos ou recursos sociais.
* Não misturar lógica de negócio ou queries LINQ nos arquivos `.razor` ou `.razor.cs`.
* Não utilizar bibliotecas de UI externas (como MudBlazor ou Tailwind); manter exclusivamente **Bootstrap 5.3**, com exceção única para **Chart.js** e **SortableJS** via JS Interop. **Não adicionar nenhuma outra biblioteca frontend/JS sem comunicar e obter aprovação prévia do usuário.**