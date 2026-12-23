# concursos/edital-verticalizado Specification

## Purpose

Exibir e permitir a edição contínua do Edital Verticalizado do concurso ativo em árvore expansível de até 3 níveis (Matéria → Tópico → Subtópico), com busca textual, métricas consolidadas por nível e isolamento estrito por concurso e usuário.

## Requirements

### Requirement: Visualização hierárquica do Edital Verticalizado
O sistema SHALL exibir o edital do concurso ativo do usuário autenticado em formato de árvore expansível de até 3 níveis (Matéria → Tópico → Subtópico), consolidando em cada nível tempo total estudado, total de questões feitas, taxa de acerto (%) e percentual de conclusão dos materiais vinculados aos nós folha, com acesso aos materiais de cada nó folha.

#### Scenario: Exibição da árvore de 3 níveis do concurso ativo
- **GIVEN** que o estudante possui um concurso ativo com matérias, tópicos e subtópicos cadastrados sem materiais ou sessões registradas
- **WHEN** ele acessa a tela do Edital Verticalizado
- **THEN** o sistema carrega exclusivamente a estrutura do concurso ativo pertencente ao `UsuarioId` da sessão, exibindo matérias com sigla e peso (1 a 5), seus tópicos e subtópicos expansíveis e indicadores zerados (`0` / `0%`)

#### Scenario: Agregação hierárquica das métricas reais de subtópico para tópico, matéria e concurso
- **GIVEN** que uma matéria possui um tópico pai com dois subtópicos contendo materiais e sessões registradas (ex.: Subtópico 1 com 60 min, 20 questões feitas, 16 acertos e 50% de conclusão de materiais; Subtópico 2 com 30 min, 10 questões feitas, 5 acertos e 100% de conclusão de materiais)
- **WHEN** o estudante acessa o Edital Verticalizado
- **THEN** cada subtópico exibe suas métricas próprias, o tópico pai consolida o somatório de tempo (90 min), total de questões (30), taxa de acerto ponderada pelo total de acertos sobre questões feitas (70%) e conclusão agregada dos materiais dos filhos (75%), e a matéria e o resumo geral do concurso consolidam todos os seus nós folha

#### Scenario: Visualização e acesso aos materiais vinculados em cada nó folha
- **GIVEN** que um nó folha do edital possui materiais de teoria e/ou cadernos de questões vinculados
- **WHEN** o estudante expande ou abre a área de materiais desse nó folha no Edital Verticalizado
- **THEN** o sistema exibe os materiais vinculados com seu progresso derivado (páginas/aulas ou questões feitas sobre a meta e taxa de acerto) e ações para adicionar, editar, excluir material ou registrar uma sessão diretamente a partir do nó

#### Scenario: Acesso ao Edital Verticalizado sem concurso ativo
- **GIVEN** que o estudante autenticado não possui nenhum concurso cadastrado
- **WHEN** ele acessa a rota do Edital Verticalizado
- **THEN** o sistema exibe estado vazio amigável em português com atalhos diretos para importar um edital ou criar um concurso manualmente

#### Scenario: Concurso ativo sem matérias cadastradas
- **GIVEN** que o estudante possui um concurso ativo recém-criado manualmente sem matérias
- **WHEN** ele acessa o Edital Verticalizado
- **THEN** o sistema exibe os dados do concurso ativo e convite claro para adicionar a primeira matéria

#### Scenario: Isolamento entre múltiplos concursos e usuários
- **GIVEN** que o Usuário A alterna entre Concurso 1 e Concurso 2 e existe um Usuário B com seus próprios concursos
- **WHEN** o Usuário A visualiza o Edital Verticalizado
- **THEN** apenas as matérias, tópicos, subtópicos, materiais e métricas de sessões do concurso ativo do Usuário A são exibidos

### Requirement: Busca textual no Edital Verticalizado
O sistema SHALL permitir filtrar a árvore do Edital Verticalizado por termo textual correspondente a nome ou sigla de matéria, título de tópico ou título de subtópico, preservando o contexto hierárquico dos itens encontrados.

#### Scenario: Busca correspondente a um subtópico
- **GIVEN** que o concurso ativo possui matérias com tópicos e subtópicos
- **WHEN** o estudante digita um termo presente no título de um subtópico
- **THEN** a árvore exibe apenas os ramos correspondentes, mantendo visíveis a matéria e o tópico pai do subtópico encontrado

#### Scenario: Busca sem correspondências
- **WHEN** o estudante informa um termo que não corresponde a nenhuma matéria, tópico ou subtópico do concurso ativo
- **THEN** o sistema exibe mensagem informando que nenhum item foi encontrado e permite limpar a busca para restaurar a árvore completa

### Requirement: Edição contínua da árvore do edital com limite de 3 níveis
O sistema SHALL permitir ao usuário autenticado adicionar, editar e remover matérias, tópicos e subtópicos do concurso ativo a qualquer momento, impondo o limite máximo de 3 níveis (Matéria → Tópico → Subtópico), preservando a integridade de nós folha que já possuam materiais ou sessões e validando propriedade por `UsuarioId`.

#### Scenario: Adição e edição de matéria com peso válido
- **GIVEN** que o estudante está no Edital Verticalizado do concurso ativo
- **WHEN** ele adiciona ou edita uma matéria informando nome, sigla e peso entre 1 e 5
- **THEN** a matéria é persistida no concurso ativo e exibida imediatamente na árvore

#### Scenario: Rejeição de matéria com peso fora da faixa de 1 a 5
- **WHEN** o estudante tenta salvar uma matéria com peso menor que 1 ou maior que 5, ou com nome/sigla vazios
- **THEN** o sistema rejeita a operação com mensagem amigável de validação em português

#### Scenario: Adição de tópico e subtópico dentro do limite de 3 níveis
- **GIVEN** que o concurso ativo possui uma matéria e um tópico raiz sem materiais ou sessões vinculadas diretamente
- **WHEN** ele adiciona um tópico na matéria e um subtópico abaixo desse tópico raiz
- **THEN** ambos são persistidos na hierarquia correta mantendo a estrutura Matéria → Tópico → Subtópico

#### Scenario: Bloqueio de criação de subtópico sob tópico folha com materiais ou sessões vinculados
- **GIVEN** que um tópico raiz (atualmente nó folha) já possui ao menos um material cadastrado ou uma sessão registrada vinculada diretamente a ele
- **WHEN** o estudante tenta adicionar um subtópico abaixo desse tópico raiz
- **THEN** o sistema bloqueia a operação com mensagem de regra de negócio clara informando que não é possível criar subtópicos sob um tópico que já possui materiais ou sessões registradas diretamente, evitando perda ou inconsistência de dados

#### Scenario: Bloqueio de criação de quarto nível hierárquico
- **GIVEN** que existe um subtópico (3º nível, cujo tópico pai já é um tópico)
- **WHEN** ocorre uma tentativa de cadastrar um novo tópico filho vinculado a esse subtópico
- **THEN** o sistema bloqueia a operação com mensagem de regra de negócio informando que a hierarquia do edital permite no máximo 3 níveis (Matéria → Tópico → Subtópico)

#### Scenario: Edição e exclusão de matéria, tópico ou subtópico
- **GIVEN** que o estudante possui matérias, tópicos, subtópicos, materiais e sessões no concurso ativo
- **WHEN** ele edita um título ou confirma a exclusão de uma matéria, tópico pai ou subtópico
- **THEN** a alteração é persistida de forma consistente, removendo em cascata os filhos, materiais e sessões pertencentes ao nó ou matéria excluída e recalculando as métricas remanescentes

#### Scenario: Isolamento de escrita por usuário
- **GIVEN** que o Usuário A tenta adicionar, editar ou excluir matéria ou tópico pertencente a um concurso do Usuário B
- **WHEN** a requisição é processada
- **THEN** o sistema recusa a operação sem alterar os registros do Usuário B
