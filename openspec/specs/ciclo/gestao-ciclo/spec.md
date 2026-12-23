# ciclo/gestao-ciclo Specification

## Purpose

Gerar automaticamente e permitir a personalização contínua da fila ordenada de blocos do Ciclo de Estudos do concurso ativo, preservando ajustes manuais do estudante e garantindo isolamento estrito por concurso e usuário.

## Requirements

### Requirement: Geração automática do ciclo proporcional aos pesos e disponibilidade semanal
O sistema SHALL gerar automaticamente uma fila ordenada de blocos de estudo para o concurso ativo do usuário autenticado, distribuindo a disponibilidade semanal configurada de forma proporcional aos pesos das matérias (1 a 5), com durações arredondadas em múltiplos de 15 minutos, piso de 30 minutos e teto de 90 minutos por bloco.

#### Scenario: Geração do ciclo usando disponibilidade em modo total semanal
- **GIVEN** que o estudante autenticado possui um concurso ativo com matérias de pesos distintos e disponibilidade semanal configurada maior que zero no modo total semanal
- **WHEN** ele acessa o Ciclo de Estudos sem ciclo previamente gerado ou aciona a geração inicial
- **THEN** o sistema cria e persiste uma fila ordenada de blocos proporcionais aos pesos, com cada bloco em múltiplo de 15 minutos entre 30 e 90 minutos, vinculada exclusivamente ao concurso ativo do usuário

#### Scenario: Geração do ciclo usando disponibilidade configurada por dia da semana
- **GIVEN** que o estudante configurou sua disponibilidade semanal por dia da semana com soma semanal maior que zero e possui matérias no concurso ativo
- **WHEN** o ciclo é gerado automaticamente
- **THEN** o sistema utiliza o total semanal resultante da soma dos dias configurados para calcular proporcionalmente os blocos do ciclo

#### Scenario: Disponibilidade semanal não configurada ou igual a zero
- **GIVEN** que o estudante possui concurso ativo com matérias, mas ainda não configurou horas semanais disponíveis (total igual a zero)
- **WHEN** ele acessa a tela do Ciclo de Estudos para gerar o ciclo
- **THEN** o sistema informa claramente que é necessário configurar a disponibilidade semanal e oferece atalho direto para a tela de preferências de estudo

#### Scenario: Acesso ao ciclo sem concurso ativo ou sem matérias cadastradas
- **GIVEN** que o estudante não possui concurso ativo ou o concurso ativo ainda não tem matérias no edital
- **WHEN** ele acessa a tela do Ciclo de Estudos
- **THEN** o sistema exibe estado vazio amigável em português com atalhos diretos para cadastrar/importar um concurso ou adicionar matérias no Edital Verticalizado

#### Scenario: Isolamento de ciclo entre múltiplos concursos e usuários
- **GIVEN** que o Usuário A possui dois concursos distintos com ciclos próprios e existe um Usuário B com seu próprio concurso ativo
- **WHEN** o Usuário A alterna o concurso ativo e consulta o Ciclo de Estudos
- **THEN** o sistema exibe apenas o ciclo pertencente ao concurso ativo atual do Usuário A, sem expor dados do outro concurso nem do Usuário B

### Requirement: Divisão e intercalação de blocos acima do teto de duração
O sistema SHALL dividir matérias cuja carga semanal calculada exceda 90 minutos em múltiplos blocos entre 30 e 90 minutos (múltiplos de 15 minutos) e intercalar esses blocos na fila para evitar blocos consecutivos da mesma matéria sempre que possível.

#### Scenario: Matéria com carga semanal superior a 90 minutos dividida e intercalada
- **GIVEN** que o concurso ativo possui múltiplas matérias e uma matéria de peso alto recebe carga semanal calculada superior a 90 minutos (por exemplo, 180 minutos)
- **WHEN** o ciclo é gerado automaticamente
- **THEN** a matéria é dividida em múltiplos blocos de no máximo 90 minutos e no mínimo 30 minutos (múltiplos de 15 minutos), posicionados de forma intercalada com blocos de outras matérias sem repetição consecutiva quando houver outras matérias disponíveis

#### Scenario: Caso de borda com única matéria no edital
- **GIVEN** que o concurso ativo possui apenas uma matéria cadastrada e a disponibilidade semanal gera mais de um bloco
- **WHEN** o ciclo é gerado automaticamente
- **THEN** o sistema divide a carga em múltiplos blocos entre 30 e 90 minutos (múltiplos de 15 minutos) sem falhar, mesmo sendo inevitável que blocos da mesma matéria fiquem consecutivos

### Requirement: Personalização da fila de blocos e relevância das matérias
O sistema SHALL permitir ao usuário autenticado reordenar blocos por arrastar-e-soltar e por controles acessíveis de subir/descer, ajustar a duração individual de cada bloco em múltiplos de 15 minutos entre 30 e 90 minutos, alterar o peso/relevância das matérias (1 a 5) e ativar ou pausar matérias no ciclo, validando propriedade por `UsuarioId`.

#### Scenario: Reordenação de blocos por arrastar-e-soltar e controles acessíveis
- **GIVEN** que o estudante possui um ciclo com dois ou mais blocos
- **WHEN** ele reordena os blocos arrastando um item para nova posição ou acionando os controles de subir/descer
- **THEN** a nova ordem sequencial dos blocos é persistida imediatamente e mantida após recarregar a página

#### Scenario: Rejeição de reordenação com lista de blocos inválida
- **WHEN** o sistema recebe uma requisição de reordenação com lista incompleta, duplicada ou contendo identificador de bloco que não pertence ao ciclo do concurso ativo do usuário
- **THEN** o sistema recusa a operação com mensagem de regra de negócio em português sem alterar a ordenação persistida

#### Scenario: Ajuste válido da duração de um bloco
- **GIVEN** que o estudante visualiza um bloco no ciclo do concurso ativo
- **WHEN** ele altera a duração do bloco para um valor múltiplo de 15 minutos entre 30 e 90 minutos (por exemplo, 75 minutos)
- **THEN** o sistema persiste a nova duração daquele bloco e atualiza o total de horas planejadas no ciclo

#### Scenario: Rejeição de duração inválida para um bloco
- **WHEN** o estudante tenta salvar uma duração menor que 30 minutos, maior que 90 minutos ou que não seja múltipla de 15 minutos (por exemplo, 20, 40 ou 105 minutos)
- **THEN** o sistema rejeita a alteração com mensagem de validação amigável em português sem corromper o ciclo

#### Scenario: Alteração de relevância sincronizada com o edital sem sobrescrever a fila
- **GIVEN** que o estudante já personalizou a ordem ou duração dos blocos do ciclo
- **WHEN** ele altera o peso/relevância de uma matéria (entre 1 e 5) na gestão do ciclo
- **THEN** o novo peso é persistido na matéria (refletindo também no Edital Verticalizado) sem sobrescrever automaticamente a fila atual de blocos

#### Scenario: Pausar e reativar matéria no ciclo
- **GIVEN** que o estudante possui uma matéria ativa no ciclo do concurso ativo
- **WHEN** ele pausa a matéria e posteriormente a reativa
- **THEN** o estado pausado/ativo é persistido na matéria do ciclo mantendo seus blocos visíveis e identificáveis na fila, sem apagá-los

#### Scenario: Reativação de matéria sem blocos após regeração do ciclo
- **GIVEN** que uma matéria estava pausada quando o estudante acionou "Regerar ciclo" e, por isso, não possui blocos na fila atual
- **WHEN** o estudante reativa essa matéria no ciclo
- **THEN** o sistema marca a matéria como ativa e anexa automaticamente um bloco inicial válido (múltiplo de 15 minutos, entre 30 e 90 minutos) ao final da fila, preservando os blocos existentes

#### Scenario: Isolamento de escrita na personalização do ciclo
- **GIVEN** que o Usuário A tenta reordenar, alterar duração, pausar ou regerar o ciclo de um concurso pertencente ao Usuário B
- **WHEN** a operação é solicitada
- **THEN** o sistema recusa a operação sem modificar os dados do Usuário B

### Requirement: Preservação de edições manuais e regeração explícita do ciclo
O sistema SHALL preservar todas as edições manuais realizadas pelo estudante no ciclo, anexando novas matérias cadastradas no edital ao final da fila sem sobrescrever ajustes existentes, mantendo consistência quando matérias forem removidas do edital e executando o recálculo completo pelos pesos apenas mediante ação explícita de "Regerar ciclo" com confirmação.

#### Scenario: Nova matéria adicionada no edital entra ao final da fila existente
- **GIVEN** que o concurso ativo já possui um ciclo personalizado pelo estudante e uma nova matéria é adicionada no Edital Verticalizado
- **WHEN** o estudante acessa o Ciclo de Estudos ou a tela de Estudar
- **THEN** a nova matéria é incorporada automaticamente ao final da fila com bloco inicial válido em múltiplo de 15 minutos (entre 30 e 90 minutos), preservando intactas a ordem, durações e pausas dos blocos anteriores

#### Scenario: Remoção de matéria no edital mantém consistência do ciclo
- **GIVEN** que uma matéria presente no ciclo do concurso ativo é excluída no Edital Verticalizado
- **WHEN** a exclusão é concluída
- **THEN** os blocos associados àquela matéria são removidos de forma consistente e a ordenação sequencial dos blocos restantes é preservada sem falhas

#### Scenario: Recálculo completo mediante ação explícita de regerar ciclo
- **GIVEN** que o estudante alterou pesos de matérias, disponibilidade semanal ou personalizou o ciclo manualmente
- **WHEN** ele aciona "Regerar ciclo" e confirma a ação
- **THEN** o sistema recalcula integralmente a fila de blocos com base nos pesos atuais das matérias ativas e na disponibilidade semanal vigente, substituindo a fila anterior

#### Scenario: Cancelamento da confirmação de regeração preserva o ciclo
- **GIVEN** que o estudante acionou "Regerar ciclo" e o diálogo de confirmação está aberto
- **WHEN** ele cancela a operação
- **THEN** nenhuma alteração é aplicada à fila existente do ciclo

#### Scenario: Bloqueio de regeração quando todas as matérias estão pausadas ou sem disponibilidade semanal
- **GIVEN** que todas as matérias do concurso ativo estão pausadas no ciclo ou a disponibilidade semanal configurada é igual a zero
- **WHEN** o estudante confirma a ação "Regerar ciclo"
- **THEN** o sistema rejeita o recálculo com mensagem amigável em português orientando a ativar ao menos uma matéria ou configurar a disponibilidade semanal, preservando o estado anterior do ciclo
