# desempenho/painel-desempenho Specification

## Purpose

Permitir ao estudante analisar sua evolução individual no concurso ativo por meio de recortes temporais configuráveis, indicadores principais comparados ao próprio período anterior e gráficos analíticos frente à sua meta de taxa de acerto, sem comparações externas e com isolamento estrito por usuário.

## Requirements

### Requirement: Indicadores de desempenho por recorte temporal e comparação individual
O sistema SHALL permitir na tela de Desempenho (`/desempenho`) alternar entre os recortes temporais Hoje, 7 dias, 30 dias e Todo o período, exibindo questões feitas, taxa de acerto (%) frente à meta configurada, tempo de estudo e ritmo médio (horas/dia e questões/dia), acompanhados da variação em relação ao período anterior equivalente do próprio usuário quando aplicável.

#### Scenario: Consulta de indicadores em 7 dias ou 30 dias com comparação ao período anterior
- **GIVEN** que o estudante possui sessões registradas no concurso ativo nos últimos 14 dias e meta de acerto de 75%
- **WHEN** ele acessa `/desempenho` no recorte "7 dias" (ou alterna para "Hoje" ou "30 dias")
- **THEN** o sistema exibe questões feitas, taxa de acerto (destacando se está acima ou abaixo da meta de 75%), tempo total estudado e ritmo médio (horas/dia e questões/dia), mostrando para cada indicador a variação frente ao período anterior equivalente do próprio estudante (em percentual ou pontos percentuais para a taxa de acerto)

#### Scenario: Consulta no recorte Todo o período sem variação comparativa
- **GIVEN** que o estudante possui sessões registradas ao longo de vários dias no concurso ativo
- **WHEN** ele seleciona o recorte "Todo o período"
- **THEN** o sistema consolida todas as sessões do concurso ativo, calcula o ritmo médio considerando os dias decorridos desde a primeira sessão até hoje e omite badges de variação comparativa por não existir período anterior

#### Scenario: Período anterior zerado ou período atual sem questões resolvidas
- **GIVEN** que o período anterior equivalente não possui sessões registradas (ou o período atual possui apenas sessões de teoria sem questões)
- **WHEN** o estudante consulta o painel de desempenho
- **THEN** o sistema trata divisões por zero de forma segura exibindo indicação amigável ("Novo no período" ou "Sem base anterior") e exibindo "—" na taxa de acerto quando não houver questões resolvidas

#### Scenario: Estados vazios orientativos no painel de desempenho
- **GIVEN** que o estudante não possui concurso ativo, ou o concurso ativo ainda não possui sessões registradas, ou não há sessões no recorte temporal selecionado
- **WHEN** ele acessa ou alterna o período em `/desempenho`
- **THEN** o sistema exibe estado orientativo claro em português com atalhos diretos para configurar o concurso, registrar uma sessão ou alternar para "Todo o período"

#### Scenario: Isolamento de leitura do painel por concurso ativo e usuário
- **GIVEN** que o Usuário A alterna entre Concurso 1 e Concurso 2 e existe um Usuário B com sessões registradas
- **WHEN** o Usuário A consulta `/desempenho`
- **THEN** apenas as sessões, matérias e meta de taxa de acerto pertencentes ao concurso ativo do Usuário A compõem os indicadores e variações

### Requirement: Gráficos analíticos individuais frente à meta do estudante
O sistema SHALL exibir na tela de Desempenho (`/desempenho`) três gráficos analíticos individuais — Volume diário, Acerto por matéria e Evolução do acerto — refletindo o recorte temporal selecionado e destacando a linha de meta de taxa de acerto configurada pelo estudante.

#### Scenario: Exibição e alternância de métrica no gráfico de Volume diário
- **GIVEN** que o concurso ativo possui sessões registradas no recorte selecionado (ex.: 7 dias)
- **WHEN** o estudante visualiza o gráfico de Volume diário e alterna entre "Tempo (min)" e "Questões"
- **THEN** o gráfico exibe uma barra por dia do período selecionado (incluindo dias zerados nos recortes de 7 e 30 dias para evidenciar constância) e atualiza a série sem duplicar ou corromper o gráfico

#### Scenario: Exibição do gráfico de Acerto por matéria comparado à meta
- **GIVEN** que o concurso ativo possui sessões com questões resolvidas em uma ou mais matérias no recorte selecionado e meta de acerto de 75%
- **WHEN** o estudante visualiza o gráfico de Acerto por matéria
- **THEN** o sistema exibe o percentual de acerto de cada disciplina com questões no período junto à linha pontilhada de referência da meta (75%), destacando visualmente matérias acima e abaixo da meta

#### Scenario: Exibição do gráfico de Evolução do acerto com linha pontilhada de meta
- **GIVEN** que o concurso ativo possui sessões com questões resolvidas em datas distintas no período selecionado
- **WHEN** o estudante visualiza o gráfico de Evolução do acerto
- **THEN** o sistema exibe a linha temporal da taxa de acerto (escala de 0% a 100%) acompanhada de uma linha pontilhada horizontal indicando a meta configurada pelo estudante (ex.: 75%)

#### Scenario: Período sem questões registradas para gráficos de acerto
- **GIVEN** que no recorte temporal selecionado há apenas sessões de teoria/revisão sem questões resolvidas
- **WHEN** o estudante visualiza a área dos gráficos de Acerto por matéria e Evolução do acerto
- **THEN** o gráfico de Volume diário continua exibindo o tempo estudado normalmente, enquanto os gráficos de acerto exibem estado vazio amigável informando que ainda não há questões resolvidas no período selecionado

#### Scenario: Atualização consistente após edição ou exclusão de sessões no Histórico
- **GIVEN** que o estudante edita ou exclui uma sessão passada no Histórico
- **WHEN** ele acessa `/desempenho`
- **THEN** todos os indicadores, variações e os três gráficos refletem imediatamente os valores recalculados sem inconsistência numérica
