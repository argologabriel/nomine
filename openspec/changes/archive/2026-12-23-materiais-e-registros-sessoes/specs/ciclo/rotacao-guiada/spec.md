# Spec Delta

## MODIFIED Requirements

### Requirement: Destaque do próximo bloco ativo e sugestão de tópico na tela de Estudar
O sistema SHALL destacar na tela de Estudar o próximo bloco ativo da fila do Ciclo de Estudos do concurso ativo — exibindo matéria, sigla, duração planejada e posição no ciclo — sugerir o próximo tópico folha e o próximo material pendente vinculado a ele, integrar o cronômetro auxiliar ao bloco e permitir registrar a sessão diretamente na tela com opção de concluir o bloco ao salvar.

#### Scenario: Exibição do bloco atual com sugestão de nó folha
- **GIVEN** que o estudante possui um concurso ativo com ciclo gerado e a matéria do bloco atual possui tópicos e subtópicos no edital
- **WHEN** ele acessa a tela de Estudar
- **THEN** o sistema exibe em destaque o bloco atual do ciclo (matéria, duração planejada e posição na fila) e sugere o próximo nó folha (subtópico ou tópico sem subtópicos) seguindo a ordem hierárquica do edital, além de apresentar uma prévia dos próximos blocos ativos da fila

#### Scenario: Exibição do bloco atual com sugestão de nó folha e material pendente
- **GIVEN** que o estudante possui um concurso ativo com ciclo gerado e a matéria do bloco atual possui nós folha no edital com materiais cadastrados, sendo ao menos um ainda com conclusão inferior a 100%
- **WHEN** ele acessa a tela de Estudar
- **THEN** o sistema sugere o primeiro nó folha com pendência na ordem hierárquica do edital, destaca o próximo material pendente desse tópico com seu progresso atual e disponibiliza o cronômetro auxiliar e o formulário de registro pré-preenchido para o bloco atual

#### Scenario: Registro de sessão direto na tela de Estudar com opção de concluir bloco
- **GIVEN** que o estudante está na tela de Estudar com o bloco atual em destaque e seleciona o material sugerido (ou registro avulso) no tópico folha escolhido
- **WHEN** ele registra a sessão de estudo (usando tempo cronometrado ou manual) com a opção "Concluir bloco e avançar ciclo" marcada
- **THEN** o sistema persiste a sessão, atualiza o progresso do material e avança automaticamente a rotação para o próximo bloco ativo da fila; caso a opção esteja desmarcada, o bloco atual permanece em destaque para permitir novas sessões no mesmo bloco

#### Scenario: Troca de tópico folha na matéria do bloco atual atualiza materiais disponíveis
- **GIVEN** que a matéria do bloco atual possui múltiplos nós folha com diferentes materiais cadastrados
- **WHEN** o estudante seleciona outro nó folha daquela matéria na tela de Estudar
- **THEN** a lista de materiais e o material pendente sugerido são atualizados imediatamente para o nó folha selecionado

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
- **THEN** apenas o bloco atual, a fila, a sugestão de tópico e os materiais do concurso ativo do Usuário A são carregados
