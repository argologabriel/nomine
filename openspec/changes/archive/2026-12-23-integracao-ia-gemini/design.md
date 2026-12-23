# Design

## Context

A fatia vertical `Features/Concursos/ImportarEdital/` já implementa integralmente o fluxo **Tela (`ImportarEdital.razor` / `.razor.cs`) → Service (`ImportarEditalService`) → Repository (`ImportarEditalRepository`) → EF Core / SQL Server**, utilizando `IDbContextFactory<ApplicationDbContext>` com transação explícita e sem consultas N+1 (ver `proposal.md` — *Why*).

Hoje, `Program.cs` registra `IExtratorEditalService` apontando fixamente para `ExtratorEditalMockService`. Os contratos da fatia (`ExtrairEditalTextoRequest`, `SalvarEditalImportadoRequest`, `EditalRascunhoResponse`, `ConcursoImportadoResponse`) e o DTO da camada de infraestrutura (`EditalExtraidoDto`, `MateriaExtraidaDto`, `TopicoExtraidoDto`) já estão alinhados ao domínio de 3 níveis (**Matéria → Tópico → Subtópico**).

Restrições relevantes observadas no código atual:
- Em Blazor Server, `IBrowserFile.OpenReadStream(TamanhoMaximoPdfBytes)` entrega um `Stream` somente leitura e **não seekable** (`CanSeek == false`), exigindo cópia controlada para memória (respeitando o teto de 10 MB) antes de validar a assinatura `%PDF-` e codificar em Base64.
- Em Blazor Server, o limite padrão do SignalR (`HubOptions.MaximumReceiveMessageSize`) é **32 KB**; como a extração por texto colado suporta editais extensos (até `TamanhoMaximoTextoCaracteres = 200000`), é obrigatório ampliar `MaximumReceiveMessageSize` no `Program.cs` (ex.: `512 * 1024` bytes) para evitar desconexão do circuito durante o binding do `<textarea>`.
- `ImportarEdital.razor.cs` captura `RegraNegocioException`, `IOException` e `AcessoNegadoException` para ativar o estado `ExibirFallbackManual = true`; qualquer falha de rede, timeout, HTTP ou desserialização dentro do provedor de IA precisa ser convertida em `RegraNegocioException` amigável em português.
- `Nomine.Web.csproj` já possui `<UserSecretsId>8eb6ed88-b61a-4a00-98f3-ed85ce05d1c3</UserSecretsId>` pronto para receber a chave da API do Gemini sem versionamento.

## Goals / Non-Goals

**Goals:**
- Integrar a API oficial do Google Gemini (`generateContent`) por trás de `IExtratorEditalService` com suporte nativo a PDF (até 10 MB) e texto colado.
- Garantir saída JSON determinística e aderente a `EditalExtraidoDto` por meio de Structured Outputs (`responseMimeType` + `responseSchema`), seguida de normalização defensiva para os limites das entidades (`Concurso`, `Materia`, `Topico`).
- Manter alternância limpa entre `Gemini` e `Mock` via configuração (`IA:Provedor`), com `ApiKey` lida exclusivamente de `User Secrets` / variáveis de ambiente e jamais exposta em logs ou UI.
- Tratar todas as falhas externas de forma resiliente, preservando 100% o fluxo de fallback manual e o isolamento por `UsuarioId` já garantido por `ImportarEditalService`.

**Non-Goals:**
- Alterar entidades, `ApplicationDbContext`, `ImportarEditalRepository` ou criar migrations.
- Implementar fluxo em 2 chamadas à API para listagem prévia interativa de cargos do edital (a filtragem é feita em 1 chamada utilizando o cargo opcional informado pelo usuário na tela).
- Implementar cache distribuído, fila em background ou upload assíncrono via Gemini Files API (desnecessário para PDFs ≤ 10 MB, dentro do limite de `inlineData` de 20 MB do Gemini).
- Introduzir SDKs externos ou bibliotecas de extração de texto de PDF.

## Decisions

### 1. API REST `generateContent` via `IHttpClientFactory` (named client, sem novo pacote NuGet)
- **Decisão:** Consumir o endpoint REST oficial `https://generativelanguage.googleapis.com/v1beta/models/{modelo}:generateContent` via **named client** (`builder.Services.AddHttpClient("Gemini", ...)`) injetando `IHttpClientFactory` no `ExtratorEditalGeminiService` registrado como `Scoped`, usando `System.Text.Json` e enviando a chave no header HTTP **`x-goog-api-key`** (em vez de query string `?key=`).
- **Racional:**
  - Evita dependência de SDKs de terceiros ou pacotes em preview sujeitos a breaking changes no .NET 10.
  - Usar named client + `IHttpClientFactory` preserva o ciclo de vida `Scoped` do serviço (conforme `openspec/project.md`) sem conflitar com o registro `Transient` do typed client e mantendo o pooling/rotação de `HttpMessageHandler`.
  - Enviar a chave pelo header `x-goog-api-key` impede vazamento acidental da `ApiKey` em URLs de log do `HttpClient` (`System.Net.Http.HttpClient.*`), proxies ou traces.
  - Mantém o projeto leve, auditável e 100% aderente ao stack nativo .NET 10.
- **Alternativas consideradas:**
  - *Typed client `AddHttpClient<ExtratorEditalGeminiService>()`*: registra o serviço como `Transient`, criando desalinhamento com a convenção `Scoped` do projeto.
  - *SDK oficial/comunitário (Google.GenAI / Mscc.GenerativeAI)*: adiciona dependência externa e superfície de atualização para um único endpoint (`generateContent`).
  - *Query string `?key=`*: descartado por risco de log da URL completa contendo a secret.

### 2. Envio nativo de PDF até 10 MB via `inlineData` (multimodal)
- **Decisão:** Ler o `Stream` recebido em um `MemoryStream` com leitura em blocos controlada pelo limite estrito `IExtratorEditalService.TamanhoMaximoPdfBytes` (10 MB = 10.485.760 bytes; rejeitando caso ultrapasse mesmo com `tamanhoBytes` incorreto), validar extensão `.pdf` e cabeçalho `%PDF-`, e enviar o array de bytes em Base64 no campo `inlineData` (`mimeType: "application/pdf"`).
- **Racional:**
  - O Gemini suporta PDFs diretamente via `inlineData` (limite total de requisição de ~20 MB; um PDF de 10 MB em Base64 ocupa ~13,3 MB, ficando com folga dentro do limite).
  - Preserva tabelas, colunas, títulos e hierarquias visuais de editais brasileiros — inclusive PDFs com layout complexo — sem precisar de biblioteca local de parsing de PDF (como PdfPig/iText).
  - Resolve o fato de `BrowserFileStream` do Blazor Server não suportar `Seek`.
- **Alternativas consideradas:**
  - *Gemini Files API*: exige 2 chamadas extras (upload + delete), gerenciamento de ciclo de vida de arquivos remotos e complexidade desnecessária para o teto de 10 MB do PRD.
  - *Extrair texto localmente em C# e enviar texto ao Gemini*: perde formatação de tabelas de matérias/pesos e exige novo pacote NuGet.

### 3. Structured Outputs (`responseMimeType: "application/json"` + `responseSchema`) e normalização defensiva
- **Decisão:** Configurar `generationConfig` com `temperature: 0.1`, `maxOutputTokens: 16384`, `thinkingConfig: { thinkingBudget: 0 }`, `responseMimeType: "application/json"` e `responseSchema` estrito definindo o objeto raiz (`nomeConcursoSugerido`, `cargoOrgaoSugerido`, `bancaSugerida`, `materias[]` contendo `nome`, `sigla`, `peso`, `topicos[]` contendo `titulo`, `subtopicos[]` de strings) e um `systemInstruction` em português especializado em editais de concursos públicos brasileiros.
- **Racional:**
  - `responseSchema` garante estruturalmente no máximo **3 níveis** (`materias` → `topicos` → `subtopicos: string[]`), reduzindo drasticamente alucinações de formato ou markdown solto (` ```json `).
  - Em modelos da família `2.5` (quando configurados), *thinking tokens* ficam ativos por padrão e consomem o mesmo orçamento de `maxOutputTokens`; definir `thinkingBudget: 0` condicionalmente para modelos `2.5` (mantendo o `generationConfig` limpo para modelos mais novos como `gemini-3.5-flash-lite`) reduz latência e evita truncamento prematuro do JSON (`MAX_TOKENS`).
  - `temperature: 0.1` prioriza fidelidade ao conteúdo programático original do edital.
  - Ainda assim, uma etapa dedicada de sanitização (`NormalizadorEditalExtraido` interno em `Infrastructure/IA/`) garante invariantes de domínio:
    - `Trim()` em todos os textos e descarte de strings vazias;
    - Metadados sugeridos (`NomeConcursoSugerido` e `CargoOrgaoSugerido`) com menos de 2 caracteres são convertidos para `null`, evitando pré-preencher valores inválidos diante da validação de `ImportarEditalService` (mínimo 2 caracteres);
    - Truncamento aos limites exatos das configurações Fluent API (`Concurso.Nome`: 150, `Concurso.CargoOrgao`: 150, `Concurso.Banca`: 100, `Materia.Nome`: 120, `Materia.Sigla`: 15, `Topico.Titulo`: 200);
    - `peso`: padrão `3` se nulo/inválido, limitado por `Math.Clamp(peso, 1, 5)`;
    - `sigla`: convertida para maiúsculas; se vazia, gerada automaticamente a partir das iniciais do nome da matéria (reutilizando helper compartilhado com `ExtratorEditalMockService`);
    - Rejeição via `RegraNegocioException` caso nenhuma matéria válida reste após sanitização.
- **Alternativas consideradas:**
  - *Apenas instrução no prompt pedindo JSON*: maior chance de texto fora do JSON ou níveis extras exigindo regex frágil.

### 4. Configuração fortemente tipada e seleção de provedor via `IA:Provedor`
- **Decisão:** Criar em `src/Nomine.Web/Infrastructure/IA/`:
  - `IAOptions` (seção `"IA"`): `Provedor` (`"Gemini"` ou `"Mock"`, padrão `"Mock"` em `appsettings.json` caso não sobrescrito, ou `"Gemini"` configurável em `appsettings.Development.json` / `User Secrets`) e propriedade `Gemini` (`GeminiOptions`).
  - `GeminiOptions`:
    - `ApiKey` (string, vazia por padrão nos arquivos versionados; preenchida via `dotnet user-secrets set "IA:Gemini:ApiKey" "..."` ou variável de ambiente `IA__Gemini__ApiKey`);
    - `Modelo` (padrão `"gemini-3.5-flash-lite"`);
    - `BaseUrl` (padrão `"https://generativelanguage.googleapis.com/v1beta/"`);
    - `TimeoutSegundos` (padrão `90`, pois PDFs extensos de editais podem levar 15–45s no Gemini);
    - `TamanhoMaximoTextoCaracteres` (padrão `200000` para proteger contra payloads excessivos).
- **Registro no `Program.cs`:**
  - Configurar `AddHubOptions(options => options.MaximumReceiveMessageSize = 512 * 1024)` em `AddInteractiveServerComponents()` para comportar textos colados de até 200.000 caracteres via Blazor Server sem desconexão do circuito SignalR.
  - Vincular `builder.Services.Configure<IAOptions>(builder.Configuration.GetSection(IAOptions.Secao))`.
  - Validar `IA:Provedor` explicitamente no startup: aceitar apenas `"Gemini"` ou `"Mock"` (case-insensitive) e lançar `InvalidOperationException` com mensagem clara caso seja informado um valor não reconhecido (evitando fallback silencioso para Mock em caso de erro de digitação).
  - Registrar named client `AddHttpClient("Gemini", ...)` com `BaseAddress` e `Timeout` derivados de `GeminiOptions`.
  - Registrar `IExtratorEditalService` como `Scoped` apontando para `ExtratorEditalGeminiService` quando `IA:Provedor == "Gemini"` ou `ExtratorEditalMockService` quando `IA:Provedor == "Mock"`. Quando `"Gemini"` estiver selecionado sem `ApiKey` configurada, o startup da aplicação não é bloqueado para os demais módulos, mas qualquer tentativa de extração falha de forma segura com `RegraNegocioException` amigável + log `Error` operacional.
- **Alternativas consideradas:**
  - *Falhar no startup se `ApiKey` estiver vazia*: impediria o restante da plataforma de subir caso o desenvolvedor esteja trabalhando em outro módulo sem a chave configurada.
  - *Fallback silencioso para Mock quando `Provedor == "Gemini"` e chave vazia*: perigoso porque o usuário acharia que o PDF real foi extraído pela IA quando na verdade recebeu dados fictícios.

### 5. Tratamento de erros, timeout e observabilidade sem vazamento de segredos
- **Decisão:** Mapear cada cenário de falha em `ExtratorEditalGeminiService` para `RegraNegocioException` com mensagem clara em português (acionando `ExibirFallbackManual = true` em `ImportarEdital.razor.cs`):
  - `ApiKey` ausente/vazia ou HTTP `401`/`403`/`404` (modelo indisponível) → log `Error` (sem a chave!) + mensagem: *"O serviço de extração por IA está indisponível por erro de configuração. Você pode continuar manualmente."*
  - HTTP `429` (rate limit / cota excedida) → log `Warning` + mensagem: *"O serviço de extração atingiu o limite temporário de requisições. Aguarde alguns instantes ou continue manualmente."*
  - HTTP `400` / `413` (conteúdo inválido ou grande demais) → log `Warning` + mensagem: *"Não foi possível processar o conteúdo enviado pela IA. Verifique o arquivo ou texto e tente novamente, ou continue manualmente."*
  - HTTP `5xx` ou `HttpRequestException` → log `Warning`/`Error` + mensagem: *"O serviço de extração por IA está temporariamente indisponível. Tente novamente em instantes ou continue manualmente."*
  - `TaskCanceledException` por timeout (quando `!cancellationToken.IsCancellationRequested`) → log `Warning` + mensagem: *"A extração do edital excedeu o tempo limite. Tente novamente ou continue manualmente."*
  - Resposta bloqueada (`finishReason` diferente de `STOP`/`MAX_TOKENS` ou sem `candidates`/texto) ou `JsonException` → log `Warning` + mensagem: *"Não foi possível estruturar automaticamente o conteúdo deste edital. Você pode continuar manualmente."*
- **Mapeamento da Fatia Vertical (`Features/Concursos/ImportarEdital/`):**
  - `IExtratorEditalService` / `ExtratorEditalGeminiService` / `ExtratorEditalMockService` → recebem parâmetro opcional `string? cargoAlvo = null` em `ExtrairDePdfAsync` e `ExtrairDeTextoAsync`; quando preenchido, o prompt do Gemini instrui explicitamente a extrair apenas conhecimentos básicos/comuns exigidos para o cargo informado e seus conhecimentos específicos, descartando disciplinas exclusivas de outros cargos.
  - `ImportarEdital.razor` / `ImportarEdital.razor.cs` → mantém o fluxo atual chamando exclusivamente `IImportarEditalService` e o grid visual limpo dos inputs (sem texto auxiliar abaixo de `Cargo / Órgão`), exigindo o preenchimento de `Rascunho.CargoOrgao` ao acionar a extração por PDF e exibindo notificação clara + destaque visual (`is-invalid`) quando vazio; repassa `Rascunho.CargoOrgao` como `cargoAlvo` tanto na extração de PDF quanto na de texto e remove a menção fixa ao provedor Mock.
  - `ImportarEditalService` / `ExtrairEditalTextoRequest` → continuam validando `IUsuarioAtualService.ObterUsuarioIdObrigatorioAsync()` antes de invocar `IExtratorEditalService`, validando a obrigatoriedade de `cargoAlvo` em `ExtrairDePdfAsync`, repassando `cargoAlvo` (opcional em texto colado) e mantendo o mapeamento para `EditalRascunhoResponse`.
  - `ImportarEditalRepository` → inalterado; segue utilizando `IDbContextFactory<ApplicationDbContext>` com persistência transacional única e sem N+1.

## Risks / Trade-offs

- **[Latência elevada em editais PDF extensos (50–150 páginas)]** → Configurar `TimeoutSegundos` padrão de `90s` no `HttpClient`, manter `Extraindo = true` com feedback visual claro já presente em `ImportarEdital.razor` e converter timeout em fallback manual amigável.
- **[Resposta truncada por `MAX_TOKENS` em editais muito grandes gerando JSON incompleto]** → Configurar `maxOutputTokens: 16384` (e `thinkingConfig.thinkingBudget = 0` quando configurado modelo `2.5`), instruir no prompt concisão nos títulos mantendo os tópicos principais e tratar `JsonException` com mensagem amigável + fallback manual.
- **[Vazamento acidental da `ApiKey` em repositório ou logs]** → Armazenar chave exclusivamente em `User Secrets` / variáveis de ambiente, trafegar via header `x-goog-api-key` (nunca na URL), nunca incluir `ApiKey` em mensagens de exceção nem parâmetros do `ILogger`, e manter `ApiKey` fora de `appsettings.json` e `appsettings.Development.json`.
- **[Alucinação de matérias/pesos ou campos longos pela IA]** → Combinar `temperature: 0.1`, `responseSchema` estrito, sanitização defensiva antes de retornar `EditalExtraidoDto` e a tela obrigatória de revisão pré-criação (RF-05) antes de qualquer escrita no banco.

## Migration Plan

- Nenhuma migration de banco de dados é necessária.
- Para ativar o Gemini em desenvolvimento local após a implementação:
  1. Configurar a chave via User Secrets:
     `dotnet user-secrets set "IA:Gemini:ApiKey" "<SUA_CHAVE>" --project src/Nomine.Web`
  2. Configurar `"IA:Provedor": "Gemini"` em `appsettings.Development.json` (ou via `dotnet user-secrets set "IA:Provedor" "Gemini" --project src/Nomine.Web`).
- **Rollback:** alterar `IA:Provedor` para `"Mock"` volta imediatamente à implementação simulada sem necessidade de rebuild ou alteração de código.
