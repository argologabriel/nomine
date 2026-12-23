# concursos/gestao-concursos Specification

## Purpose

Permitir que o estudante crie, consulte, edite, exclua e alterne entre múltiplos concursos independentes, mantendo o concurso ativo persistido como escopo principal da plataforma e garantindo isolamento estrito por usuário.

## Requirements

### Requirement: Criação manual de concurso
O sistema SHALL permitir que o usuário autenticado crie um novo concurso informando nome e cargo/órgão obrigatórios, além de banca e data da prova opcionais, definindo-o automaticamente como concurso ativo quando for o primeiro concurso do usuário.

#### Scenario: Criação do primeiro concurso do usuário
- **GIVEN** que o estudante autenticado ainda não possui concursos cadastrados
- **WHEN** ele cria um concurso informando nome e cargo/órgão válidos (com ou sem banca e data da prova)
- **THEN** o concurso é persistido vinculado ao `UsuarioId` da sessão e definido automaticamente como concurso ativo do estudante

#### Scenario: Criação de concurso adicional mantendo isolamento
- **GIVEN** que o estudante já possui um concurso ativo cadastrado
- **WHEN** ele cria um segundo concurso com dados válidos
- **THEN** o novo concurso é criado de forma independente sem alterar matérias ou tópicos do concurso anterior

#### Scenario: Validação de campos obrigatórios no cadastro de concurso
- **WHEN** o estudante tenta criar um concurso com nome vazio, cargo/órgão vazio ou texto acima do limite permitido
- **THEN** o sistema rejeita a criação e exibe mensagens claras de validação em português junto aos campos afetados

### Requirement: Listagem e gestão de múltiplos concursos
O sistema SHALL listar exclusivamente os concursos pertencentes ao usuário autenticado, permitindo editar seus metadados e excluir concursos com confirmação explícita.

#### Scenario: Listagem isolada por usuário
- **GIVEN** que existem concursos cadastrados para o Usuário A e para o Usuário B
- **WHEN** o Usuário A acessa a listagem de concursos
- **THEN** o sistema exibe apenas os concursos pertencentes ao `UsuarioId` do Usuário A, destacando qual é o concurso ativo

#### Scenario: Edição de metadados do concurso
- **GIVEN** que o estudante possui um concurso cadastrado
- **WHEN** ele altera nome, cargo/órgão, banca ou data da prova com valores válidos e salva
- **THEN** as alterações são persistidas para o concurso do usuário autenticado sem afetar sua estrutura de matérias e tópicos

#### Scenario: Exclusão de concurso ativo com outros concursos existentes
- **GIVEN** que o estudante possui dois concursos cadastrados e exclui o concurso que estava ativo
- **WHEN** a exclusão é confirmada
- **THEN** o concurso e sua hierarquia de matérias e tópicos são removidos e o sistema promove automaticamente outro concurso restante do usuário como novo concurso ativo

#### Scenario: Exclusão do último concurso do usuário
- **GIVEN** que o estudante possui apenas um concurso cadastrado
- **WHEN** ele confirma a exclusão desse concurso
- **THEN** o concurso é removido e o usuário permanece sem concurso ativo, recebendo orientação clara para criar ou importar um novo concurso

#### Scenario: Tentativa de editar ou excluir concurso de outro usuário
- **GIVEN** que o Usuário A tenta editar, ativar ou excluir um concurso pertencente ao Usuário B
- **WHEN** a operação é submetida
- **THEN** o sistema recusa a operação com erro amigável de recurso não encontrado ou acesso negado sem modificar os dados do Usuário B

### Requirement: Seleção e persistência do concurso ativo
O sistema SHALL permitir alternar o concurso ativo entre os concursos do usuário autenticado, refletindo imediatamente o concurso selecionado na navegação e na tela inicial da plataforma.

#### Scenario: Alternância de concurso ativo
- **GIVEN** que o estudante possui pelo menos dois concursos cadastrados
- **WHEN** ele seleciona outro concurso como ativo
- **THEN** o concurso escolhido passa a ser o único concurso ativo do usuário, persistido entre navegações e sessões, e o indicador de concurso ativo no layout é atualizado

#### Scenario: Acesso à página inicial com concurso ativo definido
- **GIVEN** que o estudante autenticado possui um concurso ativo configurado
- **WHEN** ele acessa a rota inicial da plataforma
- **THEN** o sistema exibe resumo e acesso direto ao Edital Verticalizado do concurso ativo e à gestão de concursos

#### Scenario: Acesso à página inicial sem concurso cadastrado
- **GIVEN** que o estudante autenticado ainda não possui nenhum concurso cadastrado
- **WHEN** ele acessa a rota inicial da plataforma
- **THEN** o sistema apresenta ações diretas para importar um edital (PDF ou texto) ou criar um concurso manualmente
