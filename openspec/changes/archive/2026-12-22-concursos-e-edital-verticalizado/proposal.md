# Proposal

## Why

Com a fundação técnica e o Módulo 1 (Autenticação e Preferências de Estudo) concluídos, o estudante ainda não consegue cadastrar seus concursos nem estruturar o conteúdo programático que servirá de base para todo o restante da plataforma. Implementar o Módulo 2 (**Concursos e Edital Verticalizado — RF-03 a RF-06**) estabelece o conceito de **concurso ativo** e a árvore hierárquica de até 3 níveis (**Matéria → Tópico → Subtópico**), desbloqueando os módulos subsequentes de Ciclo de Estudos, Materiais, Sessões, Histórico e Painel de Desempenho.

## What Changes

- **Modelagem de dados e migration (EF Core / SQL Server):**
  - Criação das entidades `Concurso`, `Materia` e `Topico` (com autorrelacionamento opcional `TopicoPaiId` limitado a 1 nível de subtópico) em `Data/Entities/` e suas configurações Fluent API em `Data/Configurations/`.
  - Criação de migration do EF Core com chaves estrangeiras, exclusão em cascata segura e índices orientados às consultas de listagem e Edital Verticalizado (`UsuarioId`, `ConcursoId`, `MateriaId`, `TopicoPaiId`) para evitar N+1 (RNF-05).
- **Infraestrutura de IA desacoplada (`Infrastructure/IA/`):**
  - Criação da abstração `IExtratorEditalService` (sem acoplamento a provedor específico) aceitando upload de PDF até **10 MB** ou texto colado do conteúdo programático.
  - Implementação de `ExtratorEditalMockService` para ambiente de desenvolvimento, retornando matérias, siglas sugeridas, pesos (1 a 5), tópicos e subtópicos realistas e parsing coerente de texto colado.
- **Módulo Concursos (`Features/Concursos/` em Vertical Slice):**
  - **RF-03 (Múltiplos Concursos e Concurso Ativo):** listagem, criação manual, edição de metadados (nome, cargo/órgão, banca opcional, data da prova opcional), exclusão e seleção persistida de **concurso ativo** por usuário, com indicador/navegação no layout (`NavMenu`) e atualização da página inicial `/` para direcionar ao concurso ativo.
  - **RF-04 e RF-05 (Importação via IA e Revisão Pré-Criação):** envio de PDF (limite de 10 MB) ou texto colado com feedback de carregamento e fallback manual em caso de falha (RNF-03), seguido de tela interativa de revisão para corrigir, mesclar, remover ou adicionar matérias, siglas, pesos, tópicos e subtópicos antes de persistir o concurso.
  - **RF-06 (Edital Verticalizado):** tela principal do concurso ativo com árvore expansível de até 3 níveis (**Matéria → Tópico → Subtópico**), exibição de métricas consolidadas por nível (tempo estudado, questões feitas, taxa de acerto % e conclusão de materiais — exibindo valores iniciais zerados `0`/`0%` nesta etapa), busca textual e edição contínua da árvore a qualquer momento.

### Fora de Escopo

Para preservar as fronteiras do MVP em `docs/PRD.md` e manter a change focada no Módulo 2, esta entrega **não** inclui:
- Ciclo de Estudos (geração automática pelos pesos, personalização, rotação e SortableJS) — RF-07 a RF-09.
- Vínculo de Materiais de Teoria/Cadernos de Questões, Registro de Sessões e Cronômetro client-side — RF-10 a RF-14.
- Histórico de Registros com filtros/edição/exclusão e Painel/Gráficos de Desempenho (Chart.js) — RF-15 a RF-19.
- Integração com provedor real de IA (OpenAI/Gemini/Anthropic); utiliza apenas `ExtratorEditalMockService` em desenvolvimento.
- Recursos de V2/V3 (catálogo compartilhado de editais, reaproveitamento entre editais, revisão espaçada, simulados, extensão de navegador) ou recursos sociais/rankings.
- Projetos ou arquivos de testes unitários automatizados.

## Capabilities

### New Capabilities

- `concursos/gestao-concursos`: Criação manual, listagem, edição, exclusão e isolamento de múltiplos concursos do estudante, incluindo seleção persistida e navegação pelo concurso ativo.
- `concursos/importacao-edital`: Extração de estrutura de edital a partir de arquivo PDF (até 10 MB) ou texto colado via serviço desacoplado de IA, com resiliência/fallback manual e revisão interativa pré-criação (editar, mesclar, adicionar e remover matérias, tópicos e subtópicos).
- `concursos/edital-verticalizado`: Visualização do edital do concurso ativo em árvore expansível de até 3 níveis (Matéria → Tópico → Subtópico) com métricas consolidadas por nível, busca textual e edição contínua da árvore com isolamento por `UsuarioId`.

### Modified Capabilities

*(Nenhuma — os requisitos existentes de `conta/autenticacao` e `conta/preferencias-estudo` permanecem inalterados.)*

## Impact

- **Dados (`src/Nomine.Web/Data/`):** novas entidades `Concurso`, `Materia` e `Topico`, novas configurations Fluent API, novos `DbSet<>` em `ApplicationDbContext` e nova migration EF Core.
- **Infraestrutura (`src/Nomine.Web/Infrastructure/IA/`):** nova interface `IExtratorEditalService`, DTOs de extração e implementação `ExtratorEditalMockService`.
- **Funcionalidades (`src/Nomine.Web/Features/Concursos/`):** fatias verticais para gestão de concursos, importação/revisão de edital e Edital Verticalizado, com serviços e repositórios registrados como Scoped em `Program.cs`.
- **Layout e Navegação (`src/Nomine.Web/Components/`):** adição de links para Concursos / Edital Verticalizado e indicador/atalho do concurso ativo no `NavMenu` e evolução da página inicial `Home.razor`.
- **Dependências Frontend/NuGet:** nenhum novo pacote externo de UI/JS (Bootstrap 5.3 exclusivo); nenhum novo pacote NuGet obrigatório.
