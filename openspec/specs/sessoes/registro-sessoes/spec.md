# sessoes/registro-sessoes Specification

## Purpose

Permitir ao estudante registrar sessões de estudo detalhadas vinculadas a materiais de teoria (por páginas/aulas), cadernos de questões (parciais ou completos) ou registros rápidos/avulsos por nó folha e tipo de atividade, com baixo atrito e isolamento estrito por usuário.

## Requirements

### Requirement: Registro de sessão vinculada a material de teoria
O sistema SHALL permitir registrar uma sessão de estudo vinculada a um material de teoria do concurso ativo, pré-preenchendo a página/aula inicial com a última página/aula alcançada e registrando página/aula inicial, página/aula final, tempo gasto e data da sessão.

#### Scenario: Pré-preenchimento da página inicial e registro de avanço contínuo
- **GIVEN** que um material de teoria de 60 páginas tem última página alcançada igual a 24
- **WHEN** o estudante seleciona esse material para registrar uma sessão, mantém a página inicial 24, informa página final 38 e tempo gasto de 50 minutos e confirma o salvamento
- **THEN** a sessão é persistida com tipo Teoria e vínculo ao material, e o progresso do material passa para 38 de 60 páginas (63,3%)

#### Scenario: Registro de releitura sem regressão ou duplicação do progresso
- **GIVEN** que um material de teoria de 60 páginas já alcançou a página 38
- **WHEN** o estudante registra uma releitura informando página inicial 10, página final 22 e tempo gasto de 30 minutos
- **THEN** a sessão de 30 minutos é persistida e contabilizada no tempo total estudado do tópico, enquanto o progresso do material permanece em 38 de 60 páginas

#### Scenario: Validação de páginas/aulas inválidas no registro de teoria
- **WHEN** o estudante tenta salvar uma sessão de teoria com página inicial negativa, página final menor que 1, página final menor que a página inicial ou tempo gasto menor ou igual a zero
- **THEN** o sistema rejeita o registro com mensagem amigável de validação em português

#### Scenario: Registro com página final acima do total cadastrado no material
- **GIVEN** que um material de teoria possui total de 60 páginas cadastradas
- **WHEN** o estudante registra página final 65
- **THEN** o sistema rejeita a operação informando que a página/aula final não pode ultrapassar o total cadastrado no material (ou orientando a atualizar o total do material)

### Requirement: Registro parcial ou completo vinculado a caderno de questões
O sistema SHALL permitir registrar sessões vinculadas a um caderno de questões do concurso ativo informando quantidade de questões feitas, quantidade de acertos, tempo gasto e data da sessão, acumulando os totais no caderno e na árvore do edital.

#### Scenario: Registro parcial de um caderno de questões
- **GIVEN** que um caderno de questões com meta de 30 questões ainda não possui sessões registradas
- **WHEN** o estudante registra 15 questões feitas, 10 acertos e 40 minutos gastos
- **THEN** a sessão é persistida com tipo Questões e vínculo ao caderno, exibindo 15 de 30 concluídas (50%) e taxa de acerto de 66,7%

#### Scenario: Registro cumulativo que ultrapassa a meta do caderno
- **GIVEN** que um caderno com meta de 30 questões já possui 20 questões feitas (15 acertos)
- **WHEN** o estudante registra mais 15 questões feitas e 12 acertos em 45 minutos
- **THEN** a sessão é persistida, o caderno exibe 35 de 30 questões feitas, taxa de acerto acumulada de 77,1% (27 de 35) e indicador visual de conclusão limitado a 100%

#### Scenario: Validação de questões feitas e acertos no registro de caderno
- **WHEN** o estudante tenta salvar uma sessão de caderno de questões com questões feitas menor ou igual a zero, acertos negativos, acertos maiores que questões feitas ou tempo gasto menor ou igual a zero
- **THEN** o sistema rejeita o registro com mensagem amigável de validação em português

### Requirement: Registro rápido ou avulso sem material prévio
O sistema SHALL permitir registrar uma sessão de estudo diretamente por Matéria, Nó Folha e Tipo de Atividade (Teoria, Questões, Revisão ou Lei Seca) sem exigir o cadastro prévio de um material específico, respeitando o limite de baixo atrito de até 3 interações após selecionar a atividade.

#### Scenario: Registro avulso de Revisão ou Lei Seca
- **GIVEN** que o estudante possui um concurso ativo com matérias e nós folha cadastrados
- **WHEN** ele seleciona Matéria, Nó Folha, Tipo de Atividade "Revisão" (ou "Lei Seca"), informa 35 minutos gastos e confirma o salvamento
- **THEN** a sessão é persistida sem vínculo a material, contabilizando os 35 minutos no nó folha, no tópico pai (se houver) e na matéria

#### Scenario: Registro avulso de Questões com acertos
- **GIVEN** que o estudante opta pelo registro avulso selecionando Tipo de Atividade "Questões"
- **WHEN** ele informa 20 questões feitas, 16 acertos e 45 minutos gastos
- **THEN** a sessão é persistida sem vínculo a caderno, somando 20 questões feitas, 16 acertos (80%) e 45 minutos às métricas do nó folha e da árvore do edital

#### Scenario: Registro com data personalizada e rejeição de data futura
- **WHEN** o estudante escolhe uma data passada válida para a sessão
- **THEN** o sistema persiste a sessão na data informada; caso tente informar uma data futura em relação à data atual, o sistema rejeita com mensagem amigável de validação em português

#### Scenario: Bloqueio de registro em tópico pai com subtópicos
- **GIVEN** que existe um tópico raiz que possui subtópicos cadastrados
- **WHEN** ocorre uma tentativa de registrar uma sessão diretamente nesse tópico pai
- **THEN** o sistema recusa a operação informando que sessões devem ser registradas em nós folha (subtópicos ou tópicos sem subtópicos)

#### Scenario: Acesso à tela de registro sem concurso ativo ou sem nós folha cadastrados
- **GIVEN** que o estudante autenticado não possui concurso ativo ou o concurso ativo ainda não possui matérias/tópicos folha cadastrados no Edital Verticalizado
- **WHEN** ele acessa a tela dedicada de registro de sessões
- **THEN** o sistema exibe estado orientativo claro em português com atalhos diretos para configurar um concurso ou cadastrar tópicos no Edital Verticalizado

#### Scenario: Isolamento de escrita e leitura por usuário e concurso ativo
- **GIVEN** que o Usuário A tenta registrar uma sessão referenciando tópico ou material pertencente ao Usuário B ou a um concurso distinto do tópico informado
- **WHEN** a requisição é processada
- **THEN** o sistema recusa a operação sem persistir a sessão e sem expor dados do Usuário B
