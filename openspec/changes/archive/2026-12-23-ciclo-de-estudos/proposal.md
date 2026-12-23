# Proposal

## Why

Após estruturar o concurso e o Edital Verticalizado (Módulo 2) e configurar a disponibilidade semanal de horas (Módulo 1), o estudante ainda precisa traduzir esse edital em uma rotina executável de estudo. Sem um **Ciclo de Estudos** automatizado, editável e com rotação guiada, o aluno volta a depender de planilhas manuais para distribuir o tempo entre matérias de diferentes pesos e acompanhar qual disciplina estudar em seguida.

## What Changes

- **Persistência do Ciclo de Estudos por concurso**: modelagem da configuração e da fila ordenada de blocos do ciclo vinculados ao concurso ativo (`CicloEstudo` e `BlocoCiclo`, além do controle de pausa por matéria no ciclo e ponteiro da rotação atual), garantindo isolamento por `UsuarioId` e limpeza segura ao excluir matérias ou concursos.
- **Geração automática proporcional aos pesos (RF-07)**: algoritmo determinístico que lê as matérias do concurso ativo, seus pesos/relevância (`1` a `5`) e a disponibilidade semanal configurada em `PreferenciaEstudo` (modo total semanal ou soma por dia da semana), calculando blocos em múltiplos de `15 min` com piso de `30 min` e teto de `90 min`, dividindo matérias acima de `90 min` em múltiplos blocos intercalados para evitar blocos consecutivos da mesma matéria sempre que possível.
- **Gestão e personalização do ciclo em `/ciclo` (RF-08)**:
  - Reordenação de blocos por arrastar-e-soltar com **SortableJS** encapsulado via Blazor JS Interop em `Components/Shared/` e controles acessíveis de subir/descer.
  - Ajuste manual da duração de cada bloco (múltiplos de `15 min`, entre `30 min` e `90 min`), edição do peso/relevância (`1` a `5`) da matéria sincronizada com o edital e alternância entre ativar/pausar matérias no ciclo.
  - Preservação de edições manuais: novas matérias adicionadas ao edital entram automaticamente ao final da fila sem sobrescrever a ordenação ou durações editadas, matérias pausadas permanecem na fila mas são puladas na rotação, e o recálculo completo pelos pesos só ocorre mediante ação explícita de **"Regerar ciclo"** com confirmação.
- **Rotação guiada e base da tela `/estudar` (RF-09)**:
  - Destaque do bloco atual da fila do ciclo (tanto em `/estudar` quanto com visualização clara em `/ciclo`), sugestão do próximo tópico (nó folha) do edital pertencente àquela matéria e ações para **Concluir bloco** ou **Pular bloco**, avançando circularmente para o próximo bloco de matéria ativa.
  - Estrutura visual e de serviço em `/estudar` preparada para receber, na próxima change (Módulo 4), o vínculo com materiais, o registro detalhado de sessões e o cronômetro auxiliar.
- **Navegação integrada**: inclusão dos atalhos para **Estudar** (`/estudar`) e **Ciclo** (`/ciclo`) no `NavMenu` e na tela inicial (`Home.razor`).

### Fora de Escopo

Para manter o foco estrito no Módulo 3 do MVP definido em `docs/PRD.md`, esta change **não** inclui:
- Cadastro e acompanhamento de materiais de teoria (PDFs/aulas) ou cadernos de questões (RF-10 — Módulo 4).
- Registro detalhado ou avulso de sessões de estudo (RF-11, RF-12, RF-13 — Módulo 4).
- Cronômetro auxiliar client-side em `wwwroot/js/` (RF-14 — Módulo 4).
- Histórico de registros com filtros/edição/exclusão (RF-15, RF-16 — Módulo 5).
- Painel de desempenho, contagem regressiva, sequência de dias e gráficos com Chart.js (RF-17, RF-18, RF-19 — Módulo 6).
- Funcionalidades de Versão 2/3 (revisão espaçada, projeção de fechamento do edital, modo reta final, simulados) ou recursos sociais/rankings.

## Capabilities

### New Capabilities

- `ciclo/gestao-ciclo`: Geração automática da fila ordenada de blocos de estudo proporcional aos pesos das matérias e à disponibilidade semanal, personalização contínua (reordenação via SortableJS e controles acessíveis, ajuste de duração, edição de peso, ativação/pausa de matérias), preservação de edições manuais com inclusão de novas matérias ao final da fila e ação explícita de regeração completa.
- `ciclo/rotacao-guiada`: Destaque do próximo bloco ativo do ciclo de estudos, sugestão do próximo tópico (nó folha) da matéria no edital e avanço circular da fila mediante conclusão ou pulo do bloco na experiência de Estudar (`/estudar`).

### Modified Capabilities

<!-- Nenhuma capacidade existente tem alteração de requisitos de spec nesta change. -->

## Impact

- **Banco de Dados / EF Core (`src/Nomine.Web/Data/`)**: novas entidades (`CicloEstudo`, `BlocoCiclo` e estado de pausa da matéria no ciclo), configurações Fluent API em `Data/Configurations/`, atualização de `ApplicationDbContext` e nova migration do EF Core; ajuste na limpeza transacional em `EditalVerticalizadoRepository.ExcluirMateriaAsync` e `ListarConcursosRepository.ExcluirAsync` para evitar violação de chave estrangeira em SQL Server.
- **Fatias Verticais (`src/Nomine.Web/Features/Ciclo/`)**: novas slices seguindo `Tela (.razor / .razor.cs) -> Service -> Repository -> IDbContextFactory<ApplicationDbContext>`, com registro dos serviços e repositórios no `Program.cs`.
- **Componentes e JS Interop (`src/Nomine.Web/Components/Shared/` e `wwwroot/`)**: ativo local do **SortableJS** em `wwwroot/lib/sortablejs/` (sem dependência de CDN externa), módulo JS de interop em `wwwroot/js/` e componente encapsulador Blazor em `Components/Shared/` (única biblioteca JS adicional permitida pelo `openspec/project.md` para o ciclo).
- **Navegação (`src/Nomine.Web/Components/Layout/NavMenu.razor` e `Components/Pages/Home.razor`)**: exposição dos links para `/estudar` e `/ciclo` para usuários autenticados.
