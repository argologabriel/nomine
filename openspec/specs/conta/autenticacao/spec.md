# conta/autenticacao Specification

## Purpose

Gerenciar o acesso individual do estudante ao Nomine — incluindo cadastro, login, logout e recuperação de senha — além de proteger rotas autenticadas e adaptar a navegação responsiva conforme o estado da sessão.

## Requirements

### Requirement: Cadastro de nova conta
O sistema SHALL permitir que um visitante crie uma nova conta informando nome, e-mail válido e senha com confirmação, inicializando as preferências padrão do estudante.

#### Scenario: Cadastro bem-sucedido
- **WHEN** o visitante informa nome válido, e-mail ainda não cadastrado e senha que atende aos critérios mínimos com confirmação idêntica
- **THEN** a conta é criada com senha armazenada de forma segura (hash), o usuário é autenticado e redirecionado para a área inicial da plataforma

#### Scenario: E-mail já cadastrado
- **WHEN** o visitante tenta cadastrar uma conta com um e-mail já associado a outro usuário
- **THEN** o cadastro é rejeitado com mensagem amigável em português informando que o e-mail já está em uso

#### Scenario: Dados inválidos ou confirmação de senha divergente
- **WHEN** o visitante envia o formulário com campos obrigatórios vazios, e-mail malformado, senha abaixo dos critérios mínimos ou confirmação diferente da senha
- **THEN** o sistema bloqueia a criação da conta e exibe mensagens de validação claras em português junto aos campos afetados

### Requirement: Entrada na plataforma (Login)
O sistema SHALL autenticar o estudante por meio de e-mail e senha, mantendo a sessão ativa por cookie seguro e respeitando apenas URLs de retorno locais.

#### Scenario: Login com credenciais válidas
- **WHEN** o usuário informa e-mail e senha corretos de uma conta existente
- **THEN** a sessão autenticada é iniciada e o usuário é redirecionado para a área inicial da plataforma

#### Scenario: Login com URL de retorno local
- **GIVEN** que o usuário foi redirecionado para a tela de entrada a partir de uma rota interna protegida
- **WHEN** o usuário conclui o login com credenciais válidas
- **THEN** o sistema redireciona o usuário para a rota interna original

#### Scenario: Bloqueio de URL de retorno externa
- **WHEN** a tela de entrada recebe um parâmetro de retorno apontando para domínio externo e o usuário faz login com sucesso
- **THEN** o sistema ignora o endereço externo e redireciona para a rota inicial local da plataforma

#### Scenario: Credenciais inválidas
- **WHEN** o usuário informa e-mail inexistente ou senha incorreta
- **THEN** o acesso é negado com mensagem genérica em português ("E-mail ou senha inválidos.") sem revelar se o e-mail existe no sistema

### Requirement: Saída da plataforma (Logout)
O sistema SHALL permitir que o usuário autenticado encerre sua sessão de forma explícita e segura.

#### Scenario: Logout bem-sucedido
- **GIVEN** que o usuário está autenticado na plataforma
- **WHEN** o usuário aciona a opção de sair
- **THEN** a sessão e o cookie de autenticação são encerrados e o usuário é redirecionado para a tela de entrada

#### Scenario: Acesso a rota protegida após logout
- **GIVEN** que o usuário acabou de encerrar a sessão
- **WHEN** ele tenta acessar novamente uma rota autenticada pelo navegador
- **THEN** o acesso é bloqueado e o usuário é redirecionado para a tela de entrada

### Requirement: Recuperação e redefinição de senha
O sistema SHALL permitir que o usuário solicite a recuperação de senha por e-mail e defina uma nova senha mediante token válido, sem expor a existência de contas cadastradas.

#### Scenario: Solicitação de recuperação para e-mail cadastrado
- **WHEN** o usuário solicita recuperação informando um e-mail cadastrado
- **THEN** o sistema gera um token temporário, dispara o link de redefinição pelo serviço de e-mail configurado (em desenvolvimento, registrando o link no log/console) e exibe mensagem neutra confirmando que, se o e-mail existir, as instruções foram enviadas

#### Scenario: Solicitação de recuperação para e-mail não cadastrado
- **WHEN** o usuário solicita recuperação informando um e-mail que não possui conta
- **THEN** nenhum e-mail é enviado e o sistema exibe exatamente a mesma mensagem neutra de confirmação

#### Scenario: Redefinição de senha com token válido
- **GIVEN** que o usuário acessa o link de recuperação contendo e-mail e token válidos
- **WHEN** o usuário informa uma nova senha que atende aos critérios mínimos e sua confirmação idêntica
- **THEN** a senha é atualizada de forma segura, o token deixa de ser válido e o usuário recebe confirmação com acesso à tela de entrada

#### Scenario: Redefinição de senha com token inválido ou expirado
- **WHEN** o usuário tenta redefinir a senha utilizando um token adulterado, já utilizado ou expirado
- **THEN** a redefinição é recusada e o sistema exibe mensagem amigável em português orientando a solicitar um novo link de recuperação

### Requirement: Proteção de rotas e navegação condicional responsiva
O sistema SHALL exigir autenticação nas rotas protegidas da plataforma e apresentar navegação responsiva coerente com o estado da sessão em computador, tablet e celular.

#### Scenario: Visitante acessa rota protegida
- **WHEN** um visitante não autenticado tenta acessar diretamente uma rota protegida (como a página inicial do painel ou preferências de estudo)
- **THEN** o sistema impede a visualização do conteúdo e redireciona para a tela de entrada preservando a rota solicitada como retorno local

#### Scenario: Navegação para usuário autenticado
- **GIVEN** que o usuário está autenticado
- **WHEN** qualquer tela autenticada é exibida
- **THEN** o menu de navegação apresenta o nome do usuário autenticado, link para Preferências de Estudo e ação de Sair, adaptando-se de forma responsiva em telas menores

#### Scenario: Navegação para visitante não autenticado
- **GIVEN** que o usuário não está autenticado
- **WHEN** uma tela pública de acesso é exibida
- **THEN** o layout apresenta apenas ações públicas de navegação (Entrar e Criar conta), sem exibir itens restritos da área autenticada
