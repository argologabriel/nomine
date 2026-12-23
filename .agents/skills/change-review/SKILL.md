---
name: change-review
description: >-
  Revisa uma change do OpenSpec no projeto Nomine contra docs/PRD.md e
  openspec/project.md, tanto na fase de planejamento (proposal, specs, design e
  tasks antes do apply) quanto na fase de implementação (código, build e
  commits antes do archive). Usar quando o usuário pedir para revisar, auditar,
  validar ou checar uma change do OpenSpec antes de implementar ou arquivar.
---

# Revisão de Change do OpenSpec (Nomine)

Executa uma revisão estruturada e **somente leitura** de uma change do OpenSpec
para garantir aderência ao negócio ([docs/PRD.md](../../../docs/PRD.md)) e às
regras técnicas ([openspec/project.md](../../../openspec/project.md)).

> **Regra de segurança:** Não altere artefatos da change nem código durante a
> revisão. Apenas produza o relatório de achados e aguarde a decisão do usuário
> sobre o que ajustar.

---

## 1. Identificar a Change e o Modo de Revisão

1. Descubra a change alvo:
   - Se o usuário informou o nome da change, use `openspec/changes/<nome>/`.
   - Caso contrário, liste os diretórios em `openspec/changes/` (ignorando
     `archive/`). Se houver apenas uma change ativa, use-a; se houver várias,
     pergunte ao usuário qual revisar.
2. Determine o modo de revisão:
   - **Planejamento (pré-`apply`):** quando ainda não há implementação para a
     change ou quando o usuário pedir revisão de `proposal`, `specs`, `design`
     ou `tasks`.
   - **Implementação (pós-`apply`, pré-`archive`):** quando as tarefas já foram
     implementadas ou o usuário pedir revisão final antes de arquivar.
   - Se a change já tiver implementação parcial ou completa e o usuário não
     especificou o modo, execute **ambos** (planejamento + implementação).

---

## 2. Leitura das Fontes da Verdade

Antes de avaliar, leia obrigatoriamente:

1. [docs/PRD.md](../../../docs/PRD.md) — requisitos funcionais, não funcionais,
   glossário e fronteiras de escopo (MVP vs V2/V3 vs Fora de Escopo).
2. [openspec/project.md](../../../openspec/project.md) — stack, Vertical Slice,
   fluxo unidirecional, convenções, segurança, padrão de commits e restrições.
3. Todos os artefatos existentes em `openspec/changes/<nome>/`:
   - `proposal.md`
   - `specs/**/*.md`
   - `design.md`
   - `tasks.md`
4. Specs principais em `openspec/specs/` que serão afetadas pela change (quando
   existirem).

---

## 3. Checklist — Modo Planejamento (Pré-`apply`)

### 3.1. Coerência Interna dos Artefatos
- [ ] **Rastreabilidade:** Tudo que está em `proposal.md` aparece coberto em
      `specs/`, `design.md` e `tasks.md` — sem requisitos órfãos nem tarefas
      fora do escopo proposto.
- [ ] **Specs testáveis:** Cada requisito possui cenários claros (fluxo feliz,
      validações, casos de borda e erros) sem ambiguidade.
- [ ] **Granularidade das tarefas:** `tasks.md` está ordenado por dependência
      (modelo/migration -> repository -> service -> UI) e cada item tem critério
      verificável.

### 3.2. Aderência ao PRD e Fronteiras de Escopo
- [ ] **Sem scope creep:** A change não antecipa recursos de V2/V3 (revisão
      espaçada, simulados, catálogo compartilhado, extensão) nem itens **Fora
      de Escopo** (rankings, comparativos com comunidade, recursos sociais).
- [ ] **Regras de negócio sensíveis** (aplicar conforme o módulo tocado):
  - **Concursos / Edital:** isolamento entre múltiplos concursos via concurso
    ativo; árvore de no máximo 3 níveis (`Matéria -> Tópico -> Subtópico` via
    `TopicoPaiId`); materiais e sessões vinculados apenas a nós folha; limite
    de **10 MB** para upload de PDF com fallback manual.
  - **Ciclo de Estudos:** blocos múltiplos de 15 min entre **30 min** e
    **90 min**; intercalação evitando blocos consecutivos da mesma matéria;
    preservação de edições manuais (recálculo total apenas via "Regerar ciclo").
  - **Materiais / Sessões / Histórico:** progresso de teoria pela **maior
    página/aula final registrada** (evitando regressão/duplicação); caderno de
    questões por soma acumulada com barra visual limitada a **100%**; edição e
    exclusão recalculam automaticamente material, edital e painel.
  - **Cronômetro:** 100% client-side em JS puro próprio (`wwwroot/js/`), sem
    requisições contínuas ao servidor, preenchendo o formulário apenas ao
    finalizar/confirmar.

### 3.3. Aderência à Arquitetura (`openspec/project.md`)
- [ ] **Vertical Slice:** Arquivos previstos seguem
      `Features/{Modulo}/{Funcionalidade}/` com `.razor`, `.razor.cs`,
      `Request`, `Response`, `I*Service`/`*Service`,
      `I*Repository`/`*Repository`.
- [ ] **Fluxo unidirecional:** `Tela -> Service -> Repository -> EF Core`, sem
      repositórios genéricos (`IRepository<T>`) e sem `DbContext` em telas.
- [ ] **EF Core / Concorrência:** Repositories usam
      `IDbContextFactory<ApplicationDbContext>` com `await using` e
      `AsNoTracking()` em leituras.
- [ ] **UI e JS:** Uso exclusivo de **Bootstrap 5.3** (componentes em
      `Components/Shared/` apenas quando o Bootstrap não atender); nenhuma
      biblioteca frontend/JS externa além de **Chart.js** e **SortableJS** via
      JS Interop (e JS puro próprio para o cronômetro).
- [ ] **Contratos e Erros:** Idioma 100% em **português**; `sealed record` para
      `Response`; `DataAnnotations` em português nos `Request`; exceções
      customizadas em `Exceptions/`.
- [ ] **Segurança e Isolamento:** Telas autenticadas com `[Authorize]`; todas as
      consultas e mutações filtram e validam propriedade por `UsuarioId`.
- [ ] **Desempenho (RNF-05):** Consultas de Edital Verticalizado e Painel evitam
      N+1 e carregamento desnecessário de entidades inteiras em memória.
- [ ] **Testes:** Não exige criação de projetos/arquivos de testes unitários
      nesta fase (conforme `project.md`).

---

## 4. Checklist — Modo Implementação (Pós-`apply`, Pré-`archive`)

Além dos critérios arquiteturais e de domínio da Seção 3, valide no código real:

1. **Inspeção de diff e escopo:**
   - Execute `git status` e `git diff` (ou compare com o commit base da branch)
     para verificar todos os arquivos criados/alterados.
   - Confirme que não há alterações fora do escopo da change nem arquivos
     temporários/sensíveis (como connection strings ou segredos hardcoded).
2. **Completude de `tasks.md` e `specs/`:**
   - Confirme se todas as tarefas de `tasks.md` estão implementadas e marcadas.
   - Verifique no código cada cenário especificado em `specs/**/*.md`.
3. **Verificações estáticas rápidas no código alterado:**
   - Nenhum `@inject ApplicationDbContext` ou `@inject I*Repository` em `.razor`
     ou `.razor.cs`.
   - Nenhuma lógica de negócio ou LINQ pesada em `.razor`/`.razor.cs`.
   - Repositories usam `IDbContextFactory<ApplicationDbContext>` com
     `await using` e filtram por `UsuarioId`.
   - Telas protegidas possuem `[Authorize]`.
   - Nenhuma dependência frontend/NuGet proibida foi adicionada em
     `Nomine.Web.csproj` ou `wwwroot/`.
   - Migrations geradas (se houve alteração de entidades/configurations) estão
     coerentes com `ApplicationDbContext`.
4. **Validação de build:**
   - Se a solução em `src/` já existir, execute `dotnet build` em `src/` e
     registre o resultado (erros ou warnings relevantes).
5. **Padrão de commits:**
   - Verifique os commits da branch (ou sugira a mensagem caso ainda não haja
     commit) no formato `<tipo>(<modulo>): <descricao>` em português (ex.:
     `feat(concursos): implementar importação de edital`).

---

## 5. Formato do Relatório

Apresente o resultado de forma direta e acionável:

```markdown
## Revisão da Change: `<nome-da-change>`
**Modo:** Planejamento | Implementação | Completo
**Veredito:** Aprovado | Aprovado com ressalvas | Revisão necessária

### Críticos (bloqueadores)
- **[Arquivo/Artefato]** Descrição objetiva do problema, qual regra do PRD ou
  `project.md` foi violada e como corrigir.

### Importantes (recomenda-se corrigir antes de avançar)
- **[Arquivo/Artefato]** Descrição e sugestão objetiva.

### Sugestões (opcionais)
- **[Arquivo/Artefato]** Melhoria pontual de clareza, manutenção ou UX.

### Verificações executadas
- Build (`dotnet build`): Passou / Falhou / N/A (pré-implementação)
- Tarefas (`tasks.md`): X/Y concluídas (ou N/A)
- Commits: Conforme padrão / Sugestão: `<tipo>(<modulo>): <descricao>`

### Próximo passo recomendado
- (Ex.: ajustar artefatos com `openspec-update-change`, seguir para
  `openspec-apply-change`, corrigir achados críticos no código, ou avançar para
  `openspec-archive-change`.)
```

Se não houver achados em alguma categoria de severidade, escreva `Nenhum.` para
deixar explícito que o critério foi verificado.
