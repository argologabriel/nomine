# desempenho/resumo-inicial Specification

## Purpose

Apresentar no topo da página inicial (`/`) do estudante autenticado um resumo objetivo do concurso ativo com contagem regressiva para a prova, horas estudadas na semana atual, taxa de acerto geral frente à meta e sequência de dias consecutivos estudados, com isolamento estrito por usuário.

## Requirements

### Requirement: Exibição dos cartões de resumo inicial do concurso ativo
O sistema SHALL exibir no topo da página inicial (`/`) quatro cartões de resumo rápido referentes exclusivamente ao concurso ativo do usuário autenticado: contagem regressiva para a prova, horas estudadas na semana atual, taxa de acerto geral comparada à meta do estudante e sequência de dias consecutivos estudados.

#### Scenario: Exibição completa dos 4 cartões com dados reais do concurso ativo
- **GIVEN** que o estudante autenticado possui um concurso ativo com data da prova futura, disponibilidade semanal configurada, meta de taxa de acerto de 75% e sessões registradas nos últimos 3 dias consecutivos (incluindo hoje)
- **WHEN** ele acessa a página inicial (`/`)
- **THEN** o sistema exibe os 4 cartões com os dias restantes até a prova, o total de horas estudadas de segunda-feira até hoje comparado à meta semanal, a taxa de acerto geral com indicação visual frente à meta de 75% e a sequência ativa de 3 dias consecutivos

#### Scenario: Casos de borda na contagem regressiva da prova
- **GIVEN** que o concurso ativo possui data da prova igual a hoje, data já passada ou data não informada
- **WHEN** o estudante acessa a página inicial (`/`)
- **THEN** o cartão exibe respectivamente "Hoje!" (prova hoje), "Encerrada" com a data realizada (prova passada) ou "Não definida" com atalho para configurar a data em Meus Concursos

#### Scenario: Sequência de dias consecutivos ativa ontem ou interrompida
- **GIVEN** que a última sessão do concurso ativo foi registrada ontem (mantendo 4 dias seguidos até ontem) ou há mais de 2 dias
- **WHEN** o estudante acessa a página inicial (`/`)
- **THEN** o cartão mantém a sequência ativa de 4 dias com orientação para estudar hoje quando o último registro foi ontem, ou exibe 0 dias quando houve intervalo superior a 1 dia sem registros

#### Scenario: Concurso ativo sem sessões registradas ou sem questões resolvidas
- **GIVEN** que o concurso ativo ainda não possui sessões registradas (ou possui apenas sessões de teoria sem questões)
- **WHEN** o estudante acessa a página inicial (`/`)
- **THEN** o sistema exibe 0h na semana, sequência de 0 dias e indicação clara de que ainda não há questões registradas no cartão de taxa de acerto (sem erro de divisão por zero)

#### Scenario: Acesso à página inicial sem concurso ativo
- **GIVEN** que o estudante autenticado ainda não possui concurso cadastrado
- **WHEN** ele acessa a página inicial (`/`)
- **THEN** o sistema exibe o estado orientativo convidando a importar um edital ou criar um concurso manualmente, sem exibir cartões de métricas vazios

#### Scenario: Isolamento do resumo inicial por concurso ativo e usuário
- **GIVEN** que o Usuário A alterna entre Concurso 1 e Concurso 2 e existe um Usuário B com sessões registradas
- **WHEN** o Usuário A acessa a página inicial (`/`)
- **THEN** apenas os dados, horas semanais, taxa de acerto e sequência de dias do concurso ativo do Usuário A são calculados e exibidos
