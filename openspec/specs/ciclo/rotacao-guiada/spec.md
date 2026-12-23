# ciclo/rotacao-guiada Specification

## Purpose

Conduzir a execução diária do estudante por meio da rotação guiada do Ciclo de Estudos do concurso ativo, destacando o próximo bloco ativo, sugerindo o próximo tópico folha do edital e permitindo avançar ou pular blocos de forma circular com isolamento por usuário.

## Requirements

### Requirement: Destaque do próximo bloco ativo e sugestão de tópico na tela de Estudar
O sistema SHALL destacar na tela de Estudar o próximo bloco ativo da fila do Ciclo de Estudos do concurso ativo — exibindo matéria, sigla, duração planejada e posição no ciclo — e sugerir o próximo tópico folha (subtópico ou tópico sem subtópicos) do edital vinculado àquela matéria.

#### Scenario: Exibição do bloco atual com sugestão de nó folha
- **GIVEN** que o estudante possui um concurso ativo com ciclo gerado e a matéria do bloco atual possui tópicos e subtópicos no edital
- **WHEN** ele acessa a tela de Estudar
- **THEN** o sistema exibe em destaque o bloco atual do ciclo (matéria, duração planejada e posição na fila) e sugere o próximo nó folha (subtópico ou tópico sem subtópicos) seguindo a ordem hierárquica do edital, além de apresentar uma prévia dos próximos blocos ativos da fila

#### Scenario: Matéria do bloco atual sem tópicos cadastrados no edital
- **GIVEN** que a matéria do bloco atual no ciclo ainda não possui tópicos cadastrados no Edital Verticalizado
- **WHEN** ele acessa a tela de Estudar
- **THEN** o sistema continua destacando o bloco atual com sua duração planejada, informa de forma amigável que não há tópicos cadastrados para sugestão e oferece atalho direto para o Edital Verticalizado

#### Scenario: Acesso à tela de Estudar sem concurso ativo, sem ciclo ou com todas as matérias pausadas
- **GIVEN** que o estudante não possui concurso ativo, ainda não gerou o ciclo (por exemplo, sem horas configuradas ou sem matérias) ou pausou todas as matérias do ciclo
- **WHEN** ele acessa a tela de Estudar
- **THEN** o sistema exibe estado orientativo claro em português com atalhos diretos para configurar o concurso, preferências de estudo ou o Ciclo de Estudos

#### Scenario: Isolamento da rotação guiada por concurso ativo e usuário
- **GIVEN** que o Usuário A alterna seu concurso ativo entre Concurso 1 e Concurso 2 e existe um Usuário B com seu próprio ciclo
- **WHEN** o Usuário A acessa a tela de Estudar
- **THEN** apenas o bloco atual, a fila e a sugestão de tópico do concurso ativo do Usuário A são carregados

### Requirement: Avanço circular da fila ao concluir ou pular bloco
O sistema SHALL permitir ao estudante concluir ou pular o bloco atual da rotação guiada, persistindo o avanço para o próximo bloco de matéria ativa na fila de forma circular, ignorando automaticamente matérias pausadas e mantendo a rotação consistente caso o bloco atual seja pausado ou removido.

#### Scenario: Concluir bloco avança para o próximo bloco ativo
- **GIVEN** que o ciclo do concurso ativo possui múltiplos blocos ativos e o bloco na posição 1 está em destaque
- **WHEN** o estudante aciona "Concluir bloco"
- **THEN** o sistema persiste o avanço da rotação para o bloco ativo seguinte, atualiza o ponteiro do ciclo e destaca a nova matéria e sugestão de tópico imediatamente

#### Scenario: Pular bloco ignora matérias pausadas na rotação
- **GIVEN** que o bloco atual está na posição 1, o bloco na posição 2 pertence a uma matéria pausada e o bloco na posição 3 pertence a uma matéria ativa
- **WHEN** o estudante aciona "Pular bloco"
- **THEN** o sistema ignora o bloco pausado da posição 2 e posiciona a rotação diretamente no bloco ativo da posição 3

#### Scenario: Volta circular ao concluir ou pular o último bloco ativo da fila
- **GIVEN** que o bloco em destaque é o último bloco de matéria ativa na fila do ciclo
- **WHEN** o estudante conclui ou pula esse bloco
- **THEN** a rotação retorna automaticamente ao primeiro bloco ativo da fila, iniciando uma nova volta do ciclo

#### Scenario: Consistência da rotação ao pausar ou excluir a matéria do bloco atual
- **GIVEN** que o bloco atual da rotação pertence a uma matéria que é posteriormente pausada no ciclo ou excluída do edital
- **WHEN** o estudante acessa a tela de Estudar ou o Ciclo de Estudos
- **THEN** o sistema reposiciona a rotação de forma segura para o próximo bloco ativo disponível sem exibir erro ou referência inválida

#### Scenario: Isolamento de escrita ao avançar a rotação do ciclo
- **GIVEN** que o Usuário A tenta concluir ou pular um bloco pertencente a um ciclo do Usuário B
- **WHEN** a ação é processada
- **THEN** o sistema recusa a operação sem alterar o estado da rotação do Usuário B
