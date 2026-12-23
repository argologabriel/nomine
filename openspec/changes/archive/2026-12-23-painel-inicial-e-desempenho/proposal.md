# Proposal

## Why

O estudante já planeja seu edital (`/edital`), conduz sua rotina pelo Ciclo de Estudos (`/ciclo` e `/estudar`), registra sessões detalhadas (`/sessoes/registrar`) e audita seu histórico (`/sessoes/historico`), mas ainda não possui uma visão executiva na página inicial (`/`) nem um painel analítico para acompanhar sua evolução de ritmo e taxa de acerto frente à meta configurada. Sem essa camada de análise individual, o estudante precisa interpretar números isolados para saber se está mantendo constância e evoluindo nas disciplinas.

Esta change entrega o **Módulo 6 (Painel Inicial e Desempenho Individual)** do [`docs/PRD.md`](../../../docs/PRD.md) (`RF-17`, `RF-18`, `RF-19`, `RNF-02`, `RNF-04` e `RNF-05`), concluindo o escopo funcional completo do MVP da Nomine com foco estrito em evolução individual.

## What Changes

- **Resumo Inicial na Página `/` (`RF-17`):**
  - Evolução de `Components/Pages/Home.razor` / `.razor.cs` (mantendo `@attribute [Authorize]` e os estados orientativos quando não houver concurso ativo) para exibir 4 cartões de acesso rápido no topo com dados reais do concurso ativo:
    1. **Contagem regressiva para a prova** (dias restantes até `DataProva`, tratando prova hoje, data encerrada ou não informada);
    2. **Horas estudadas na semana atual** (segunda a domingo) frente à disponibilidade semanal configurada em `PreferenciaEstudo`;
    3. **Taxa de acerto geral** do concurso ativo comparada à meta de taxa de acerto configurada;
    4. **Sequência de dias consecutivos estudados** (*streak* real calculado a partir das datas distintas de sessões do concurso ativo, mantendo sequência ativa se o último estudo foi hoje ou ontem).
  - Atualização dos cartões de atalho da página inicial para incluir acesso direto a `/desempenho`, `/sessoes/registrar` e `/sessoes/historico`.
- **Painel de Desempenho Individual em `/desempenho` (`RF-18`):**
  - Nova tela autenticada (`@attribute [Authorize]`, rota `/desempenho`, com atalho `Desempenho` em `NavMenu.razor`) para análise individual no concurso ativo.
  - Seletor de recorte temporal (**Hoje**, **7 dias**, **30 dias**, **Todo o período**).
  - Cartões de indicadores principais (**Questões feitas**, **Taxa de acerto (%)** frente à meta, **Tempo de estudo** e **Ritmo médio** em horas/dia e questões/dia) com variação comparada ao período anterior equivalente do próprio usuário (omitida em **Todo o período** e tratada com clareza quando o período anterior for zero).
  - Estados vazios orientativos para ausência de concurso ativo, concurso sem sessões ou período selecionado sem lançamentos.
- **Gráficos Analíticos com Chart.js via JS Interop (`RF-19`):**
  - Hospedagem local do **Chart.js** em `wwwroot/lib/chartjs/` (mesmo padrão de `SortableJS` em `App.razor`), módulo ES próprio `wwwroot/js/graficoChart.js` e componente reutilizável `Components/Shared/GraficoChart.razor/.razor.cs` com descarte limpo (`IAsyncDisposable`).
  - Três gráficos analíticos na tela `/desempenho`:
    1. **Volume diário:** barras por dia no período com alternância entre tempo estudado (minutos) e questões resolvidas;
    2. **Acerto por matéria:** barras comparando o percentual de acerto de cada disciplina com a referência da meta do estudante;
    3. **Evolução do acerto:** linha temporal da taxa de acerto com linha pontilhada constante indicando a meta configurada (ex.: `75%`).

### Fora de Escopo (Explicitamente Excluído desta Change)

- **Comparativos externos ou sociais:** rankings públicos, médias da comunidade, comparação com outros candidatos ou murais sociais.
- **Recursos de Versão 2 / Versão 3 do PRD:** projeção de fechamento do edital, revisão espaçada automática (24h/7d/30d), diário de erros/anotações por tópico, registro de simulados completos, Modo Reta Final, cruzamento de histórico entre concursos, compartilhamento de editais e extensão de navegador.
- **Exportação de relatórios:** exportação de gráficos ou métricas em PDF/CSV/imagem.
- **Alterações de banco de dados:** nenhuma nova tabela ou migration (reaproveita `SessoesEstudo`, `Materias`, `Concursos`, `PreferenciasEstudo` e `IX_SessoesEstudo_ConcursoId_DataSessao`).
- **Bibliotecas extras:** nenhuma biblioteca frontend/JS além do **Chart.js** (já previsto em `openspec/project.md`) e nenhum pacote NuGet adicional.

## Capabilities

### New Capabilities

- `desempenho/resumo-inicial`: Exibição dos 4 indicadores de resumo rápido no topo da página inicial `/` para o concurso ativo do usuário autenticado (contagem regressiva para a prova, horas na semana atual, taxa de acerto geral e sequência de dias consecutivos).
- `desempenho/painel-desempenho`: Painel individual `/desempenho` com recorte temporal (**Hoje**, **7 dias**, **30 dias**, **Todo o período**), indicadores principais com comparação frente ao período anterior do próprio usuário e 3 gráficos analíticos com Chart.js (volume diário, acerto por matéria e evolução do acerto frente à meta).

### Modified Capabilities

<!-- Nenhum requisito de capacidade existente muda no nível de contrato. -->

## Impact

- **Novas Fatias Verticais (`src/Nomine.Web/Features/Desempenho/`):**
  - `ResumoInicial/` (`IResumoInicialRepository`, `ResumoInicialRepository`, `IResumoInicialService`, `ResumoInicialService`, `ResumoInicialResponse`).
  - `PainelDesempenho/` (`PainelDesempenho.razor`, `PainelDesempenho.razor.cs`, `PainelDesempenhoRequest.cs`, `PainelDesempenhoResponse.cs`, `IPainelDesempenhoService.cs`, `PainelDesempenhoService.cs`, `IPainelDesempenhoRepository.cs`, `PainelDesempenhoRepository.cs`).
  - Utilitário puro `CalculadorDesempenho.cs` em `Features/Desempenho/` (streak, janelas de período, variação comparativa e séries dos gráficos).
- **JS Interop e Assets Locais:** `src/Nomine.Web/wwwroot/lib/chartjs/chart.umd.min.js`, `src/Nomine.Web/wwwroot/js/graficoChart.js`, `src/Nomine.Web/Components/Shared/GraficoChart.razor/.razor.cs` e script em `src/Nomine.Web/Components/App.razor`.
- **UI Existente, Navegação e DI:** evolução de `Components/Pages/Home.razor/.razor.cs`, adição do link `Desempenho` (`/desempenho`) em `Components/Layout/NavMenu.razor` e registro `Scoped` dos novos `Services` e `Repositories` em `Program.cs`.
