# Proposal

## Why

O estudante já consegue importar ou estruturar seu Edital Verticalizado (`/edital`) e conduzir sua rotina pelo Ciclo de Estudos (`/ciclo` e `/estudar`), mas ainda não consegue vincular seus materiais reais de estudo (PDFs/aulas e cadernos de questões) aos tópicos nem registrar o avanço diário das sessões. Como consequência, o estudante continua precisando anotar externamente em qual página parou ou quantas questões já resolveu de um caderno, e todas as métricas do Edital Verticalizado permanecem zeradas.

Esta change entrega o **Módulo 4 (Materiais e Registro Detalhado de Estudos)** do [`docs/PRD.md`](../../../docs/PRD.md) (`RF-10` a `RF-14`, `RNF-01`, `RNF-02`, `RNF-04` e `RNF-05`), fechando o elo entre planejamento (edital/ciclo) e execução diária e preparando a fundação de dados para o Histórico (Módulo 5) e o Painel de Desempenho (Módulo 6).

## What Changes

- **Modelagem e Persistência de Materiais e Sessões:** criação das entidades `MaterialEstudo` (com tipo `Teoria` ou `CadernoQuestoes`) e `SessaoEstudo` (com tipo de atividade `Teoria`, `Questoes`, `Revisao` ou `LeiSeca`, tempo em minutos, data da sessão, intervalo de páginas/aulas e questões feitas/acertadas), suas configurações Fluent API, índices otimizados para leitura (`RNF-05`) e migration EF Core.
- **Gestão de Materiais por Nó Folha (`RF-10`):** cadastro, edição, visualização de progresso e exclusão de materiais de teoria (PDF/aula com total de páginas/aulas) e cadernos de questões (com meta de questões e link externo opcional) vinculados exclusivamente a nós folha do Edital Verticalizado (subtópicos ou tópicos sem subtópicos).
- **Registro Detalhado de Sessões (`RF-11`, `RF-12`, `RF-13`, `RNF-01`):**
  - Registro vinculado a Material de Teoria com pré-preenchimento da página/aula inicial a partir da última alcançada e cálculo de progresso pela maior página/aula final entre as sessões ativas (sem regressão ou duplicação em releituras).
  - Registro parcial ou total vinculado a Caderno de Questões com acúmulo de questões feitas/acertadas, exibição do total real mesmo acima da meta (ex.: `35 de 30`) e teto visual de `100%` de conclusão.
  - Registro Rápido / Avulso diretamente por Matéria + Nó Folha + Tipo de Atividade (`Teoria`, `Questões`, `Revisão`, `Lei Seca`) sem exigir material prévio.
  - Fluxo desenhado para baixo atrito (conclusão em até 3 interações após selecionar a atividade) e data da sessão configurável (padrão: data atual).
- **Cronômetro Auxiliar Client-Side (`RF-14`):** módulo JavaScript puro próprio em `wwwroot/js/` encapsulado em componente compartilhado Blazor via JS Interop, com controles Iniciar, Pausar e Reiniciar, cálculo por timestamps, persistência opcional em `localStorage`, meta do bloco atual visível e preenchimento explícito do tempo no formulário de registro apenas ao finalizar/confirmar (mantendo edição manual livre).
- **Evolução da Rotação Guiada (`/estudar` — `RF-09`):** sugestão do próximo material pendente do tópico selecionado, cronômetro integrado ao bloco atual e registro de sessão diretamente na tela com opção de concluir/avançar o bloco do ciclo ao salvar.
- **Métricas Reais e Integridade de Nós Folha no Edital Verticalizado (`/edital` — `RF-06`):** substituição dos placeholders zerados pelos cálculos reais agregados de tempo estudado, questões feitas, taxa de acerto (%) e percentual de conclusão dos materiais (Subtópico → Tópico → Matéria → Resumo Geral), além de proteção contra criação de subtópicos sob um tópico folha que já possua materiais ou sessões vinculadas.

### Fora de Escopo (Explicitamente Excluído desta Change)

- **Módulo 5 — Histórico e Auditoria (`RF-15` e `RF-16`):** listagem paginada/filtrada de sessões passadas, busca textual no histórico e fluxos de edição/exclusão de sessões já registradas (serão entregues em change própria, já se beneficiando do cálculo derivado a partir das sessões modelado agora).
- **Módulo 6 — Painel Inicial e Desempenho Individual (`RF-17` a `RF-19`):** cartões de resumo na página inicial, métricas comparativas por período e gráficos Chart.js.
- **Recursos de Versão 2 / Versão 3 do PRD:** revisão espaçada automática (24h/7d/30d), projeção de fechamento do edital, diário de erros/anotações por tópico, simulados completos, Modo Reta Final, reaproveitamento de histórico entre concursos, compartilhamento de editais e extensão de navegador.
- **Recursos fora do produto:** rankings públicos, comparativos com comunidade ou funcionalidades sociais.
- **Bibliotecas JS/UI adicionais:** nenhuma biblioteca frontend externa além das já presentes no projeto (Bootstrap 5.3 e SortableJS).

## Capabilities

### New Capabilities

- `sessoes/gestao-materiais`: Gestão de materiais rastreáveis (Teoria PDF/Aula e Caderno de Questões) vinculados exclusivamente a nós folha do edital do concurso ativo, com cálculo derivado de progresso e isolamento por usuário.
- `sessoes/registro-sessoes`: Registro detalhado de sessões de estudo vinculadas a material de teoria, caderno de questões ou estudo avulso por nó folha e tipo de atividade, com cálculo consistente de avanço e baixo atrito.
- `sessoes/cronometro-estudo`: Cronômetro auxiliar 100% client-side com meta do bloco, persistência opcional em `localStorage` e transferência explícita do tempo cronometrado para o formulário de registro.

### Modified Capabilities

- `concursos/edital-verticalizado`: Consolidação real das métricas hierárquicas (tempo, questões, taxa de acerto e conclusão de materiais), acesso aos materiais por nó folha, proteção contra criação de subtópico sobre nó folha com materiais/sessões vinculados e exclusão consistente de materiais/sessões ao remover tópico ou matéria.
- `ciclo/rotacao-guiada`: Sugestão do próximo material pendente do tópico selecionado, integração do cronômetro auxiliar ao bloco atual e registro de sessão direto na tela `/estudar` com avanço opcional do bloco do ciclo.

## Impact

- **Camada de Dados (`src/Nomine.Web/Data/`):** novas entidades `MaterialEstudo`, `SessaoEstudo`, enums `TipoMaterialEstudo` e `TipoAtividadeEstudo`, configurações Fluent API (`MaterialEstudoConfiguration`, `SessaoEstudoConfiguration`), atualização de `Topico`, `Concurso` e `ApplicationDbContext`, e nova migration EF Core.
- **Novas Fatias Verticais (`src/Nomine.Web/Features/Sessoes/`):** fatias para gestão de materiais (`GerenciarMateriais`) e registro de sessões (`RegistrarSessao`), além de utilitário puro de cálculo/consolidação de progresso e métricas reutilizável entre `Sessoes` e `Concursos`.
- **JS Interop e Componente Compartilhado (`src/Nomine.Web/wwwroot/js/` e `Components/Shared/`):** novo módulo JS puro `cronometroEstudo.js` e componente `CronometroEstudo.razor/.razor.cs`.
- **Fatias Existentes Atualizadas:** `Features/Concursos/EditalVerticalizado` (métricas reais, gestão de materiais nos nós folha, proteção de folha ao criar subtópico e limpeza na exclusão de tópico/matéria), `Features/Ciclo/RotacaoGuiada` (sugestão de material pendente, cronômetro e registro de sessão em `/estudar`) e `Components/Layout/NavMenu.razor` (se houver rota dedicada de registro rápido).
- **DI (`src/Nomine.Web/Program.cs`):** registro dos novos `Services` e `Repositories` com ciclo de vida `Scoped`.
