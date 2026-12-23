# Proposal

## Why

O estudante já consegue vincular materiais aos nós folha do edital e registrar suas sessões diárias de estudo (`/estudar` e `/sessoes/registrar`), mas ainda não possui uma visão consolidada para consultar seu histórico de registros nem meios para corrigir ou remover lançamentos feitos com erro (como tempo digitado incorretamente, página final trocada ou questões lançadas em tópico errado). Sem auditoria e manutenção do histórico, qualquer erro de lançamento distorce permanentemente o progresso dos materiais e as métricas do Edital Verticalizado.

Esta change entrega o **Módulo 5 (Histórico e Auditoria de Registros)** do [`docs/PRD.md`](../../../docs/PRD.md) (`RF-15`, `RF-16`, `RNF-02`, `RNF-04`, `RNF-05` e Critério de Sucesso #3), garantindo rastreabilidade completa dos estudos realizados e consistência numérica automática em toda a plataforma.

## What Changes

- **Listagem Paginada e Filtros do Histórico (`RF-15`, `RNF-05`):**
  - Nova tela autenticada (`/sessoes/historico`, com atalho em `NavMenu.razor`) para consultar todas as sessões de estudo do concurso ativo.
  - Filtros combináveis por **Matéria**, **Tipo de Atividade** (`Teoria`, `Questões`, `Revisão`, `Lei Seca`), **Intervalo de Datas** (`DataInicial` e `DataFinal`, validando `DataInicial <= DataFinal`), **Busca Textual** (título do tópico/subtópico ou nome do material/PDF/caderno) e **Ordenação** (`Data mais recente`, `Data mais antiga`, `Maior tempo`, `Menor tempo`).
  - Paginação executada no banco de dados e resumo enxuto do recorte filtrado (total de sessões, tempo total estudado, questões feitas e taxa de acerto consolidada), sem N+1 e preparada para históricos de até 5.000 sessões (`RNF-05`).
  - Estados vazios orientativos para ausência de concurso ativo, histórico ainda sem sessões registradas e busca/filtros sem resultados (com ação rápida para limpar filtros).
- **Edição e Exclusão Consistente de Sessões (`RF-16`, Critério de Sucesso #3):**
  - Fluxo de edição para qualquer sessão do concurso ativo do usuário autenticado (data não futura, duração de 1 a 1440 min, matéria/nó folha, vínculo a material ou modo avulso, tipo de atividade e métricas de páginas/questões), reutilizando exatamente as mesmas validações de domínio do registro de sessões.
  - Fluxo de exclusão com confirmação explícita antes da remoção definitiva e ajuste automático de paginação quando o último item da página atual é excluído.
  - Reflexo imediato e consistente (por cálculo derivado a partir das sessões remanescentes) no progresso dos materiais (maior página/aula final em teoria, voltando a `0` se não restarem sessões; soma de questões feitas/acertadas em cadernos), nas métricas hierárquicas do Edital Verticalizado (`/edital`) e na sugestão de próximo tópico/material pendente em `/estudar`.
- **Reaproveitamento da Validação de Domínio de Sessões:** extração das regras puras de validação/normalização de `SessaoEstudo` para um utilitário compartilhado no módulo `Features/Sessoes/`, garantindo paridade absoluta entre criação (`RegistrarSessao`) e edição (`ListarHistorico`).

### Fora de Escopo (Explicitamente Excluído desta Change)

- **Módulo 6 — Painel Inicial e Desempenho Individual (`RF-17` a `RF-19`):** cartões de resumo na página inicial, comparativos com período anterior, sequência de dias consecutivos e gráficos analíticos com Chart.js.
- **Exportação de dados:** exportação do histórico em CSV, Excel ou PDF.
- **Alterações de esquema de banco:** nenhuma nova tabela ou migration necessária (a entidade `SessaoEstudo` e os índices `IX_SessoesEstudo_ConcursoId_DataSessao`, `IX_SessoesEstudo_ConcursoId_TopicoId` e `IX_SessoesEstudo_MaterialEstudoId` já foram criados no Módulo 4).
- **Recursos de Versão 2 / Versão 3 do PRD:** revisão espaçada automática, projeção de fechamento do edital, diário de erros/anotações por tópico, simulados completos, Modo Reta Final, reaproveitamento entre concursos, compartilhamento de editais e extensão de navegador.
- **Recursos fora do produto e bibliotecas adicionais:** rankings públicos, recursos sociais ou novas dependências NuGet/JS além do Bootstrap 5.3 já presente.

## Capabilities

### New Capabilities

- `sessoes/historico-sessoes`: Listagem paginada e filtrável do histórico de sessões de estudo do concurso ativo, com resumo do recorte, edição com validações de domínio e exclusão consistente com recálculo automático do progresso derivado e isolamento por usuário.

### Modified Capabilities

<!-- Nenhum requisito de capacidade existente muda no nível de contrato: o cálculo derivado de progresso em sessoes/gestao-materiais, concursos/edital-verticalizado e ciclo/rotacao-guiada já lê dinamicamente as sessões persistidas. -->

## Impact

- **Nova Fatia Vertical (`src/Nomine.Web/Features/Sessoes/ListarHistorico/`):** `ListarHistorico.razor`, `ListarHistorico.razor.cs`, `ListarHistoricoRequest.cs`, `EditarSessaoRequest.cs`, `ListarHistoricoResponse.cs`, `IListarHistoricoService.cs`, `ListarHistoricoService.cs`, `IListarHistoricoRepository.cs`, `ListarHistoricoRepository.cs`.
- **Domínio Compartilhado em `src/Nomine.Web/Features/Sessoes/`:** novo utilitário puro `ValidadorSessaoEstudo.cs` reutilizado por `RegistrarSessaoService` e `ListarHistoricoService`.
- **Navegação e DI:** adição do link `Histórico` (`/sessoes/historico`) em `src/Nomine.Web/Components/Layout/NavMenu.razor` e registro `Scoped` de `IListarHistoricoRepository` e `IListarHistoricoService` em `src/Nomine.Web/Program.cs`.
- **Banco de Dados:** sem migrations (reaproveita `SessoesEstudo` e índices existentes).
