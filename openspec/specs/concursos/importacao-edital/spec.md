# concursos/importacao-edital Specification

## Purpose

Permitir que o estudante importe o conteúdo programático de um edital por envio de arquivo PDF (até 10 MB) ou texto colado via extração inteligente desacoplada, revise e ajuste toda a estrutura extraída antes de salvar, e disponha de fallback manual em caso de falha.

## Requirements

### Requirement: Envio de edital em PDF ou texto para extração
O sistema SHALL permitir ao usuário autenticado enviar um arquivo PDF de até 10 MB ou colar o texto do conteúdo programático dentro do limite de tamanho suportado para extrair automaticamente matérias, siglas sugeridas, pesos (1 a 5), tópicos e subtópicos.

#### Scenario: Extração bem-sucedida a partir de arquivo PDF válido
- **GIVEN** que o estudante autenticado acessa a tela de importação de edital e informa o cargo desejado
- **WHEN** ele envia um arquivo `.pdf` válido com tamanho menor ou igual a 10 MB e inicia a extração
- **THEN** o sistema exibe retorno visual claro de carregamento durante o processamento e apresenta o rascunho estruturado na tela de revisão pré-criação com matérias, siglas, pesos, tópicos e subtópicos extraídos para o cargo informado

#### Scenario: Extração bem-sucedida a partir de texto colado
- **GIVEN** que o estudante autenticado seleciona a opção de colar texto do conteúdo programático
- **WHEN** ele informa o texto do edital dentro do limite suportado e aciona a extração
- **THEN** o sistema processa o texto exibindo indicador de carregamento e carrega as matérias, siglas sugeridas, pesos, tópicos e subtópicos na tela de revisão pré-criação

#### Scenario: Rejeição de arquivo PDF acima de 10 MB ou formato inválido
- **WHEN** o estudante tenta enviar um arquivo com tamanho superior a 10 MB, vazio ou que não seja PDF
- **THEN** o sistema rejeita o arquivo antes da extração com mensagem amigável em português informando o limite de 10 MB ou o formato aceito

#### Scenario: Rejeição de texto vazio
- **WHEN** o estudante tenta iniciar a extração por texto sem preencher o conteúdo programático
- **THEN** o sistema impede o envio e exibe mensagem de validação solicitando o texto do edital

#### Scenario: Rejeição de texto acima do limite máximo suportado
- **WHEN** o estudante cola um texto cujo comprimento excede o limite máximo configurado para extração
- **THEN** o sistema rejeita o envio antes de acionar o provedor externo com mensagem amigável em português orientando reduzir o trecho ou enviar o edital em PDF

#### Scenario: Bloqueio de extração de PDF sem cargo informado
- **GIVEN** que o estudante selecionou um arquivo PDF válido, porém deixou o campo Cargo / Órgão vazio
- **WHEN** ele aciona a extração do edital a partir do PDF
- **THEN** o sistema bloqueia o envio antes de acionar o provedor externo de IA e notifica o estudante em português que é necessário preencher o cargo desejado para filtrar as matérias do edital

#### Scenario: Filtragem da extração por cargo informado em edital multicargo
- **GIVEN** que o estudante preencheu o campo Cargo / Órgão antes de acionar a extração de um edital em PDF ou texto contendo múltiplos cargos
- **WHEN** ele inicia a extração
- **THEN** o sistema envia o cargo informado como filtro ao serviço de extração para retornar na revisão pré-criação apenas as matérias aplicáveis àquele cargo (conhecimentos básicos/comuns exigidos para o cargo e seus conhecimentos específicos), ignorando conteúdos exclusivos de outros cargos

### Requirement: Resiliência e fallback manual na falha de extração
O sistema SHALL tratar falhas inesperadas, erros de comunicação externa, limites de cota, timeout, credenciais inválidas ou respostas vazias do serviço de extração de forma amigável, oferecendo continuidade imediata por cadastro manual sem perda dos metadados já preenchidos.

#### Scenario: Falha na extração via IA com opção de continuar manualmente
- **GIVEN** que o serviço de extração retorna erro ou não consegue estruturar o conteúdo enviado
- **WHEN** a falha ocorre durante o processamento do PDF ou texto
- **THEN** o sistema encerra o indicador de carregamento, exibe mensagem amigável em português explicando que não foi possível extrair o edital e oferece ação direta para continuar criando o concurso e as matérias manualmente

#### Scenario: Timeout ou indisponibilidade temporária do provedor de IA
- **GIVEN** que o estudante já preencheu metadados opcionais do concurso e iniciou a extração por PDF ou texto
- **WHEN** o provedor externo de IA excede o tempo limite configurado, sofre falha de rede ou retorna indisponibilidade temporária
- **THEN** o sistema encerra o carregamento sem falhar a sessão, preserva os metadados preenchidos, exibe mensagem amigável orientando tentar novamente ou seguir manualmente e habilita o botão de continuidade manual

#### Scenario: Limite de cota ou excesso de requisições no provedor de IA
- **GIVEN** que o estudante aciona a extração de um edital usando o provedor real de IA
- **WHEN** o provedor retorna erro de limite de requisições ou cota excedida
- **THEN** o sistema informa de forma amigável em português que o serviço de extração atingiu o limite temporário de uso e oferece continuidade imediata no modo manual

#### Scenario: Credencial de IA ausente ou inválida sem exposição de segredos
- **GIVEN** que o provedor real de IA está ativo, porém a chave de API está ausente, expirada ou rejeitada pelo provedor
- **WHEN** o estudante inicia a extração de um edital
- **THEN** o sistema exibe mensagem amigável em português indicando indisponibilidade na configuração do serviço de IA com opção de continuar manualmente, sem expor chaves, cabeçalhos ou detalhes internos na tela ou nos logs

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

### Requirement: Configuração segura do provedor de extração de edital
O sistema SHALL permitir selecionar por configuração entre o provedor real de extração via IA e o provedor simulado, obtendo a chave de API exclusivamente de fontes seguras de configuração sem armazená-la no código-fonte nem em arquivos versionados.

#### Scenario: Execução com provedor real de IA configurado
- **GIVEN** que o ambiente está configurado para utilizar o provedor real de IA com modelo e chave de API válidos em configuração segura
- **WHEN** o estudante envia um PDF válido (até 10 MB) ou cola o texto do conteúdo programático
- **THEN** o sistema processa o conteúdo pelo provedor real de IA e preenche a revisão pré-criação com matérias, siglas, pesos, tópicos e subtópicos extraídos

#### Scenario: Execução com provedor simulado em ambiente sem chave
- **GIVEN** que o ambiente está configurado para utilizar o provedor simulado de extração
- **WHEN** o estudante envia um PDF válido ou cola texto na tela de importação
- **THEN** o sistema realiza a extração simulada sem realizar chamadas externas de rede e sem exigir chave de API configurada

#### Scenario: Rejeição de provedor não reconhecido na configuração
- **GIVEN** que a configuração de provedor de IA contém um valor inválido ou não suportado
- **WHEN** a aplicação inicializa a configuração do serviço de extração
- **THEN** o sistema falha explicitamente com erro claro de configuração sem alternar silenciosamente para o provedor simulado

### Requirement: Normalização e validação da saída estruturada da extração
O sistema SHALL normalizar e higienizar os dados estruturados retornados pela extração antes de carregá-los na tela de revisão, garantindo no máximo 3 níveis hierárquicos (Matéria → Tópico → Subtópico), pesos entre 1 e 5, siglas preenchidas e textos dentro dos limites permitidos.

#### Scenario: Normalização de pesos, siglas ausentes e textos acima do limite
- **GIVEN** que a resposta da IA contém espaços excedentes, peso ausente ou fora da faixa de 1 a 5, sigla vazia ou títulos acima do limite máximo de caracteres
- **WHEN** a resposta é processada para montagem do rascunho de revisão
- **THEN** o sistema remove espaços excedentes, ajusta pesos para o intervalo de 1 a 5 (usando 3 como padrão quando ausente), gera sigla coerente quando vazia e trunca os campos aos limites permitidos sem interromper a importação

#### Scenario: Descarte de itens vazios e garantia do limite de 3 níveis
- **GIVEN** que a resposta da IA inclui entradas vazias ou subníveis além do terceiro nível
- **WHEN** a resposta é convertida para o rascunho de revisão
- **THEN** o sistema descarta itens vazios e mantém estritamente a estrutura Matéria → Tópico → Subtópico

#### Scenario: Resposta da IA vazia, bloqueada ou malformada
- **GIVEN** que o provedor de IA retorna resposta vazia, bloqueada por filtro ou em formato JSON inválido ou sem nenhuma matéria identificável
- **WHEN** o sistema tenta interpretar o retorno da extração
- **THEN** a operação é encerrada com mensagem amigável em português e o fluxo de fallback manual é oferecido ao estudante
