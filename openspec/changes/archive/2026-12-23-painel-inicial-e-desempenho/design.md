# Design

## Context

O projeto utiliza .NET 10, Blazor Web App (Interactive Server), Bootstrap 5.3, SQL Server 2022 com EF Core 10 (`IDbContextFactory<ApplicationDbContext>`) e Vertical Slice Architecture (`Tela -> Service -> Repository -> EF Core`). Para motivação e escopo de negócio, veja [`proposal.md`](./proposal.md) e as specs em [`specs/desempenho/`](./specs/desempenho/).

No estado atual do código:
- `Components/Pages/Home.razor` (`/`) já exige `@attribute [Authorize]` e exibe nome do usuário, resumo básico do concurso ativo e 4 cards de atalho.
- `PreferenciaEstudo` já armazena `MetaTaxaAcerto` (padrão `75%`) e a disponibilidade semanal (calculada por `GeradorCicloEstudos.CalcularHorasSemanaisEfetivas`).
- `SessoesEstudo` já possui `ConcursoId`, `TopicoId`, `DataSessao`, `DuracaoMinutos`, `QuestoesFeitas`, `QuestoesAcertadas` e os índices `IX_SessoesEstudo_ConcursoId_DataSessao` e `IX_SessoesEstudo_ConcursoId_TopicoId`.
- O projeto já segue o padrão de biblioteca JS local em `wwwroot/lib/` + `<script src="@Assets[...]">` em `Components/App.razor` + componente wrapper em `Components/Shared/` + módulo ES em `wwwroot/js/` (usado por `SortableJS` em `ListaOrdenavel`).

## Goals / Non-Goals

**Goals:**
- Carregar o Resumo Inicial (`/`) e o Painel de Desempenho (`/desempenho`) em menos de 500 ms para até 5.000 sessões por usuário (`RNF-05`), usando exclusivamente agregações SQL (`GroupBy`) com `AsNoTracking()` via `IDbContextFactory<ApplicationDbContext>`, sem N+1.
- Encapsular **Chart.js** localmente (sem dependência de CDN em runtime) em um componente compartilhado Blazor limpo e reutilizável (`Components/Shared/GraficoChart`), com atualização segura ao alternar períodos/métricas e descarte via `IAsyncDisposable`.
- Centralizar a lógica pura de cálculo de streak, janelas temporais, variações comparativas e séries em `CalculadorDesempenho.cs`, reutilizando `CalculadorMetricasEstudo` e `GeradorCicloEstudos`.
- Manter 100% do foco em evolução individual com isolamento estrito por `UsuarioId` e `Concurso.Ativo`.

**Non-Goals:**
- Não adicionar plugins externos do Chart.js (como `chartjs-plugin-annotation`): a linha pontilhada de meta será desenhada por um plugin inline enxuto no próprio módulo `wwwroot/js/graficoChart.js` sobre o Chart.js core.
- Não criar novas tabelas ou migrations EF Core.
- Não implementar comparativos externos, rankings, exportação de gráficos ou projeções de V2/V3.

## Decisions

### 1. Organização das Fatias Verticais em `Features/Desempenho/`

1. **`Features/Desempenho/CalculadorDesempenho.cs` (domínio puro):**
   - `CalcularInicioSemanaAtual(DateOnly hoje)`: semana de segunda a domingo (`hoje.AddDays(-(((int)hoje.DayOfWeek + 6) % 7))`).
   - `CalcularSequenciaDias(IReadOnlyList<DateOnly> datasDistintasDescendentes, DateOnly hoje)`:
     - Filtra datas `<= hoje`. Se vazio ou a mais recente for anterior a `hoje.AddDays(-1)`, retorna `(Dias: 0, EstudouHoje: false)`.
     - Caso contrário, percorre datas consecutivas recuando 1 dia por passo (`dataEsperada = maisRecente.AddDays(-i)`) e retorna `(Dias: contagem, EstudouHoje: maisRecente == hoje)`.
   - `CalcularJanela(PeriodoDesempenho periodo, DateOnly hoje)`:
     - `Hoje`: atual `[hoje, hoje]` (1 dia), anterior `[hoje - 1, hoje - 1]` (1 dia).
     - `Ultimos7Dias`: atual `[hoje - 6, hoje]` (7 dias), anterior `[hoje - 13, hoje - 7]` (7 dias).
     - `Ultimos30Dias`: atual `[hoje - 29, hoje]` (30 dias), anterior `[hoje - 59, hoje - 30]` (30 dias).
     - `TodoPeriodo`: sem limite inferior/superior e sem período anterior (`PossuiComparacao = false`); total de dias para ritmo médio = `Math.Max(1, hoje.DayNumber - primeiraDataSessao.DayNumber + 1)` quando há sessões.
   - `CalcularVariacaoVolume(decimal atual, decimal anterior)` e `CalcularVariacaoTaxaAcerto(decimal? taxaAtual, decimal? taxaAnterior)`:
     - Para volumes (`QuestoesFeitas`, `TempoEstudadoMinutos`, `HorasPorDia`, `QuestoesPorDia`): se `anterior > 0`, calcula variação percentual arredondada (`+12,5%` / `-8,0%`); se `anterior == 0 && atual > 0`, marca como `NovoNoPeriodo` (`"Novo no período"`); se ambos `0`, marca como `Neutra` (`"Sem variação"`).
     - Para `TaxaAcerto`: se ambos os períodos possuem questões feitas (`> 0`), calcula diferença em pontos percentuais (`+4,2 p.p.` / `-1,5 p.p.`); se apenas o atual tem questões, `"Sem base anterior"`; se o atual não tem questões, omite variação.
   - **Agrupamento adaptativo em `TodoPeriodo`:** nos recortes `Hoje`, `7 dias` e `30 dias`, o gráfico de **Volume diário** preenche todos os dias do intervalo (incluindo dias com `0`). Em `TodoPeriodo`, quando o intervalo entre a primeira e a última data ultrapassar `90` dias, os pontos de **Volume diário** e **Evolução do acerto** são agrupados por semana (início da semana `dd/MM` ou `dd/MM/yy`) para manter legibilidade visual no eixo X; até `90` dias permanecem diários.

2. **`Features/Desempenho/ResumoInicial/` (consumida por `Components/Pages/Home.razor`):**
   - `ResumoInicialResponse` (`sealed record`): `PossuiConcursoAtivo`, `ConcursoId`, `NomeConcurso`, `CargoOrgao`, `Banca`, `DataProva`, `TotalMaterias`, `TotalTopicos`, `DiasParaProva` (`int?`), `SituacaoProva` (`NaoDefinida`, `Futura`, `Hoje`, `Encerrada`), `TempoSemanaMinutos`, `MetaSemanalHoras`, `PercentualMetaSemanal`, `QuestoesFeitasTotal`, `QuestoesAcertadasTotal`, `TaxaAcertoGeral` (`decimal?`), `MetaTaxaAcerto`, `SequenciaDiasConsecutivos`, `EstudouHoje`.
   - `IResumoInicialRepository` / `ResumoInicialRepository` (`IDbContextFactory` + `AsNoTracking`):
     - 1 consulta para concurso ativo + contagens de matérias/tópicos + `PreferenciaEstudo` do usuário.
     - 1 consulta agregada SQL (`GroupBy(_ => 1)`) em `SessoesEstudo` do concurso ativo computando `QuestoesFeitasTotal`, `QuestoesAcertadasTotal` e `TempoSemanaMinutos` (via soma condicional `s.DataSessao >= inicioSemana && s.DataSessao <= hoje ? s.DuracaoMinutos : 0`).
     - 1 consulta enxuta de datas distintas `Where(s => s.ConcursoId == concursoId && s.DataSessao <= hoje).Select(s => s.DataSessao).Distinct().OrderByDescending(d => d)` para o streak.
   - `IResumoInicialService` / `ResumoInicialService`: orquestra leitura com `IUsuarioAtualService`, aplica fallback explícito (`PreferenciaEstudo.MetaTaxaAcertoInicial` = `75%` e `0h` de meta semanal quando `PreferenciaEstudo` ainda não foi salva pelo usuário) e calcula streak e metas via `CalculadorDesempenho`, `CalculadorMetricasEstudo` e `GeradorCicloEstudos`.
   - `Home.razor` / `Home.razor.cs`: mantém renderização SSR padrão (sem `@rendermode InteractiveServer` desnecessário, pois a página inicial exibe apenas cartões de leitura e links), injeta `IResumoInicialService` (substituindo a chamada isolada a `IListarConcursosService`), renderiza os 4 cartões de acesso rápido (`RF-17`) no topo quando há concurso ativo e atualiza os cartões de atalho para incluir `/desempenho`, `/sessoes/registrar` e `/sessoes/historico`.

3. **`Features/Desempenho/PainelDesempenho/` (rota `/desempenho`):**
   - `PeriodoDesempenho` enum: `Hoje = 1`, `Ultimos7Dias = 2`, `Ultimos30Dias = 3`, `TodoPeriodo = 4`.
   - `PainelDesempenhoRequest`: `PeriodoDesempenho Periodo = PeriodoDesempenho.Ultimos7Dias`.
   - `PainelDesempenhoResponse` (`sealed record`):
     - Metadados do concurso (`PossuiConcursoAtivo`, `ConcursoId`, `NomeConcurso`, `CargoOrgao`, `TotalSessoesNoConcurso`, `PossuiSessoesNoPeriodo`, `Periodo`, `DataInicioPeriodo`, `DataFimPeriodo`, `MetaTaxaAcerto`).
     - `IndicadoresDesempenhoResponse` (`QuestoesFeitas`, `QuestoesAcertadas`, `TaxaAcertoPercentual?`, `TempoEstudadoMinutos`, `HorasPorDia`, `QuestoesPorDia`, e `VariacaoIndicadorResponse?` para cada métrica quando `PossuiComparacao == true`).
     - `PontosVolumeDiario` (`IReadOnlyList<PontoVolumeDiarioResponse>`: `Rotulo`, `TempoMinutos`, `QuestoesFeitas`), `AgrupadoPorSemana` (`bool`).
     - `AcertoPorMateria` (`IReadOnlyList<AcertoMateriaResponse>`: `MateriaId`, `Sigla`, `Nome`, `QuestoesFeitas`, `QuestoesAcertadas`, `TaxaAcertoPercentual`, `AcimaDaMeta`).
     - `PontosEvolucaoAcerto` (`IReadOnlyList<PontoEvolucaoAcertoResponse>`: `Rotulo`, `QuestoesFeitas`, `QuestoesAcertadas`, `TaxaAcertoPercentual`).
   - `IPainelDesempenhoRepository` / `PainelDesempenhoRepository` (`IDbContextFactory` + `AsNoTracking`):
     - Carrega concurso ativo, `PreferenciaEstudo`, `TotalSessoesNoConcurso` (`CountAsync`).
     - Se período com comparação (`Hoje`, `7 dias`, `30 dias`):
       - 1 consulta agregada SQL por `DataSessao` cobrindo `[inicioAnterior, hoje]` (`IX_SessoesEstudo_ConcursoId_DataSessao`), retornando `(DataSessao, TempoMinutos, QuestoesFeitas, QuestoesAcertadas)` — no máximo 60 linhas mesmo com 5.000 sessões!
       - 1 consulta agregada SQL por `(MateriaId, Sigla, Nome)` filtrada no intervalo atual `[inicioAtual, hoje]` com `QuestoesFeitas > 0`.
     - Se `TodoPeriodo`:
       - 1 consulta agregada SQL por `DataSessao` em todo o concurso ativo.
       - 1 consulta agregada SQL por `(MateriaId, Sigla, Nome)` em todo o concurso ativo com `QuestoesFeitas > 0`.
   - `IPainelDesempenhoService` / `PainelDesempenhoService`: valida/normaliza `Periodo` (fallback para `Ultimos7Dias`), aplica fallback para `PreferenciaEstudo.MetaTaxaAcertoInicial` (`75%`) quando `PreferenciaEstudo` ainda não existir, delega cálculos a `CalculadorDesempenho` e `CalculadorMetricasEstudo`, e monta `PainelDesempenhoResponse`.
   - `PainelDesempenho.razor` / `PainelDesempenho.razor.cs`: `@page "/desempenho"`, `@attribute [Authorize]`, `@rendermode InteractiveServer`, consome apenas `IPainelDesempenhoService`, constrói configurações JSON do Chart.js para os 3 gráficos e permite alternar recorte temporal e métrica do gráfico de Volume diário (`Tempo (min)` vs `Questões`).

### 2. Encapsulamento do Chart.js via JS Interop (`GraficoChart`)

- **Decisão:**
  - Baixar e versionar `chart.umd.min.js` (Chart.js v4.x oficial) em `src/Nomine.Web/wwwroot/lib/chartjs/chart.umd.min.js` e incluí-lo em `src/Nomine.Web/Components/App.razor` com `<script src="@Assets["lib/chartjs/chart.umd.min.js"]"></script>`.
  - Criar módulo ES puro `src/Nomine.Web/wwwroot/js/graficoChart.js` com funções `renderizar(id, canvasEl, configuracaoJson)` e `destruir(id)`:
    - Mantém `Map<id, Chart>`.
    - Em `renderizar`: se já existir instância para `id`, chama `chart.destroy()` antes de criar a nova com `new window.Chart(canvasEl, config)`, garantindo recriação limpa ao trocar tipo/escala/período sem vazamento de memória nem erro `"Canvas is already in use"`.
    - Configura formatação amigável de tooltips e eixo Y em português (`pt-BR`) quando `configuracaoJson` sinaliza `formatoEixoY: "percentual"` ou `"minutos"` (incluindo formatação `90 min (1h30)` para minutos >= 60 nos tooltips) e registra um plugin inline próprio (`linhaMetaPlugin`) que, quando `linhaMeta: { valor, rotulo }` estiver presente na configuração, desenha no `afterDatasetsDraw` uma linha horizontal pontilhada (`ctx.setLineDash([6, 6])`) de `chartArea.left` até `chartArea.right` na coordenada `scales.y.getPixelForValue(valor)` com etiqueta discreta — garantindo exibição confiável mesmo quando houver apenas 1 ponto no eixo X (ex.: recorte **Hoje** ou apenas 1 matéria).
  - Criar `src/Nomine.Web/Components/Shared/GraficoChart.razor` / `.razor.cs`:
    - Parâmetros: `string ConfiguracaoJson`, `int AlturaPx = 300`, `string AriaLabel = "Gráfico de desempenho"`.
    - `OnAfterRenderAsync`: importa `./js/graficoChart.js` uma vez e chama `renderizar` apenas quando `firstRender` ou `ConfiguracaoJson` mudou (evitando re-renderizações desnecessárias do canvas).
    - `DisposeAsync`: chama `destruir` e libera `_moduloJs` capturando `JSDisconnectedException` e `TaskCanceledException`.
- **Alternativas consideradas:**
  - *Carregar Chart.js via CDN (jsDelivr/cdnjs)*: descartado para manter coerência com `Bootstrap` e `SortableJS` (todos hospedados localmente em `wwwroot/lib/`) e garantir funcionamento offline em desenvolvimento.
  - *Instalar pacote NuGet wrapper de Chart.js (ex.: ChartJs.Blazor)*: descartado para evitar dependências NuGet extras desnecessárias e manter controle total via JS Interop conforme `openspec/project.md`.

### 3. Navegação (`NavMenu.razor`)

- Adicionar o link `Desempenho` (`/desempenho`) em `src/Nomine.Web/Components/Layout/NavMenu.razor` logo após `Histórico`, mantendo o menu principal organizado pelo fluxo natural do estudante: `Início` → `Estudar` → `Registrar` → `Histórico` → `Desempenho` → `Ciclo` → `Edital` → `Concursos` → `Preferências`.

## Risks / Trade-offs

- **[Canvas do Chart.js reaproveitado ou destruído ao alternar entre estado vazio e estado com dados]** → Mitigado usando `@key` ou renderização condicional clara + `destruir(id)` no `DisposeAsync` e antes de cada `new Chart(...)` em `graficoChart.js`.
- **[Callbacks de formatação (`%` ou `min`) em opções do Chart.js não podem ser serializados em JSON puro]** → Mitigado passando um metadado simples (`formatoEixoY: "percentual" | "minutos" | "inteiro"`) dentro da configuração enviada ao `graficoChart.js`, que injeta os callbacks de `ticks.callback` e `tooltip.callbacks.label` em português (`pt-BR`) no lado JS.
- **[Gráfico de Acerto por matéria com muitos nomes longos no eixo X em telas mobile]** → Mitigado usando a `Sigla` da matéria no eixo X (curta e legível) e exibindo o nome completo da matéria + acertos/feitas no tooltip do gráfico, além de `maintainAspectRatio: false` com container responsivo.
- **[Download do asset `chart.umd.min.js` durante o `apply` exige acesso à rede]** → Mitigado executando o download isolado do arquivo oficial do Chart.js v4 UMD com verificação de integridade/sintaxe via `node --check` e commitando o asset em `wwwroot/lib/chartjs/`.

## Migration Plan

Nenhuma migration de banco de dados é necessária. Todas as tabelas e índices utilizados (`SessoesEstudo`, `Materias`, `Concursos`, `PreferenciasEstudo` e `IX_SessoesEstudo_ConcursoId_DataSessao`) já existem no banco.
