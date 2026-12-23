# Documento de Requisitos do Produto (PRD): Nomine

## 1. Visão Geral e Proposta de Valor

O **Nomine** é uma plataforma focada no planejamento, registro detalhado e acompanhamento da evolução individual de estudantes para concursos públicos. O objetivo é eliminar o atrito entre o planejamento (edital) e a execução diária (teoria e questões), oferecendo clareza sobre o ritmo real de estudo e os pontos de melhoria — sem comparações externas ou recursos sociais.

* **Problema:** Estudantes perdem tempo montando planilhas manuais para verticalizar editais, esquecem em qual página de um PDF pararam, não conseguem acompanhar o andamento parcial de cadernos de questões e não sabem se o ritmo atual é suficiente até a data da prova.
* **Solução:** Um ambiente único onde o usuário envia o edital, recebe uma estrutura verticalizada e um ciclo de estudos adaptado às suas horas disponíveis, registra o avanço exato por material (páginas lidas ou questões feitas/acertadas) e acompanha sua evolução em métricas individuais.

---

## 2. Escopo e Fronteiras do Produto

### No Escopo (Primeira Versão — MVP)

* Gestão de conta e perfil do estudante.
* Criação e gestão de múltiplos concursos independentes (manual ou via **importação inteligente de edital (IA)**), com seleção de concurso ativo.
* **Edital Verticalizado** interativo (árvore de matérias e tópicos com métricas consolidadas).
* **Ciclo de Estudos** gerado automaticamente pela disponibilidade semanal e totalmente editável.
* **Registro Detalhado de Estudos:** acompanhamento contínuo de materiais de teoria (PDFs/aulas por página) e cadernos de questões (parciais ou completos, com meta e acertos), acompanhado de cronômetro auxiliar.
* **Histórico de Registros** com filtros, busca, edição e exclusão.
* **Painel de Desempenho Individual** com indicadores, gráficos de evolução e taxa de acerto frente a uma meta configurável.

### Evolução Futura (Versões 2 e 3 — Referência de Negócio)

Funcionalidades previstas para etapas posteriores:

* **Versão 2 (Retenção e Inteligência):** Revisão espaçada automática (24h, 7 dias e 30 dias); projeção de fechamento do edital baseada no ritmo real; diário de erros e anotações rápidas por tópico; registro de simulados completos; Modo Reta Final; reaproveitamento e cruzamento de histórico entre diferentes concursos/editais.
* **Versão 3 (Ecossistema e Produtividade):** Compartilhamento e catálogo de editais verticalizados prontos; extensão de navegador para captura automática de questões de plataformas externas.

### Fora de Escopo (Não será implementado)

* Comparativos de desempenho com a comunidade ou com outros candidatos do mesmo concurso.
* Rankings públicos, quadros de classificação ou murais sociais.

---

## 3. Requisitos Funcionais (Primeira Versão)

### Módulo 1: Autenticação e Conta

* **RF-01 (Acesso):** O sistema deve permitir cadastro, entrada (login), saída e recuperação de senha do usuário.
* **RF-02 (Preferências de Estudo):** O usuário deve poder configurar sua meta padrão de taxa de acerto (ex.: 75%) e sua disponibilidade de horas semanais (por dia da semana ou total semanal).

### Módulo 2: Concursos e Edital Verticalizado

* **RF-03 (Criação e Gestão de Múltiplos Concursos):** O usuário deve poder criar e manter múltiplos concursos independentes (dados isolados entre si), informando nome, cargo/órgão, banca (opcional), data da prova (opcional) e cadastrando matérias e tópicos manualmente, além de alternar qual é o **concurso ativo** que define o escopo do Ciclo, Sessões, Histórico e Painel.
* **RF-04 (Importação de Edital via IA):** O usuário deve poder enviar um arquivo PDF ou colar o texto do conteúdo programático de um edital. O sistema deve extrair e estruturar automaticamente as matérias, siglas sugeridas, tópicos, subtópicos e pesos (quando presentes).
* **RF-05 (Revisão Pré-Criação):** Antes de salvar o edital extraído pela IA, o sistema deve exibir uma tela de revisão para o usuário corrigir, mesclar, remover ou adicionar matérias e tópicos.
* **RF-06 (Gestão do Edital Verticalizado):** Na tela inicial do concurso ativo, o sistema deve exibir o edital em formato de árvore expansível de até 3 níveis (**Matéria → Tópico → Subtópico**), mostrando em cada nível: tempo total estudado, total de questões feitas, taxa de acerto (%) e percentual de conclusão dos materiais vinculados. Tópicos com subtópicos agregam automaticamente as métricas dos filhos, e a matéria agrega o total de seus tópicos. O usuário pode buscar por matéria, tópico ou subtópico e editar a árvore a qualquer momento.

### Módulo 3: Ciclo de Estudos

* **RF-07 (Geração Automática do Ciclo):** Com base nas matérias do edital, seus pesos/relevância (1 a 5) e a disponibilidade semanal do usuário, o sistema deve gerar uma fila ordenada de blocos de estudo proporcionais aos pesos, arredondados em múltiplos de 15 minutos, com piso de **30 min** e teto de **90 min** por bloco (ex.: Português — 60 min, Banco de Dados — 90 min). Matérias cuja carga semanal exceda 90 min devem ser divididas em múltiplos blocos intercalados na fila, evitando blocos consecutivos da mesma matéria sempre que possível.
* **RF-08 (Personalização do Ciclo):** O usuário deve poder reordenar matérias (arrastar e soltar e controles acessíveis de subir/descer), ajustar a duração de cada bloco, alterar o nível de relevância e ativar ou pausar matérias no ciclo. Edições manuais devem ser preservadas: novas matérias entram ao final da fila, matérias pausadas são apenas puladas na rotação, e o recálculo completo pelos pesos só ocorre mediante ação explícita de **"Regerar ciclo"**.
* **RF-09 (Rotação Guiada):** A tela de Estudar deve destacar a próxima matéria/bloco do ciclo, sugerir o próximo tópico ou material pendente e permitir avançar para o próximo item da fila ao concluir ou pular o bloco.

### Módulo 4: Materiais e Registro Detalhado de Estudos

* **RF-10 (Vínculo de Materiais ao Tópico/Subtópico):** Dentro de cada nó folha do edital (subtópico ou tópico sem subtópicos), o usuário pode cadastrar itens rastreáveis de dois tipos:
* **Material de Teoria (PDF / Aula):** Nome (ex.: *PDF 03 - Crase*), total de páginas (ou aulas) e página/aula atual.
* **Caderno de Questões:** Nome (ex.: *Caderno - Árvores Binárias*), total de questões propostas (meta, ex.: 30) e endereço externo opcional.


* **RF-11 (Registro de Avanço em Teoria):** Ao registrar um estudo de teoria vinculado a um PDF/aula, o usuário informa a página/aula inicial (pré-preenchida com a última alcançada) e a página/aula final alcançada, além do tempo gasto. O progresso do material é calculado pela **maior página/aula final registrada** entre todas as sessões ativas daquele material (ou `0` se não houver sessões), evitando regressão ou duplicação em releituras (ex.: 32 de 60 páginas — 53%).
* **RF-12 (Registro Parcial ou Total de Caderno de Questões):** Ao registrar questões vinculadas a um caderno, o usuário informa quantas questões resolveu na sessão e quantas acertou (ex.: 15 feitas, 10 acertos). O sistema acumula a soma de questões feitas e acertadas das sessões vinculadas (ex.: 15 de 30 concluídas, 66,7% de acerto) e consolida os números no subtópico/tópico e na matéria. Caso o total feito ultrapasse a meta proposta, o sistema exibe o total real realizado (ex.: 35 de 30) e limita o indicador visual de conclusão a **100%**.
* **RF-13 (Registro Rápido / Avulso):** O usuário também deve poder registrar um estudo diretamente por Matéria + Tópico/Subtópico (nó folha) + Tipo de Atividade (Teoria, Questões, Revisão, Lei Seca) sem obrigatoriedade de cadastrar previamente um material específico.
* **RF-14 (Cronômetro Auxiliar):** A tela de estudo deve oferecer um cronômetro (Iniciar, Pausar, Reiniciar) com a meta do bloco atual, executado localmente no navegador sem requisições contínuas durante a contagem. Somente ao finalizar e confirmar o término da contagem o tempo cronometrado preenche o formulário de registro, mantendo sempre a autonomia do usuário para editar ou informar o tempo manualmente antes de salvar.

### Módulo 5: Histórico e Auditoria (Registros)

* **RF-15 (Listagem e Filtros):** O usuário deve visualizar todo o histórico de sessões registradas no concurso ativo, podendo filtrar por matéria, tipo de atividade, intervalo de datas, ordenação e busca textual (por tópico ou nome do material/PDF).
* **RF-16 (Edição e Exclusão Consistente):** O usuário pode editar ou excluir qualquer registro passado. Qualquer alteração deve recalcular automaticamente o progresso do material vinculado (recalculando a maior página/aula final em teoria ou a soma de questões feitas/acertadas no caderno a partir das sessões remanescentes), o resumo hierárquico do edital e os gráficos do painel.

### Módulo 6: Painel Inicial e Desempenho Individual

* **RF-17 (Resumo Inicial):** Exibir cartões de acesso rápido no topo: contagem regressiva para a prova, horas estudadas na semana atual, taxa de acerto geral e sequência de dias consecutivos estudados.
* **RF-18 (Métricas de Desempenho por Período):** Na tela de Desempenho, permitir alternar o recorte temporal (**Hoje**, **7 dias**, **30 dias**, **Todo o período**) exibindo:
* Indicadores principais: Questões feitas, Taxa de acerto, Tempo de estudo e Ritmo médio (questões/dia ou horas/dia), com variação comparada ao período anterior do próprio usuário.


* **RF-19 (Gráficos Analíticos):**
* **Volume diário:** Questões resolvidas e/ou tempo estudado por dia no período.
* **Acerto por matéria:** Gráfico comparando o percentual de acerto de cada disciplina com a meta definida pelo usuário.
* **Evolução do acerto:** Linha do tempo da taxa de acerto com linha pontilhada indicando a meta (ex.: 75%).



---

## 4. Glossário de Conceitos

* **Concurso:** Plano de estudo independente do estudante, contendo suas matérias, banca (opcional) e data da prova. O estudante pode manter vários concursos e alternar qual é o **concurso ativo** no momento.
* **Edital Verticalizado:** Estrutura hierárquica de até 3 níveis (**Matéria → Tópico → Subtópico**) que organiza o conteúdo programático do concurso, vinculando materiais e sessões aos nós folha e consolidando o progresso de estudo em cada nível.
* **Ciclo de Estudos:** Fila rotativa e ordenada de blocos de matérias com tempo planejado, montada de acordo com a disponibilidade semanal e a relevância de cada disciplina.
* **Material de Estudo:** Item rastreável vinculado a um tópico do edital — pode ser um material de teoria (PDF ou conjunto de aulas com total de páginas/aulas) ou um caderno de questões (com uma meta definida de questões).
* **Sessão de Estudo:** Registro de uma atividade realizada pelo estudante em uma data, contabilizando tempo dedicado, avanço de páginas/aulas ou quantidade de questões resolvidas e acertadas.
* **Meta de Acerto:** Percentual mínimo de acertos definido pelo estudante como referência de desempenho competitivo nos gráficos e indicadores.

---

## 5. Requisitos Não Funcionais

* **RNF-01 (Baixo Atrito):** O registro de uma sessão de estudo deve ser concluído em no máximo 3 interações após selecionar a atividade.
* **RNF-02 (Responsividade):** A interface deve funcionar bem em computador (tela principal de estudo) e em tablet ou celular (para registro rápido de sessões).
* **RNF-03 (Resiliência na Extração via IA):** O processamento de PDFs de editais deve exibir retorno visual claro de carregamento, respeitar o limite máximo de **10 MB** por arquivo e tratar erros de forma amigável, permitindo continuar manualmente caso a extração falhe.
* **RNF-04 (Isolamento e Segurança):** Todos os dados de concursos, materiais e sessões devem ser estritamente isolados por usuário, com validação de propriedade em todas as operações.
* **RNF-05 (Desempenho de Leitura):** O carregamento do Edital Verticalizado e dos gráficos do Painel de Desempenho deve responder em menos de 500ms para históricos de até 5.000 sessões por usuário.

---

## 6. Critérios de Sucesso da Primeira Versão

1. Um usuário consegue enviar um edital real em PDF, revisar as matérias extraídas e ter seu ciclo de estudos pronto em menos de 3 minutos.
2. O usuário consegue interromper a leitura de um PDF na página 24 ou um caderno na questão 15 de 30 e, no dia seguinte, retomar exatamente de onde parou sem consultar anotações externas.
3. Editar ou excluir um registro antigo reflete imediatamente nos totais do Edital Verticalizado e nos gráficos de Desempenho sem inconsistência numérica.