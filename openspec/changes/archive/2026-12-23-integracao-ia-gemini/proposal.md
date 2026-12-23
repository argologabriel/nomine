# Proposal

## Why

A importação de edital (RF-04 e RF-05) já possui toda a jornada de upload de PDF, colagem de texto, revisão pré-criação e fallback manual implementada, mas opera exclusivamente com `ExtratorEditalMockService`, retornando dados fixos para PDFs e um parser heurístico simples para texto. Integrar a API real do Google Gemini por trás da abstração existente `IExtratorEditalService` permite que o estudante envie editais reais de concursos brasileiros (PDF até 10 MB ou texto colado) e obtenha matérias, siglas, pesos, tópicos e subtópicos extraídos de verdade antes de avançarmos para o Módulo 3 (Ciclo de Estudos).

## What Changes

- **Configuração segura e seleção de provedor (`Infrastructure/IA/` e `Program.cs`):**
  - Criação de opções fortemente tipadas (`IAOptions` / `GeminiOptions`) para configurar `IA:Provedor` (`Gemini` ou `Mock`), `IA:Gemini:Modelo` (padrão configurável, ex.: `gemini-3.5-flash-lite`), `IA:Gemini:TimeoutSegundos` e `IA:Gemini:ApiKey`.
  - Leitura exclusiva da `ApiKey` via `User Secrets` em desenvolvimento ou variáveis de ambiente em produção, sem chaves hardcoded nem commitadas em `appsettings*.json`.
  - Manutenção do `ExtratorEditalMockService` como alternativa configurável (`IA:Provedor = "Mock"`) para ambientes sem chave configurada, com falha explícita para valores inválidos de `IA:Provedor` (sem fallback silencioso).
- **Implementação real via Google Gemini (`ExtratorEditalGeminiService`):**
  - Implementação de `IExtratorEditalService` usando `IHttpClientFactory` (named client `"Gemini"`, com serviço registrado como `Scoped`) contra a API REST `generateContent` do Gemini, sem adicionar pacotes NuGet pesados desnecessários.
  - Suporte nativo a **PDF até 10 MB** via `inlineData` (`application/pdf` em base64) após leitura em memória com validação prévia de extensão `.pdf`, tamanho (> 0 e ≤ 10 MB) e cabeçalho `%PDF-`, exigindo o preenchimento prévio do campo **Cargo / Órgão** antes de extrair o PDF (notificando o usuário caso esteja vazio) para filtrar apenas as matérias aplicáveis àquele cargo (conhecimentos comuns + específicos) em editais multicargo.
  - Suporte a **texto colado** com validação prévia de conteúdo não vazio e limite máximo de caracteres (aceitando filtro opcional de **cargo alvo** quando preenchido), com ajuste do limite de mensagem SignalR (`MaximumReceiveMessageSize`) no Blazor Interactive Server para suportar textos extensos de editais sem queda de circuito, e prompt de sistema orientado a editais de concursos públicos brasileiros.
  - Uso de **Structured Outputs** (`responseMimeType: "application/json"` + `responseSchema`, `thinkingConfig.thinkingBudget = 0` e `maxOutputTokens` adequado) alinhado ao contrato `EditalExtraidoDto`, impondo no máximo 3 níveis hierárquicos (**Matéria → Tópico → Subtópico**), siglas sugeridas e pesos de 1 a 5 (padrão 3 quando ausentes).
- **Sanitização, observabilidade e resiliência (RNF-03):**
  - Normalização defensiva da resposta retornada pelo modelo (trim, truncamento aos limites das entidades do banco, `Math.Clamp(peso, 1, 5)`, remoção de itens vazios e geração de sigla fallback quando ausente).
  - Tratamento explícito de falhas externas (chave ausente/inválida `401`/`403`, cota/rate limit `429`, indisponibilidade `5xx`, timeout, falha de rede, resposta bloqueada/vazia ou JSON inválido) convertendo-as em `RegraNegocioException` com mensagem amigável em português que preserva o fluxo de fallback manual na tela `ImportarEdital`.
  - Registro de logs técnicos estruturados via `ILogger` (provedor, modelo, status HTTP, duração, motivo da falha) sem jamais expor a `ApiKey` ou o conteúdo integral do PDF.

### Fora de Escopo

Para manter o foco no MVP definido em `docs/PRD.md` e nesta entrega de infraestrutura de IA, esta change **não** inclui:
- Implementação do Módulo 3 (Ciclo de Estudos — RF-07 a RF-09) ou módulos posteriores (Materiais, Sessões, Histórico e Painel).
- Alterações de banco de dados, novas entidades ou migrations EF Core.
- Redesenho ou criação de novas telas Blazor (reaproveita integralmente `ImportarEdital.razor` / `.razor.cs` e `ImportarEditalService`).
- Suporte a múltiplos provedores reais simultâneos (ex.: OpenAI/Anthropic) ou interface de administração de provedores/modelos pelo usuário.
- Upload de PDFs maiores que 10 MB ou uso de armazenamento temporário persistente / Files API assíncrona.
- Recursos de V2/V3 (catálogo compartilhado de editais, reaproveitamento entre editais) ou recursos sociais.
- Criação de projetos ou arquivos de testes unitários automatizados.

## Capabilities

### New Capabilities

*(Nenhuma — a capacidade de importação de edital já existe em `concursos/importacao-edital`.)*

### Modified Capabilities

- `concursos/importacao-edital`: Especifica o comportamento observável da extração real via provedor configurável (incluindo alternância entre provedor real e mock sem exposição de credenciais), sanitização/normalização de dados extraídos dentro dos limites do domínio (3 níveis, pesos 1..5 e tamanhos máximos) e resiliência com fallback manual diante de falhas de comunicação, timeout, limite de cota ou configuração inválida da chave de IA.

## Impact

- **Infraestrutura (`src/Nomine.Web/Infrastructure/IA/`):** novas classes `IAOptions`, `GeminiOptions`, `ExtratorEditalGeminiService` e eventual utilitário interno de sanitização/sigla compartilhável com `ExtratorEditalMockService`.
- **Configuração e DI (`src/Nomine.Web/Program.cs`, `src/Nomine.Web/appsettings.json`, `src/Nomine.Web/appsettings.Development.json`):** registro de `IOptions<IAOptions>`, named client `AddHttpClient("Gemini", ...)`, seleção explícita entre `ExtratorEditalGeminiService` e `ExtratorEditalMockService` via configuração, ajuste de `MaximumReceiveMessageSize` no SignalR para textos colados extensos e configuração da `ApiKey` via `dotnet user-secrets`.
- **Feature `ImportarEdital` (`src/Nomine.Web/Features/Concursos/ImportarEdital/`):** exigência de preenchimento do campo `Cargo / Órgão` (`cargoAlvo`) na extração por PDF com notificação clara ao usuário quando vazio (mantendo o layout limpo dos inputs sem texto auxiliar abaixo do campo), repasse de `cargoAlvo` de `ImportarEditalService` até `IExtratorEditalService`, ajuste pontual do texto auxiliar do upload em `ImportarEdital.razor` (removendo menção fixa ao provedor Mock) e garantia de compatibilidade ponta a ponta com exceções de negócio e fallback manual.
- **Dependências NuGet/Frontend:** nenhum novo pacote NuGet e nenhuma biblioteca JS/UI adicional.
