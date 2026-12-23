# conta/preferencias-estudo Specification

## Purpose

Permitir que o estudante autenticado consulte e atualize suas preferências individuais de estudo — meta padrão de taxa de acerto e disponibilidade semanal de horas — com validações de consistência e isolamento estrito por usuário.

## Requirements

### Requirement: Consulta das preferências de estudo do usuário autenticado
O sistema SHALL exibir as preferências de estudo pertencentes exclusivamente ao usuário autenticado na sessão atual, utilizando valores padrão válidos para contas recém-criadas.

#### Scenario: Visualização inicial por usuário recém-cadastrado
- **GIVEN** que o estudante acabou de criar sua conta e está autenticado
- **WHEN** ele acessa a tela de Preferências de Estudo
- **THEN** o sistema exibe suas preferências carregadas exclusivamente pelo identificador do usuário da sessão, com meta padrão inicial de 75% e disponibilidade semanal pronta para configuração

#### Scenario: Visualização de preferências previamente salvas
- **GIVEN** que o estudante já salvou sua meta de acerto e disponibilidade semanal
- **WHEN** ele retorna à tela de Preferências de Estudo em uma nova navegação ou sessão
- **THEN** o sistema exibe exatamente os valores persistidos para o usuário autenticado

#### Scenario: Bloqueio de acesso não autenticado
- **WHEN** um visitante não autenticado tenta acessar a rota de Preferências de Estudo
- **THEN** o sistema bloqueia o acesso e redireciona para a tela de entrada

### Requirement: Configuração da meta padrão de taxa de acerto
O sistema SHALL permitir ao usuário autenticado definir sua meta padrão de taxa de acerto em percentual entre 1% e 100%, validando o intervalo permitido antes de persistir.

#### Scenario: Atualização válida da meta de acerto
- **GIVEN** que o estudante está autenticado na tela de Preferências de Estudo
- **WHEN** ele informa uma meta de acerto válida (por exemplo, 80%) e confirma o salvamento
- **THEN** o sistema persiste a nova meta para o usuário autenticado e exibe feedback visual de sucesso em português

#### Scenario: Meta de acerto fora do intervalo permitido
- **GIVEN** que o estudante está autenticado na tela de Preferências de Estudo
- **WHEN** ele tenta salvar uma meta menor que 1% (como 0% ou valor negativo) ou maior que 100%
- **THEN** o sistema rejeita a alteração e exibe mensagem de validação amigável em português sem alterar o dado persistido

### Requirement: Configuração da disponibilidade semanal de horas
O sistema SHALL permitir ao usuário autenticado informar sua disponibilidade semanal de estudo (em horas inteiras ou decimais, como `1,5` horas) escolhendo entre modo **total semanal** ou **por dia da semana** (segunda a domingo), garantindo consistência entre os valores e limites físicos válidos.

#### Scenario: Salvamento em modo total semanal
- **GIVEN** que o estudante seleciona o modo de disponibilidade por total semanal
- **WHEN** ele informa um total semanal válido (por exemplo, 20 ou 15,5 horas) e salva
- **THEN** o sistema persiste o modo total semanal com o valor informado para o usuário autenticado e exibe confirmação de sucesso

#### Scenario: Salvamento em modo por dia da semana
- **GIVEN** que o estudante seleciona o modo de disponibilidade por dia da semana
- **WHEN** ele informa horas válidas por dia, inteiras ou decimais (por exemplo, 1,5 hora de segunda a sexta, 4 horas no sábado e 2 horas no domingo) e salva
- **THEN** o sistema persiste as horas de cada dia da semana, consolida o total semanal equivalente (13,5 horas) e exibe confirmação de sucesso

#### Scenario: Alternância entre modo por dia e modo total semanal
- **GIVEN** que o estudante possuía disponibilidade salva por dia da semana
- **WHEN** ele alterna para o modo total semanal, informa um novo total válido e salva
- **THEN** o sistema atualiza o modo ativo e o total semanal de forma consistente sem manter valores diários conflitantes como fonte ativa

#### Scenario: Rejeição de horas inválidas ou acima dos limites físicos
- **GIVEN** que o estudante está na tela de Preferências de Estudo
- **WHEN** ele informa horas negativas, mais de 24 horas em um único dia, mais de 168 horas no total semanal ou total semanal igual a 0 horas
- **THEN** o sistema impede o salvamento e exibe mensagem clara de validação em português indicando o limite violado

#### Scenario: Isolamento estrito entre usuários
- **GIVEN** que existem dois usuários distintos cadastrados (Usuário A e Usuário B)
- **WHEN** o Usuário A atualiza sua meta de acerto e sua disponibilidade semanal autenticado em sua sessão
- **THEN** apenas o registro associado ao `UsuarioId` do Usuário A é modificado, permanecendo inalteradas as preferências do Usuário B
