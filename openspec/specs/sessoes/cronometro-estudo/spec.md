# sessoes/cronometro-estudo Specification

## Purpose

Oferecer um cronômetro auxiliar executado inteiramente no navegador para acompanhar o tempo de estudo frente à meta do bloco atual do ciclo, sem requisições contínuas ao servidor e preenchendo o formulário de registro somente mediante confirmação explícita do estudante.

## Requirements

### Requirement: Contagem client-side com controles básicos e exibição da meta do bloco
O sistema SHALL disponibilizar um cronômetro auxiliar executado integralmente no navegador com controles de Iniciar, Pausar e Reiniciar, calculado por timestamps para manter precisão mesmo em troca de aba e exibindo a meta de duração do bloco atual sem enviar requisições contínuas ao servidor durante a contagem.

#### Scenario: Início, pausa e retomada do cronômetro sem tráfego contínuo ao servidor
- **GIVEN** que o estudante está na tela de estudo com um bloco de meta de 60 minutos
- **WHEN** ele aciona "Iniciar", aguarda a passagem do tempo, aciona "Pausar" e depois retoma a contagem
- **THEN** o visor atualiza o tempo decorrido continuamente no navegador com base em timestamps locais, exibe o progresso frente à meta do bloco e não dispara chamadas contínuas ao servidor durante a contagem

#### Scenario: Reinício do cronômetro
- **GIVEN** que o cronômetro possui tempo acumulado (em execução ou pausado)
- **WHEN** ele aciona "Reiniciar"
- **THEN** o tempo acumulado retorna para 00:00:00, a contagem é interrompida e o estado salvo localmente é limpo

#### Scenario: Persistência opcional no navegador entre recarregamentos da tela
- **GIVEN** que o estudante iniciou ou pausou o cronômetro na tela de estudo
- **WHEN** ele recarrega a página ou retorna à tela no mesmo navegador
- **THEN** o cronômetro restaura o tempo decorrido corretamente a partir dos timestamps salvos em armazenamento local do navegador (quando disponível) sem perder o andamento do bloco atual

### Requirement: Transferência explícita do tempo para o formulário com edição manual preservada
O sistema SHALL preencher o campo de tempo do formulário de registro de sessão somente quando o estudante acionar explicitamente a finalização/confirmação da contagem, mantendo liberdade total para editar ou informar o tempo manualmente antes de salvar.

#### Scenario: Finalizar contagem preenche o formulário de registro
- **GIVEN** que o cronômetro acumulou 42 minutos e 10 segundos de estudo
- **WHEN** o estudante aciona "Finalizar e usar tempo"
- **THEN** a contagem é encerrada, o campo de tempo do formulário de registro é preenchido com os minutos cronometrados (arredondando para no mínimo 1 minuto quando houver contagem válida) e o formulário permanece editável antes de salvar

#### Scenario: Finalizar contagem bloqueado quando tempo decorrido é zero
- **GIVEN** que o cronômetro está zerado (`00:00:00`), ainda não iniciado ou recém-reiniciado
- **WHEN** o estudante visualiza os controles do cronômetro
- **THEN** a ação "Finalizar e usar tempo" permanece desabilitada até existir contagem válida, sem sobrescrever o campo de tempo do formulário

#### Scenario: Edição manual do tempo independente do cronômetro
- **GIVEN** que o estudante não usou o cronômetro ou já recebeu o valor transferido pelo cronômetro
- **WHEN** ele digita manualmente um novo valor em minutos no formulário de registro e salva a sessão
- **THEN** o sistema aceita e persiste exatamente o valor manual informado pelo estudante
