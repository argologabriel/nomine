# sessoes/historico-sessoes Specification

## Purpose

Permitir ao estudante auditar todo o histórico de sessões de estudo do concurso ativo com filtros combináveis, busca textual, ordenação, paginação e resumo do recorte, além de editar ou excluir registros passados com recálculo consistente das métricas derivadas e isolamento estrito por usuário.

## Requirements

### Requirement: Listagem paginada, filtros, busca e ordenação do histórico de sessões
O sistema SHALL exibir o histórico paginado de sessões de estudo do concurso ativo do usuário autenticado, permitindo combinar filtros por matéria, tipo de atividade, intervalo de datas, busca textual (por título de tópico/subtópico ou nome de material) e ordenação, além de apresentar o resumo consolidado do recorte filtrado.

#### Scenario: Listagem padrão paginada das sessões do concurso ativo
- **GIVEN** que o estudante possui um concurso ativo com sessões de estudo registradas (de teoria, caderno de questões e avulsas)
- **WHEN** ele acessa a tela de Histórico
- **THEN** o sistema lista exclusivamente as sessões do concurso ativo ordenadas da data mais recente para a mais antiga, exibindo para cada item data, matéria (sigla e nome), caminho do nó folha, tipo de atividade, material vinculado (ou indicação de registro avulso/material removido), tempo gasto e detalhes de páginas ou questões/acerto, acompanhadas do resumo total do recorte e controles de paginação

#### Scenario: Filtragem combinada por matéria, tipo de atividade, intervalo de datas e busca textual
- **GIVEN** que o concurso ativo possui sessões distribuídas em múltiplas matérias, tipos de atividade, datas e materiais
- **WHEN** o estudante combina filtros de matéria, tipo de atividade, data inicial e final válidas e termo de busca correspondente a um tópico, subtópico ou nome de material (independentemente de maiúsculas/minúsculas ou acentuação)
- **THEN** o sistema retorna apenas as sessões que satisfazem todos os critérios, reinicia a paginação na página 1 e recalcula o resumo do recorte filtrado (total de sessões, tempo total, questões feitas e taxa de acerto)

#### Scenario: Alteração da ordenação do histórico
- **GIVEN** que o concurso ativo possui múltiplas sessões registradas em datas e durações variadas
- **WHEN** o estudante alterna a ordenação entre "Data mais recente", "Data mais antiga", "Maior tempo" e "Menor tempo"
- **THEN** o sistema reordena a consulta de forma determinística no banco de dados e exibe os registros na ordem escolhida

#### Scenario: Rejeição de intervalo de datas inválido
- **WHEN** o estudante informa uma data inicial posterior à data final nos filtros do histórico
- **THEN** o sistema rejeita a consulta com mensagem amigável de validação em português sem quebrar a tela

#### Scenario: Estados vazios orientativos no histórico
- **GIVEN** que o estudante não possui concurso ativo, ou o concurso ativo ainda não possui sessões registradas, ou os filtros aplicados não encontram correspondências
- **WHEN** ele acessa ou filtra a tela de Histórico
- **THEN** o sistema exibe estado vazio orientativo adequado em português com atalhos diretos para configurar o concurso, registrar a primeira sessão ou limpar os filtros ativos

#### Scenario: Isolamento de leitura entre múltiplos concursos e usuários
- **GIVEN** que o Usuário A alterna entre Concurso 1 e Concurso 2 e existe um Usuário B com sessões registradas
- **WHEN** o Usuário A consulta o Histórico
- **THEN** apenas as sessões pertencentes ao concurso ativo do Usuário A são listadas e contabilizadas no resumo

### Requirement: Edição consistente de sessões de estudo passadas
O sistema SHALL permitir ao usuário autenticado editar qualquer sessão de estudo do concurso ativo aplicando as mesmas regras de validação do registro de sessões e refletindo imediatamente as alterações no progresso derivado dos materiais, no Edital Verticalizado e na Rotação Guiada.

#### Scenario: Edição de sessão de teoria com recálculo da maior página alcançada
- **GIVEN** que um material de teoria de 60 páginas possui duas sessões: Sessão 1 (páginas 0 a 25) e Sessão 2 (páginas 25 a 45), exibindo progresso de 45 de 60 páginas
- **WHEN** o estudante edita a Sessão 2 alterando a página final de 45 para 35 e o tempo de 60 para 45 minutos
- **THEN** a sessão atualizada é persistida e o progresso derivado do material passa imediatamente para 35 de 60 páginas (58,3%), refletindo o novo tempo e conclusão no Edital Verticalizado e na tela de Estudar

#### Scenario: Edição de sessão de caderno de questões com recálculo acumulado
- **GIVEN** que um caderno de questões com meta de 30 possui uma sessão com 20 questões feitas e 10 acertos (50%)
- **WHEN** o estudante edita a sessão para 20 questões feitas e 16 acertos
- **THEN** a alteração é persistida e o caderno e o Edital Verticalizado refletem imediatamente 80% de acerto sem divergência numérica

#### Scenario: Edição alterando tópico, vínculo a material ou modo avulso
- **GIVEN** que existe uma sessão registrada em um tópico folha do concurso ativo
- **WHEN** o estudante edita a sessão movendo-a para outro nó folha (com material compatível ou modo avulso) e ajusta os campos correspondentes
- **THEN** a sessão é atualizada de forma consistente, removendo o impacto do nó/material anterior e aplicando-o ao novo nó/material nas métricas consolidadas

#### Scenario: Validação de regras de negócio na edição de sessão
- **WHEN** o estudante tenta salvar uma edição com data futura, tempo fora de 1 a 1440 minutos, tópico pai com subtópicos, página final maior que o total do material de teoria, página final menor que inicial ou acertos maiores que questões feitas
- **THEN** o sistema recusa a alteração com mensagem amigável em português preservando os dados anteriores da sessão

#### Scenario: Isolamento de edição por usuário e concurso ativo
- **GIVEN** que existe uma sessão pertencente ao Usuário B ou a um concurso inativo do Usuário A
- **WHEN** o Usuário A tenta editar essa sessão ou vinculá-la a tópico/material de outro usuário ou concurso
- **THEN** o sistema recusa a operação sem alterar nenhum registro

### Requirement: Exclusão consistente de sessões de estudo com confirmação
O sistema SHALL permitir ao usuário autenticado excluir qualquer sessão do concurso ativo mediante confirmação explícita, recalculando automaticamente o progresso dos materiais vinculados e as métricas do Edital Verticalizado a partir das sessões remanescentes.

#### Scenario: Exclusão da única sessão de um material de teoria retorna progresso para zero
- **GIVEN** que um material de teoria de 60 páginas possui uma única sessão registrada com página final 24 (40%)
- **WHEN** o estudante confirma a exclusão dessa sessão no Histórico
- **THEN** a sessão é removida definitivamente, o progresso derivado do material retorna para 0 de 60 páginas (0%) e o Edital Verticalizado e a tela de Estudar refletem imediatamente a redução de tempo e conclusão

#### Scenario: Exclusão de sessão em caderno de questões recalcula soma acumulada
- **GIVEN** que um caderno de questões com meta de 30 possui duas sessões: Sessão 1 (15 feitas, 12 acertos) e Sessão 2 (15 feitas, 6 acertos)
- **WHEN** o estudante confirma a exclusão da Sessão 2
- **THEN** o caderno e o Edital Verticalizado passam a refletir apenas a Sessão 1 (15 de 30 questões — 50% concluído, 80% de acerto)

#### Scenario: Ajuste automático de paginação ao excluir o último item da página atual
- **GIVEN** que o estudante está visualizando a página 2 do Histórico contendo apenas 1 registro
- **WHEN** ele confirma a exclusão desse registro
- **THEN** o sistema recarrega automaticamente a página anterior válida (página 1) sem exibir uma página vazia indevida

#### Scenario: Isolamento de exclusão por usuário e concurso ativo
- **GIVEN** que existe uma sessão pertencente ao Usuário B ou a um concurso inativo do Usuário A
- **WHEN** o Usuário A tenta excluir essa sessão
- **THEN** o sistema recusa a operação sem remover o registro
