# concursos/importacao-edital Specification

## Purpose

Permitir que o estudante importe o conteúdo programático de um edital por envio de arquivo PDF (até 10 MB) ou texto colado via extração inteligente desacoplada, revise e ajuste toda a estrutura extraída antes de salvar, e disponha de fallback manual em caso de falha.

## Requirements

### Requirement: Envio de edital em PDF ou texto para extração
O sistema SHALL permitir ao usuário autenticado enviar um arquivo PDF de até 10 MB ou colar o texto do conteúdo programático para extrair automaticamente matérias, siglas sugeridas, pesos (1 a 5), tópicos e subtópicos.

#### Scenario: Extração bem-sucedida a partir de arquivo PDF válido
- **GIVEN** que o estudante autenticado acessa a tela de importação de edital
- **WHEN** ele envia um arquivo `.pdf` válido com tamanho menor ou igual a 10 MB e inicia a extração
- **THEN** o sistema exibe retorno visual claro de carregamento durante o processamento e apresenta o rascunho estruturado na tela de revisão pré-criação com matérias, siglas, pesos, tópicos e subtópicos extraídos

#### Scenario: Extração bem-sucedida a partir de texto colado
- **GIVEN** que o estudante autenticado seleciona a opção de colar texto do conteúdo programático
- **WHEN** ele informa o texto do edital e aciona a extração
- **THEN** o sistema processa o texto exibindo indicador de carregamento e carrega as matérias, siglas sugeridas, pesos, tópicos e subtópicos na tela de revisão pré-criação

#### Scenario: Rejeição de arquivo PDF acima de 10 MB ou formato inválido
- **WHEN** o estudante tenta enviar um arquivo com tamanho superior a 10 MB, vazio ou que não seja PDF
- **THEN** o sistema rejeita o arquivo antes da extração com mensagem amigável em português informando o limite de 10 MB ou o formato aceito

#### Scenario: Rejeição de texto vazio
- **WHEN** o estudante tenta iniciar a extração por texto sem preencher o conteúdo programático
- **THEN** o sistema impede o envio e exibe mensagem de validação solicitando o texto do edital

### Requirement: Resiliência e fallback manual na falha de extração
O sistema SHALL tratar falhas inesperadas ou respostas vazias do serviço de extração de forma amigável, oferecendo continuidade imediata por cadastro manual sem perda dos metadados já preenchidos.

#### Scenario: Falha na extração via IA com opção de continuar manualmente
- **GIVEN** que o serviço de extração retorna erro ou não consegue estruturar o conteúdo enviado
- **WHEN** a falha ocorre durante o processamento do PDF ou texto
- **THEN** o sistema encerra o indicador de carregamento, exibe mensagem amigável em português explicando que não foi possível extrair o edital e oferece ação direta para continuar criando o concurso e as matérias manualmente

### Requirement: Revisão pré-criação e salvamento do edital importado
O sistema SHALL exibir uma tela de revisão antes de persistir o edital extraído, permitindo ao estudante corrigir metadados do concurso, editar, adicionar, remover e mesclar matérias, bem como gerenciar tópicos e subtópicos dentro do limite máximo de 3 níveis.

#### Scenario: Correção, adição e remoção de matérias, tópicos e subtópicos na revisão
- **GIVEN** que o rascunho extraído está aberto na tela de revisão pré-criação
- **WHEN** o estudante altera nome, sigla e peso (1 a 5) de uma matéria, adiciona um novo tópico ou subtópico e remove um item indesejado
- **THEN** o rascunho em tela reflete todas as alterações antes de qualquer persistência no banco de dados

#### Scenario: Mesclagem de duas matérias na revisão
- **GIVEN** que o rascunho extraído possui duas matérias distintas que o estudante deseja unificar
- **WHEN** o estudante seleciona a matéria de origem e a matéria de destino para mesclar
- **THEN** todos os tópicos e subtópicos da matéria de origem são incorporados à matéria de destino sem perda e a matéria de origem é removida do rascunho

#### Scenario: Validação da estrutura revisada antes de salvar
- **WHEN** o estudante tenta salvar o edital revisado sem nome/cargo do concurso, sem nenhuma matéria, com peso fora da faixa de 1 a 5 ou com matéria/tópico sem título
- **THEN** o sistema bloqueia o salvamento e exibe mensagens claras de validação em português indicando os ajustes necessários

#### Scenario: Confirmação e persistência do edital revisado
- **GIVEN** que o estudante concluiu a revisão com metadados e estrutura válidos (até 3 níveis)
- **WHEN** ele confirma a criação do concurso importado
- **THEN** o sistema persiste atomicamente o concurso, suas matérias, tópicos e subtópicos vinculados ao `UsuarioId` da sessão, ativa o novo concurso e direciona o usuário ao Edital Verticalizado do concurso criado
