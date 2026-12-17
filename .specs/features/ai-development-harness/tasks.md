# AI Development Harness Tasks

## Execution Protocol (MANDATORY -- do not skip)

Implement these tasks with the `tlc-spec-driven` skill: **activate it by name and follow its Execute flow and Critical Rules.** Do not search for skill files by filesystem path. The skill is the source of truth for the full flow (per-task cycle, sub-agent delegation, the walk, check_proofs, the Verifier and the screens sub-agent).

**If the skill cannot be activated, STOP and tell the user - do not proceed without it.**

---

**Design**: none - documentação Markdown, sem decisão arquitetural (Design pulado)
**Status**: Approved
**Approved**: 2026-12-16 - user: "Tasks aprovadas"
**Build**: `dotnet build MeetingAgent.slnx; dotnet test`

---

## Test Coverage Matrix

> Generated from codebase, project guidelines, and spec - confirm before Execute. Guidelines found: `README.md` (comandos de build e teste), `tests/MeetingAgent.Tests/MeetingAgent.Tests.csproj` (xUnit 2.9.3, `coverlet.collector` sem limiar); sem `AGENTS.md`, `CONTRIBUTING.md` nem CI de cobertura.

| Code Layer | Required Test Type | Coverage Expectation | Location Pattern | Run Command |
| ---------- | ------------------ | -------------------- | ---------------- | ----------- |
| Documentação Markdown (`CLAUDE.md`, `.claude/rules/*.md`, `.gitignore`, `.specs/**`) | none | - (a verificação é cada check de `## Checks`, uma por critério, mais o build gate) | - | build gate only |
| Código `src/**` e `tests/**` | none | Não é alterado nesta feature; os testes existentes seguem verdes | `tests/MeetingAgent.Tests/**` | `dotnet test` |

## Gate Check Commands

> Generated from codebase - confirm before Execute.

| Gate Level | When to Use | Command |
| ---------- | ----------- | ------- |
| Quick | Não usado: nenhuma tarefa altera código com teste | `dotnet test` |
| Full | Não usado | `dotnet test` |
| Build | Toda tarefa (só documentação) | `dotnet build MeetingAgent.slnx; dotnet test` |

Não há lint nem formatter configurado no repositório (nenhum `.editorconfig` de lint, script ou CI).

---

## Execution Plan

### Phase 1: Versionamento

```
T1 → T2
```

### Phase 2: Regras

```
T2 → T3 → T4 → T5 → T6 → T7 → T8
```

### Phase 3: Ponto de entrada

```
T8 → T9
```

---

## Task Breakdown

### T1: Versionar spec, prd e tasks da feature

**What**: Commitar a pasta da feature com `spec.md`, `prd.md` (cópia do PRD informado) e `tasks.md`.
**Where**: `.specs/features/ai-development-harness/`
**Depends on**: None
**Reuses**: arquivos já criados na fase de Specify
**Requirement**: HARN-12

**Done when**:

- [x] `git ls-files` lista `spec.md` e `prd.md` da feature
- [x] `prd.md` é a cópia literal do PRD informado
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(specs): adicionar spec, prd e tasks do harness de IA`

---

### T2: Liberar `.claude/rules/` no `.gitignore`

**What**: Trocar a regra `.claude/` por `.claude/*` com exceção `!.claude/rules/`, mantendo `.claude/settings.local.json` ignorado.
**Where**: `.gitignore` (modify)
**Depends on**: T1
**Reuses**: bloco atual do `.gitignore` (linha 42)
**Requirement**: HARN-04

**Done when**:

- [x] `git check-ignore` não reporta `.claude/rules/Architecture.md`
- [x] `git check-ignore` reporta `.claude/settings.local.json`
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `chore(gitignore): versionar apenas .claude/rules`

---

### T3: Criar `Architecture.md`

**What**: Documentar Onion Architecture, DDD, responsabilidades e regras dos cinco projetos, Web MVC + Razor e webhooks.
**Where**: `.claude/rules/Architecture.md`
**Depends on**: T2
**Reuses**: `prd.md` §1, §2, §4; `src/MeetingAgent.Web/Webhooks`
**Requirement**: HARN-05

**Done when**:

- [x] Uma seção por projeto (`Domain`, `Application`, `Infrastructure`, `Web`, `Tests`) com conteúdo e regras do PRD §4.1 a §4.5
- [x] Cita MVC + Razor, mesmo processo, sem microsserviços, e `MeetingAgent.Web/Webhooks`
- [x] Linka `DependencyRules.md` em vez de repetir a tabela
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar Architecture.md`

---

### T4: Criar `DependencyRules.md`

**What**: Documentar a tabela de referências permitidas igual aos csproj, o uso de Infrastructure só em `Program.cs` e as proibições.
**Where**: `.claude/rules/DependencyRules.md`
**Depends on**: T3
**Reuses**: `src/*/*.csproj`, `tests/MeetingAgent.Tests/MeetingAgent.Tests.csproj`, `prd.md` §5
**Requirement**: HARN-06

**Done when**:

- [x] Tabela: Domain nenhuma; Application → Domain; Infrastructure → Domain, Application; Web → Application, Infrastructure; Tests → Domain, Application, Infrastructure
- [x] Web usa Infrastructure só em `Program.cs`, sem exceções; casos de uso via interfaces da Application
- [x] Proíbe referência circular e exige aprovação do usuário para `ProjectReference` fora da tabela
- [x] Domain sem `ProjectReference` e sem `PackageReference`; Domain, Application e Infrastructure não dependem de Web
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar DependencyRules.md`

---

### T5: Criar `DirectoryStructure.md`

**What**: Documentar as árvores reais de Domain, Application, Infrastructure, Web e Tests, a organização dos repositórios e `.specs/features/<feature>/`.
**Where**: `.claude/rules/DirectoryStructure.md`
**Depends on**: T4
**Reuses**: árvore de `src/` e `tests/`, `prd.md` §3, §8, §9
**Requirement**: HARN-07

**Done when**:

- [x] Domain por módulo (`Auditing`, `Clients`, `Common`, `Conversations`, `Identity`, `Meetings`, `Notifications`, `Repositories`) e pastas por tipo só quando necessárias
- [x] Application por módulo com `Dtos/`; Infrastructure por responsabilidade; Web MVC; Tests espelhando módulos com `Fakes/`
- [x] Contratos em `Domain/Repositories/`, implementações no módulo da Infrastructure, sem repositórios genéricos sem necessidade
- [x] Sem pastas vazias ou genéricas; documenta `.specs/features/<feature>/` com `spec.md` e `prd.md`
- [x] Toda pasta citada existe no código
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar DirectoryStructure.md`

---

### T6: Criar `NamingConventions.md`

**What**: Documentar a tabela do PRD §7 e as linhas de nomes reais do código.
**Where**: `.claude/rules/NamingConventions.md`
**Depends on**: T5
**Reuses**: `prd.md` §7; exemplos reais (`IMeetingAppService`, `MeetingListItemDto`, `LoginViewModel`, `AgentOptions`, `_meetingRepository`)
**Requirement**: HARN-08

**Done when**:

- [x] Tabela com Classes, Interfaces, Métodos, Propriedades, Enums, Constantes, Variáveis, Parâmetros, Pastas e Projetos
- [x] Linhas para entidade, repositório, serviço, DTO, ViewModel, controller, view e partial, options, campo privado e testes (link para `TestingConventions.md`)
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar NamingConventions.md`

---

### T7: Criar `TestingConventions.md`

**What**: Documentar xUnit, fakes, SQLite em memória, nome e local dos testes, execução e cobertura.
**Where**: `.claude/rules/TestingConventions.md`
**Depends on**: T6
**Reuses**: `tests/MeetingAgent.Tests/**`, `prd.md` §4.5
**Requirement**: HARN-09

**Done when**:

- [x] xUnit 2.9.3, sem biblioteca de mock, fakes escritos à mão com prefixo `Fake`, SQLite em memória nos testes de repositório
- [x] Nome `MethodName_WhenScenario_ShouldResult` com o exemplo `ClassifyAsync_WhenMessageAgrees_ShouldReturnConfirm` e local `tests/MeetingAgent.Tests/<Module>/<Class>Tests.cs`
- [x] Testes independentes, determinísticos e sem serviços externos reais; rodar testes relacionados e `dotnet test` completo antes de concluir
- [x] Declara que não há limite numérico de cobertura e que não existem testes de endpoints ou middlewares da Web
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar TestingConventions.md`

---

### T8: Criar `DevelopmentPrinciples.md`

**What**: Documentar YAGNI, KISS, DRY, Single Responsibility, Separation of Concerns e soluções simples.
**Where**: `.claude/rules/DevelopmentPrinciples.md`
**Depends on**: T7
**Reuses**: `prd.md` §6.2, §11
**Requirement**: HARN-10

**Done when**:

- [x] Seções `YAGNI`, `KISS`, `DRY`, `Single Responsibility`, `Separation of Concerns` e `Soluções simples`
- [x] Declara que padrão, abstração, interface, camada ou biblioteca nova exige justificativa técnica
- [x] Os seis arquivos de `.claude/rules/` existem
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar DevelopmentPrinciples.md`

---

## Checks`, uma por critério, mais o build gate) | - | build gate only |
| Código `src/**` e `tests/**` | none | Não é alterado nesta feature; os testes existentes seguem verdes | `tests/MeetingAgent.Tests/**` | `dotnet test` |

## Gate Check Commands

> Generated from codebase - confirm before Execute.

| Gate Level | When to Use | Command |
| ---------- | ----------- | ------- |
| Quick | Não usado: nenhuma tarefa altera código com teste | `dotnet test` |
| Full | Não usado | `dotnet test` |
| Build | Toda tarefa (só documentação) | `dotnet build MeetingAgent.slnx; dotnet test` |

Não há lint nem formatter configurado no repositório (nenhum `.editorconfig` de lint, script ou CI).

---

## Execution Plan

### Phase 1: Versionamento

```
T1 → T2
```

### Phase 2: Regras

```
T2 → T3 → T4 → T5 → T6 → T7 → T8
```

### Phase 3: Ponto de entrada

```
T8 → T9
```

---

## Task Breakdown

### T1: Versionar spec, prd e tasks da feature

**What**: Commitar a pasta da feature com `spec.md`, `prd.md` (cópia do PRD informado) e `tasks.md`.
**Where**: `.specs/features/ai-development-harness/`
**Depends on**: None
**Reuses**: arquivos já criados na fase de Specify
**Requirement**: HARN-12

**Done when**:

- [x] `git ls-files` lista `spec.md` e `prd.md` da feature
- [x] `prd.md` é a cópia literal do PRD informado
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(specs): adicionar spec, prd e tasks do harness de IA`

---

### T2: Liberar `.claude/rules/` no `.gitignore`

**What**: Trocar a regra `.claude/` por `.claude/*` com exceção `!.claude/rules/`, mantendo `.claude/settings.local.json` ignorado.
**Where**: `.gitignore` (modify)
**Depends on**: T1
**Reuses**: bloco atual do `.gitignore` (linha 42)
**Requirement**: HARN-04

**Done when**:

- [x] `git check-ignore` não reporta `.claude/rules/Architecture.md`
- [x] `git check-ignore` reporta `.claude/settings.local.json`
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `chore(gitignore): versionar apenas .claude/rules`

---

### T3: Criar `Architecture.md`

**What**: Documentar Onion Architecture, DDD, responsabilidades e regras dos cinco projetos, Web MVC + Razor e webhooks.
**Where**: `.claude/rules/Architecture.md`
**Depends on**: T2
**Reuses**: `prd.md` §1, §2, §4; `src/MeetingAgent.Web/Webhooks`
**Requirement**: HARN-05

**Done when**:

- [x] Uma seção por projeto (`Domain`, `Application`, `Infrastructure`, `Web`, `Tests`) com conteúdo e regras do PRD §4.1 a §4.5
- [x] Cita MVC + Razor, mesmo processo, sem microsserviços, e `MeetingAgent.Web/Webhooks`
- [x] Linka `DependencyRules.md` em vez de repetir a tabela
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar Architecture.md`

---

### T4: Criar `DependencyRules.md`

**What**: Documentar a tabela de referências permitidas igual aos csproj, o uso de Infrastructure só em `Program.cs` e as proibições.
**Where**: `.claude/rules/DependencyRules.md`
**Depends on**: T3
**Reuses**: `src/*/*.csproj`, `tests/MeetingAgent.Tests/MeetingAgent.Tests.csproj`, `prd.md` §5
**Requirement**: HARN-06

**Done when**:

- [x] Tabela: Domain nenhuma; Application → Domain; Infrastructure → Domain, Application; Web → Application, Infrastructure; Tests → Domain, Application, Infrastructure
- [x] Web usa Infrastructure só em `Program.cs`, sem exceções; casos de uso via interfaces da Application
- [x] Proíbe referência circular e exige aprovação do usuário para `ProjectReference` fora da tabela
- [x] Domain sem `ProjectReference` e sem `PackageReference`; Domain, Application e Infrastructure não dependem de Web
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar DependencyRules.md`

---

### T5: Criar `DirectoryStructure.md`

**What**: Documentar as árvores reais de Domain, Application, Infrastructure, Web e Tests, a organização dos repositórios e `.specs/features/<feature>/`.
**Where**: `.claude/rules/DirectoryStructure.md`
**Depends on**: T4
**Reuses**: árvore de `src/` e `tests/`, `prd.md` §3, §8, §9
**Requirement**: HARN-07

**Done when**:

- [x] Domain por módulo (`Auditing`, `Clients`, `Common`, `Conversations`, `Identity`, `Meetings`, `Notifications`, `Repositories`) e pastas por tipo só quando necessárias
- [x] Application por módulo com `Dtos/`; Infrastructure por responsabilidade; Web MVC; Tests espelhando módulos com `Fakes/`
- [x] Contratos em `Domain/Repositories/`, implementações no módulo da Infrastructure, sem repositórios genéricos sem necessidade
- [x] Sem pastas vazias ou genéricas; documenta `.specs/features/<feature>/` com `spec.md` e `prd.md`
- [x] Toda pasta citada existe no código
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar DirectoryStructure.md`

---

### T6: Criar `NamingConventions.md`

**What**: Documentar a tabela do PRD §7 e as linhas de nomes reais do código.
**Where**: `.claude/rules/NamingConventions.md`
**Depends on**: T5
**Reuses**: `prd.md` §7; exemplos reais (`IMeetingAppService`, `MeetingListItemDto`, `LoginViewModel`, `AgentOptions`, `_meetingRepository`)
**Requirement**: HARN-08

**Done when**:

- [x] Tabela com Classes, Interfaces, Métodos, Propriedades, Enums, Constantes, Variáveis, Parâmetros, Pastas e Projetos
- [x] Linhas para entidade, repositório, serviço, DTO, ViewModel, controller, view e partial, options, campo privado e testes (link para `TestingConventions.md`)
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar NamingConventions.md`

---

### T7: Criar `TestingConventions.md`

**What**: Documentar xUnit, fakes, SQLite em memória, nome e local dos testes, execução e cobertura.
**Where**: `.claude/rules/TestingConventions.md`
**Depends on**: T6
**Reuses**: `tests/MeetingAgent.Tests/**`, `prd.md` §4.5
**Requirement**: HARN-09

**Done when**:

- [x] xUnit 2.9.3, sem biblioteca de mock, fakes escritos à mão com prefixo `Fake`, SQLite em memória nos testes de repositório
- [x] Nome `MethodName_WhenScenario_ShouldResult` com o exemplo `ClassifyAsync_WhenMessageAgrees_ShouldReturnConfirm` e local `tests/MeetingAgent.Tests/<Module>/<Class>Tests.cs`
- [x] Testes independentes, determinísticos e sem serviços externos reais; rodar testes relacionados e `dotnet test` completo antes de concluir
- [x] Declara que não há limite numérico de cobertura e que não existem testes de endpoints ou middlewares da Web
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar TestingConventions.md`

---

### T8: Criar `DevelopmentPrinciples.md`

**What**: Documentar YAGNI, KISS, DRY, Single Responsibility, Separation of Concerns e soluções simples.
**Where**: `.claude/rules/DevelopmentPrinciples.md`
**Depends on**: T7
**Reuses**: `prd.md` §6.2, §11
**Requirement**: HARN-10

**Done when**:

- [x] Seções `YAGNI`, `KISS`, `DRY`, `Single Responsibility`, `Separation of Concerns` e `Soluções simples`
- [x] Declara que padrão, abstração, interface, camada ou biblioteca nova exige justificativa técnica
- [x] Os seis arquivos de `.claude/rules/` existem
- [x] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(rules): adicionar DevelopmentPrinciples.md`

---

### T9: Criar `CLAUDE.md`

**What**: Criar o ponto de entrada com as sete seções, links para as seis regras, comandos e fluxo, em no máximo 100 linhas.
**Where**: `CLAUDE.md`
**Depends on**: T8
**Reuses**: `README.md` (comandos), `prd.md` §6.1, §9, §10
**Requirement**: HARN-01, HARN-02, HARN-03

**Done when**:

- [ ] Seções `Descrição`, `Tecnologias`, `Arquitetura`, `Estrutura`, `Regras`, `Comandos` e `Fluxo de desenvolvimento`, nessa ordem
- [ ] `Tecnologias` lista .NET 10, ASP.NET Core MVC com Razor, EF Core com SQLite e xUnit, sem FluentValidation
- [ ] `Estrutura` lista os cinco projetos em uma linha cada e linka `DirectoryStructure.md`; `Regras` linka as seis regras
- [ ] `Comandos` lista os três comandos; `Fluxo de desenvolvimento` cobre tlc-spec-driven, fluxo global, commit de `spec.md` e `prd.md`, Conventional Commits e branches
- [ ] Sem repetir conteúdo das regras; no máximo 100 linhas
- [ ] Gate check passes: `dotnet build MeetingAgent.slnx; dotnet test`

**Tests**: none
**Gate**: build
**Commit**: `docs(claude): adicionar CLAUDE.md do harness`

---

## Checks

**C1** - `.claude/rules/` contém exatamente os seis arquivos de regra (HARN-01, AC 1)
Proof: `test "$(ls .claude/rules | tr '\n' ' ')" = "Architecture.md DependencyRules.md DevelopmentPrinciples.md DirectoryStructure.md NamingConventions.md TestingConventions.md "`

**C2** - `CLAUDE.md` tem as sete seções exigidas (HARN-02, AC 2)
Proof: `test "$(grep -cE '^## (Descrição|Tecnologias|Arquitetura|Estrutura|Regras|Comandos|Fluxo de desenvolvimento)$' CLAUDE.md)" = 7`

**C3** - `Tecnologias` lista .NET 10, Razor, SQLite e xUnit e o arquivo não cita FluentValidation (HARN-02, AC 3)
Proof: `s=$(sed -n '/^## Tecnologias$/,/^## Arquitetura$/p' CLAUDE.md); echo "$s" | grep -qF '.NET 10' && echo "$s" | grep -q 'Razor' && echo "$s" | grep -q 'SQLite' && echo "$s" | grep -q 'xUnit' && ! grep -qi 'FluentValidation' CLAUDE.md`

**C4** - `Estrutura` cita os cinco projetos e linka `DirectoryStructure.md` (HARN-02, AC 4)
Proof: `s=$(sed -n '/^## Estrutura$/,/^## Regras$/p' CLAUDE.md); for p in Domain Application Infrastructure Web Tests; do echo "$s" | grep -q "MeetingAgent.$p" || exit 1; done; echo "$s" | grep -qF '.claude/rules/DirectoryStructure.md'`

**C5** - `Regras` linka cada um dos seis arquivos (HARN-02, AC 5)
Proof: `s=$(sed -n '/^## Regras$/,/^## Comandos$/p' CLAUDE.md); for f in Architecture DependencyRules DevelopmentPrinciples DirectoryStructure NamingConventions TestingConventions; do echo "$s" | grep -qF ".claude/rules/$f.md" || exit 1; done`

**C6** - `Comandos` lista build, test e run com o perfil `http` (HARN-02, AC 6)
Proof: `s=$(sed -n '/^## Comandos$/,/^## Fluxo de desenvolvimento$/p' CLAUDE.md); echo "$s" | grep -qF 'dotnet build MeetingAgent.slnx' && echo "$s" | grep -qF 'dotnet test' && echo "$s" | grep -qF 'dotnet run --project src/MeetingAgent.Web --launch-profile http'`

**C7** - O fluxo cita tlc-spec-driven, `.specs/features/<feature>/` e que o fluxo global continua valendo (HARN-03, AC 7)
Proof: `s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" | grep -qF 'tlc-spec-driven' && echo "$s" | grep -qF '.specs/features/<feature>/' && echo "$s" | grep -qi 'fluxo global'`

**C8** - O fluxo manda commitar `spec.md` e a cópia do PRD como `prd.md` (HARN-03, AC 8)
Proof: `s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" | grep -qF 'spec.md' && echo "$s" | grep -qF 'prd.md' && echo "$s" | grep -qi 'commitad'`

**C9** - O fluxo cita Conventional Commits e branches `<type>/<description>` com 4 a 5 palavras (HARN-03, AC 9)
Proof: `s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" | grep -qF 'Conventional Commits' && echo "$s" | grep -qF '<type>/<description>' && echo "$s" | grep -qF '4 a 5 palavras'`

**C10** - `CLAUDE.md` tem no máximo 100 linhas (HARN-03, AC 10)
Proof: `test "$(wc -l < CLAUDE.md)" -le 100`

**C11** - `.claude/rules/` não é ignorado e `.claude/settings.local.json` continua ignorado (HARN-04, AC 11)
Proof: `! git check-ignore -q .claude/rules/Architecture.md && git check-ignore -q .claude/settings.local.json`

**C12** - `Architecture.md` tem uma seção por projeto (HARN-05, AC 1)
Proof: `test "$(grep -cE '^## (Domain|Application|Infrastructure|Web|Tests)$' .claude/rules/Architecture.md)" = 5`

**C13** - `Architecture.md` cita Onion Architecture, DDD e regras de negócio no Domain (HARN-05, AC 2)
Proof: `f=.claude/rules/Architecture.md; grep -q 'Onion Architecture' $f && grep -q 'DDD' $f && grep -qi 'regras de negócio' $f`

**C14** - `Architecture.md` declara Web MVC + Razor, mesmo processo e sem microsserviços (HARN-05, AC 3)
Proof: `f=.claude/rules/Architecture.md; grep -q 'ASP.NET Core MVC' $f && grep -q 'Razor' $f && grep -qi 'mesmo processo' $f && grep -qi 'microsserviço' $f`

**C15** - `Architecture.md` localiza os webhooks em `MeetingAgent.Web/Webhooks` e a pasta existe (HARN-05, AC 4)
Proof: `grep -qF 'MeetingAgent.Web/Webhooks' .claude/rules/Architecture.md && test -d src/MeetingAgent.Web/Webhooks`

**C16** - A tabela de `DependencyRules.md` é igual aos `ProjectReference` dos csproj (HARN-06, AC 5)
Proof: `f=.claude/rules/DependencyRules.md; grep -qF '| Domain | nenhuma |' $f && ! grep -q ProjectReference src/MeetingAgent.Domain/*.csproj && for p in Application Infrastructure Web; do d=$(grep -ho 'MeetingAgent\.[A-Za-z]*\.csproj' src/MeetingAgent.$p/*.csproj | sed 's/MeetingAgent\.\(.*\)\.csproj/\1/' | paste -sd, - | sed 's/,/, /g'); grep -qF "| $p | $d |" $f || exit 1; done; d=$(grep -ho 'MeetingAgent\.[A-Za-z]*\.csproj' tests/MeetingAgent.Tests/*.csproj | sed 's/MeetingAgent\.\(.*\)\.csproj/\1/' | paste -sd, - | sed 's/,/, /g'); grep -qF "| Tests | $d |" $f`

**C17** - Web usa Infrastructure só em `Program.cs`, sem exceções, e acessa casos de uso por interfaces da Application (HARN-06, AC 6)
Proof: `f=.claude/rules/DependencyRules.md; grep -qF 'Program.cs' $f && grep -qi 'sem exceções' $f && grep -qi 'interfaces da Application' $f`

**C18** - `DependencyRules.md` proíbe referência circular e exige aprovação do usuário para referência fora da tabela (HARN-06, AC 7)
Proof: `f=.claude/rules/DependencyRules.md; grep -qi 'circular' $f && grep -qi 'aprovação do usuário' $f`

**C19** - `DependencyRules.md` declara Domain sem `ProjectReference` e sem `PackageReference`, e o csproj confirma (HARN-06, AC 8)
Proof: `grep -qF 'PackageReference' .claude/rules/DependencyRules.md && ! grep -q 'PackageReference' src/MeetingAgent.Domain/*.csproj`

**C20** - `DependencyRules.md` declara que Domain, Application e Infrastructure não dependem de Web, e os csproj confirmam (HARN-06, AC 9)
Proof: `grep -qF 'Domain, Application e Infrastructure não dependem de Web' .claude/rules/DependencyRules.md && ! grep -l 'MeetingAgent.Web' src/MeetingAgent.Domain/*.csproj src/MeetingAgent.Application/*.csproj src/MeetingAgent.Infrastructure/*.csproj`

**C21** - `DirectoryStructure.md` documenta os módulos do Domain, que existem como pasta, e pastas por tipo só quando necessárias (HARN-07, AC 1)
Proof: `f=.claude/rules/DirectoryStructure.md; for m in Auditing Clients Common Conversations Identity Meetings Notifications Repositories; do grep -q "$m" $f && test -d src/MeetingAgent.Domain/$m || exit 1; done; grep -qi 'somente quando necess' $f`

**C22** - `DirectoryStructure.md` documenta Application (`Dtos/`), Web MVC e Tests com `Fakes/`, e as pastas de Web existem (HARN-07, AC 2)
Proof: `f=.claude/rules/DirectoryStructure.md; for t in 'Dtos/' 'Views/Shared' 'Models' 'Filters' 'Middleware' 'Webhooks' 'wwwroot' 'Fakes/'; do grep -qF "$t" $f || exit 1; done; for d in Controllers Views/Shared Models Filters Middleware Webhooks Infrastructure wwwroot/css wwwroot/js wwwroot/img; do test -d src/MeetingAgent.Web/$d || exit 1; done; test -d src/MeetingAgent.Application/Meetings/Dtos`

**C23** - `DirectoryStructure.md` põe contratos em `Domain/Repositories/` e implementações na Infrastructure, sem repositório genérico sem necessidade (HARN-07, AC 3)
Proof: `f=.claude/rules/DirectoryStructure.md; grep -qF 'Domain/Repositories/' $f && grep -qi 'repositórios genéricos' $f && test -f src/MeetingAgent.Domain/Repositories/IMeetingRepository.cs && test -f src/MeetingAgent.Infrastructure/Meetings/MeetingRepository.cs`

**C24** - `DirectoryStructure.md` proíbe pastas vazias e documenta `.specs/features/<feature>/` com `spec.md` e `prd.md` (HARN-07, AC 4)
Proof: `f=.claude/rules/DirectoryStructure.md; grep -qi 'pastas vazias' $f && grep -qF '.specs/features/<feature>/' $f && grep -qF 'spec.md' $f && grep -qF 'prd.md' $f`

**C25** - `NamingConventions.md` traz as dez linhas da tabela do PRD §7 (HARN-08, AC 5)
Proof: `f=.claude/rules/NamingConventions.md; for e in Classes Interfaces Métodos Propriedades Enums Constantes Variáveis Parâmetros Pastas Projetos; do grep -qE "^\| $e \|" $f || exit 1; done; grep -qF 'IPascalCase' $f && grep -qF 'MeetingAgent.Nome' $f`

**C26** - `NamingConventions.md` traz as linhas de repositório, serviço, DTO, ViewModel, controller, options, campo privado e testes (HARN-08, AC 6)
Proof: `f=.claude/rules/NamingConventions.md; for t in 'I<Name>Repository' '<Name>Repository' '<Name>Service' 'I<Name>AppService' '<Name>Dto' '<Name>ViewModel' '<Name>Controller' '<Name>Options' '_camelCase' 'TestingConventions.md'; do grep -qF "$t" $f || exit 1; done; grep -qi 'entidade' $f && grep -qi 'partial' $f`

**C27** - `TestingConventions.md` declara xUnit 2.9.3 (igual ao csproj), sem biblioteca de mock, fakes `Fake` e SQLite em memória (HARN-09, AC 7)
Proof: `f=.claude/rules/TestingConventions.md; grep -qF 'xUnit 2.9.3' $f && grep -qF 'Include="xunit" Version="2.9.3"' tests/MeetingAgent.Tests/MeetingAgent.Tests.csproj && grep -qi 'sem biblioteca de mock' $f && grep -qF 'Fake' $f && grep -qi 'SQLite em memória' $f`

**C28** - `TestingConventions.md` define o nome `MethodName_WhenScenario_ShouldResult`, o exemplo real e o local (HARN-09, AC 8)
Proof: `f=.claude/rules/TestingConventions.md; grep -qF 'MethodName_WhenScenario_ShouldResult' $f && grep -qF 'ClassifyAsync_WhenMessageAgrees_ShouldReturnConfirm' $f && grep -qF 'tests/MeetingAgent.Tests/<Module>/<Class>Tests.cs' $f && grep -rqF 'ClassifyAsync_WhenMessageAgrees_ShouldReturnConfirm' tests`

**C29** - `TestingConventions.md` exige testes independentes, determinísticos e sem serviços externos reais, e `dotnet test` completo antes de concluir (HARN-09, AC 9)
Proof: `f=.claude/rules/TestingConventions.md; grep -qi 'independentes' $f && grep -qi 'determinístic' $f && grep -qi 'serviços externos reais' $f && grep -qF 'dotnet test' $f`

**C30** - `TestingConventions.md` declara a ausência de limite numérico de cobertura e de testes de endpoints/middlewares da Web, e o projeto de testes não referencia Web (HARN-09, AC 10)
Proof: `f=.claude/rules/TestingConventions.md; grep -qi 'limite numérico de cobertura' $f && grep -qi 'endpoints ou middlewares da Web' $f && ! grep -q 'MeetingAgent.Web' tests/MeetingAgent.Tests/MeetingAgent.Tests.csproj`

**C31** - `DevelopmentPrinciples.md` tem as seis seções de princípios (HARN-10, AC 11)
Proof: `test "$(grep -cE '^## (YAGNI|KISS|DRY|Single Responsibility|Separation of Concerns|Soluções simples)$' .claude/rules/DevelopmentPrinciples.md)" = 6`

**C32** - `DevelopmentPrinciples.md` exige justificativa técnica para padrão, abstração, interface, camada ou biblioteca nova (HARN-10, AC 12)
Proof: `f=.claude/rules/DevelopmentPrinciples.md; grep -qi 'justificativa técnica' $f && grep -qi 'biblioteca' $f && grep -qi 'camada' $f`

**C33** - Nome de teste, tabela de referências e árvores de pastas aparecem em um único arquivo cada (HARN-11, AC 1)
Proof: `test "$(grep -rlF 'MethodName_WhenScenario_ShouldResult' CLAUDE.md .claude/rules)" = ".claude/rules/TestingConventions.md" && test "$(grep -rlF '| Domain, Application |' CLAUDE.md .claude/rules)" = ".claude/rules/DependencyRules.md" && test "$(grep -rl '├──' CLAUDE.md .claude/rules)" = ".claude/rules/DirectoryStructure.md"`

**C34** - Os arquivos linkam o dono do conteúdo em vez de repeti-lo (HARN-11, AC 2)
Proof: `grep -qF 'DependencyRules.md' .claude/rules/Architecture.md && grep -qF 'TestingConventions.md' .claude/rules/NamingConventions.md && grep -qF 'DirectoryStructure.md' CLAUDE.md`

**C35** - A mudança toca só `CLAUDE.md`, `.gitignore`, `.claude/rules/*.md` e `.specs/**` (HARN-12, AC 3)
Proof: `test -z "$(git diff --name-only master...HEAD | grep -vE '^(CLAUDE\.md|\.gitignore|\.claude/rules/[A-Za-z]+\.md|\.specs/.*)$')"`

**C36** - `spec.md` e `prd.md` da feature estão versionados e o `prd.md` é o PRD informado (HARN-12, AC 4)
Proof: `git ls-files --error-unmatch .specs/features/ai-development-harness/spec.md .specs/features/ai-development-harness/prd.md && grep -qF '# PRD — MeetingAgent | Harness e Estrutura do Projeto' .specs/features/ai-development-harness/prd.md`

**C37** - Build e testes terminam sem erro nem falha (HARN-12, AC 5)
Proof: `dotnet build MeetingAgent.slnx && dotnet test`

---

## Handoff

The feature's live state, written as it happens - a compaction gives no warning.

**Settled mid-build:** none
**Dispatched:** batch 1 (T1-T8) returned; batch 2 (T9) worker, HEAD c60040b, sent 2026-12-16
**Walked:** não se aplica - a feature não tem tela

---

## Phase Execution Map

```
Phase 1 → Phase 2 → Phase 3

Phase 1:  T1 ------→ T2
Phase 2:  (T2) → T3 ------→ T4 ------→ T5 ------→ T6 ------→ T7 ------→ T8
Phase 3:  (T8) → T9
```

Execução sequencial: um agente trabalha uma tarefa por vez, em ordem.
