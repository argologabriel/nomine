# sessoes/gestao-materiais Specification

## Purpose

Permitir ao estudante cadastrar, editar, acompanhar o progresso derivado e excluir materiais rastreáveis de teoria (PDF/aula) e cadernos de questões vinculados exclusivamente a nós folha do Edital Verticalizado do concurso ativo, com isolamento estrito por usuário.

## Requirements

### Requirement: Cadastro de materiais rastreáveis vinculados exclusivamente a nós folha
O sistema SHALL permitir ao usuário autenticado cadastrar materiais de estudo dos tipos Teoria (PDF/Aula) e Caderno de Questões vinculados exclusivamente a um nó folha (subtópico ou tópico sem subtópicos) do concurso ativo, validando os campos obrigatórios e o pertencimento ao usuário.

#### Scenario: Cadastro de material de teoria em nó folha
- **GIVEN** que o estudante possui um concurso ativo com um nó folha no Edital Verticalizado
- **WHEN** ele cadastra um material do tipo Teoria informando nome (ex.: "PDF 03 - Crase") e total de páginas/aulas maior que zero (ex.: 60)
- **THEN** o material é persistido vinculado ao nó folha com progresso inicial igual a 0 de 60 (0%) e exibido imediatamente na lista de materiais do nó

#### Scenario: Cadastro de caderno de questões com link externo opcional
- **GIVEN** que o estudante possui um concurso ativo com um nó folha no Edital Verticalizado
- **WHEN** ele cadastra um material do tipo Caderno de Questões informando nome (ex.: "Caderno - Árvores Binárias"), meta de questões maior que zero (ex.: 30) e um endereço externo opcional válido (HTTP/HTTPS)
- **THEN** o caderno é persistido vinculado ao nó folha com 0 de 30 questões feitas (0% concluído, 0% de acerto) e exibe o link externo quando informado

#### Scenario: Bloqueio de cadastro de material em tópico pai com subtópicos
- **GIVEN** que existe um tópico raiz que possui um ou mais subtópicos cadastrados
- **WHEN** ocorre uma tentativa de cadastrar um material vinculado diretamente a esse tópico pai
- **THEN** o sistema recusa a operação com mensagem de regra de negócio informando que materiais só podem ser vinculados a nós folha (subtópicos ou tópicos sem subtópicos)

#### Scenario: Rejeição de dados inválidos no cadastro de material
- **WHEN** o estudante tenta cadastrar um material com nome vazio, total de páginas/aulas menor ou igual a zero, meta de questões menor ou igual a zero ou endereço externo com formato de URL inválido (não HTTP/HTTPS)
- **THEN** o sistema rejeita a operação com mensagem amigável de validação em português sem persistir o registro

#### Scenario: Isolamento de escrita ao cadastrar material por usuário
- **GIVEN** que o Usuário A tenta cadastrar um material vinculado a um tópico pertencente ao Usuário B
- **WHEN** a requisição é processada
- **THEN** o sistema recusa a operação sem criar o material no concurso do Usuário B

### Requirement: Progresso derivado dos materiais a partir das sessões registradas
O sistema SHALL calcular o progresso de cada material exclusivamente a partir das sessões de estudo vinculadas a ele, sem permitir regressão por releituras em teoria e limitando o percentual visual de conclusão a 100% em cadernos de questões que ultrapassem a meta.

#### Scenario: Cálculo de progresso de material de teoria sem regressão em releitura
- **GIVEN** que um material de teoria de 60 páginas possui uma sessão com página final 32 e outra sessão posterior de releitura das páginas 10 a 20
- **WHEN** o sistema exibe os dados do material
- **THEN** o progresso exibido permanece na maior página final alcançada (32 de 60 páginas — 53,3%) e não regride para 20

#### Scenario: Cálculo de progresso de material de teoria sem sessões
- **GIVEN** que um material de teoria de 40 páginas não possui nenhuma sessão registrada
- **WHEN** o sistema exibe os dados do material
- **THEN** o progresso exibido é 0 de 40 páginas (0%)

#### Scenario: Cálculo de progresso de caderno de questões dentro e acima da meta
- **GIVEN** que um caderno de questões com meta de 30 questões possui duas sessões registradas: 20 feitas (15 acertos) e 15 feitas (13 acertos)
- **WHEN** o sistema exibe os dados do caderno
- **THEN** o sistema exibe o total real realizado (35 de 30 questões), taxa de acerto consolidada de 80% (28 de 35) e percentual visual de conclusão limitado a 100%

### Requirement: Edição e exclusão de materiais do concurso ativo
O sistema SHALL permitir ao usuário autenticado editar os metadados de seus materiais e excluir materiais com confirmação, preservando a consistência do histórico e respeitando o isolamento por usuário.

#### Scenario: Edição de metadados de material existente
- **GIVEN** que o estudante possui um material cadastrado no concurso ativo
- **WHEN** ele edita o nome, o total de páginas/aulas (ou meta de questões) ou o endereço externo do caderno com valores válidos
- **THEN** as alterações são persistidas mantendo o tipo original do material imutável e o percentual de conclusão é recalculado imediatamente com base no novo total ou meta

#### Scenario: Bloqueio de alteração de tipo ou redução de total abaixo do avanço registrado em teoria
- **GIVEN** que um material de teoria de 60 páginas já possui sessão registrada com página final 38
- **WHEN** ocorre tentativa de alterar o tipo do material para Caderno de Questões ou reduzir o total de páginas para 30
- **THEN** o sistema recusa a operação com mensagem amigável de regra de negócio informando que o tipo do material não pode ser alterado e que o total de páginas/aulas não pode ser menor que a maior página/aula já alcançada (38)

#### Scenario: Exclusão de material com confirmação
- **GIVEN** que o estudante possui um material cadastrado no concurso ativo
- **WHEN** ele confirma a exclusão do material
- **THEN** o material é removido da listagem do nó folha, as sessões previamente registradas para o tópico permanecem íntegras como registros sem vínculo ao material removido e as métricas do Edital Verticalizado são atualizadas de forma consistente

#### Scenario: Isolamento de leitura, edição e exclusão por usuário
- **GIVEN** que existe um material pertencente ao Usuário B
- **WHEN** o Usuário A tenta listar, editar ou excluir esse material
- **THEN** o sistema recusa a operação sem expor ou alterar dados do Usuário B
