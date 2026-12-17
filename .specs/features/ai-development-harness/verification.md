# ai-development-harness verification

**Verdict**: FAIL
**Proofs**: `proofs.md` at 21536da
**Verifier**: independent sub-agent (author != verifier)

## Checks

| Check | Test | Holds |
| --- | --- | --- |
| C1 | `ls .claude/rules` equals the six names | yes |
| C2 | `grep -cE '^## (7 names)$' CLAUDE.md` = 7 | no - a count: dropping `## Comandos` and repeating `## Regras` still gives 7 |
| C3 | Tecnologias section greps `.NET 10`, `Razor`, `SQLite`, `xUnit`; no FluentValidation in file | yes |
| C4 | Estrutura section greps `MeetingAgent.<P>` x5 plus the DirectoryStructure link | no - does not check one line each; all five on one line passes |
| C5 | Regras section greps the six `.claude/rules/<f>.md` links | yes |
| C6 | Comandos section greps the three commands | yes |
| C7 | Fluxo section greps `tlc-spec-driven`, `.specs/features/<feature>/`, `fluxo global` | yes |
| C8 | Fluxo section greps `spec.md`, `prd.md`, `commitad` | yes |
| C9 | Fluxo section greps `Conventional Commits`, `<type>/<description>`, `4 a 5 palavras` | yes |
| C10 | `wc -l < CLAUDE.md` <= 100 (63) | yes |
| C11 | `git check-ignore` on `rules/Architecture.md` (not ignored) and `settings.local.json` (ignored) | yes |
| C12 | `grep -cE '^## (5 names)$' Architecture.md` = 5 | no - a count: a duplicated `## Web` with `## Tests` missing still gives 5 |
| C13 | greps `Onion Architecture`, `DDD`, `regras de negócio` in Architecture.md | yes |
| C14 | greps `ASP.NET Core MVC`, `Razor`, `mesmo processo`, `microsserviço` | yes |
| C15 | greps `MeetingAgent.Web/Webhooks` and `test -d` the folder | yes |
| C16 | compares each DependencyRules row text with the csproj `ProjectReference` names | yes |
| C17 | greps `Program.cs`, `sem exceções`, `interfaces da Application` | yes |
| C18 | greps `circular`, `aprovação do usuário` | yes |
| C19 | greps `PackageReference` in the doc, none in the Domain csproj | yes |
| C20 | greps the exact sentence, no `MeetingAgent.Web` in the three csproj | yes |
| C21 | per Domain module: `grep -q name` anywhere in the file plus `test -d` | no - the name matches anywhere; deleting `├── Identity/` from the Domain tree still passes (Infrastructure tree has `Identity/`), same for Auditing, Meetings, Notifications, Common |
| C22 | greps 8 substrings anywhere in the file; `test -d` on Web folders | no - `Controllers`, `Infrastructure`, `css/js/img`, `Views/<Controller>` are never grepped in the doc; deleting `├── Controllers/` passes |
| C23 | greps `Domain/Repositories/`, `repositórios genéricos`; `test -f` both repository files | no - the statement that implementations live in the Infrastructure module is not asserted, only that the file exists |
| C24 | greps `pastas vazias`, `.specs/features/<feature>/`, `spec.md`, `prd.md` | yes |
| C25 | greps `^\| <Elemento> \|` for ten rows, `IPascalCase`, `MeetingAgent.Nome` | no - the convention column is not checked; `\| Variáveis \| PascalCase \|` passes |
| C26 | greps ten tokens plus `entidade`, `partial` | no - `<Name>Repository` is a substring of `I<Name>Repository`, so deleting the repository implementation row still passes; the view row is not asserted |
| C27 | greps `xUnit 2.9.3` in the doc and the csproj `Version="2.9.3"`, plus the other phrases | yes |
| C28 | greps the pattern, the example and the location; the example exists in `tests` | yes |
| C29 | greps `independentes`, `determinístic`, `serviços externos reais`, `dotnet test` | yes |
| C30 | greps both statements; csproj does not reference `MeetingAgent.Web` | yes |
| C31 | `grep -cE '^## (6 names)$' DevelopmentPrinciples.md` = 6 | no - a count: a duplicated heading with another missing still gives 6 |
| C32 | greps `justificativa técnica`, `biblioteca`, `camada` | yes |
| C33 | `grep -rlF` of the test-name pattern, `\| Domain, Application \|`, `├──` each returns only the owner file | yes |
| C34 | greps the three link strings | yes |
| C35 | `git diff --name-only master...HEAD` filtered by an anchored allow-list regex | yes |
| C36 | `git ls-files --error-unmatch` on spec.md and prd.md plus the PRD title grep | yes |
| C37 | `dotnet build MeetingAgent.slnx && dotnet test` (257 pass in proofs.md) | yes |

## Findings

| Finding | Evidence | Fix | Closed |
| --- | --- | --- | --- |
| tasks.md is corrupted: a block is spliced in and duplicated, so the file carries two `## Gate Check Commands`, two `## Execution Plan`, two `## Task Breakdown` and a heading `## Checks`, uma por critério...` that is not a heading | `tasks.md:234` (`## Checks`, uma por critério, mais o build gate) \| - \| build gate only \|`), duplicates at 237-466; the file has 602 lines and T1 appears twice | remove lines 234-466 (the duplicated block) and restore the Test Coverage Matrix rows, keeping a single `## Checks` | 15bde66 |
| Count-only proofs (C2, C12, C31) accept a wrong heading set | C2 with `## Comandos` removed and `## Regras` duplicated still counts 7; same shape for C12 (5) and C31 (6) | check each heading with its own `grep -qx` | 15bde66 |
| C21 and C22 pass when the folder is missing from its own tree | C21 and C22 grep names anywhere in `DirectoryStructure.md`; `Identity` appears in the Infrastructure tree, `Controllers`, `css`, `js`, `img` are never grepped | grep each folder inside its own section, for example `sed -n '/^## Domain$/,/^## Application$/p'` | 15bde66 |
| C25 does not hold the convention values the criterion fixes | `NamingConventions.md:11` - the proof greps the row label, not the value; `\| Variáveis \| PascalCase \|` passes | grep each full row, for example `\| Variáveis \| camelCase \|` | 15bde66 |
| C26 passes without the repository implementation row and the view row | `<Name>Repository` is a substring of `I<Name>Repository` (`NamingConventions.md:23-24`); no token asserts `Views/<Controller>/<Action>.cshtml` | grep `\| Implementação de repositório \| \`<Name>Repository\``, and the view row | 15bde66 |
| C4 and C23 are looser than the criterion | C4 does not require one line per project; C23 does not assert that implementations live in the Infrastructure module folder | grep per-project bullet lines; grep the Infrastructure implementation sentence | 15bde66 |

Probes (no finding): the doc tables and trees match the real tree (`src/*`, `tests/*`, `Views/*`, `wwwroot/{css,js,img,lib}`, `Messaging/{Email,WhatsApp}`, `Persistence/{Configurations,Migrations}`, `Application/Common/{Options,Time}`, `Meetings/Dtos`, `Users/Dtos`), and the named types exist (`IClock`, `AgentOptions`, `DomainException`, `NotFoundException`, `NoShowRiskService`, `MeetingListItemDto`, `FakeClock`, `FakeMessageChannel`, `MeetingRepositoryTests`, `_meetingRepository`); `.claude/rules/sub/x.md` is not ignored and `.claude/settings.json`, `.claude/skills/*`, `.claude/worktrees/*` are ignored; the branch commits (master..HEAD, 9) carry no `Co-Authored-By` or `Generated with` trailer; `git diff --name-only master...HEAD` touches only `CLAUDE.md`, `.gitignore`, `.claude/rules/*.md` and `.specs/**`. Observation, not a finding (spec Out of Scope): `DependencyRules.md` says Web uses Infrastructure only in `Program.cs` with no exceptions, while `AccountController.cs`, `UsersController.cs`, `ForcePasswordChangeFilter.cs` and `WhatsAppWebhookController.cs` use `MeetingAgent.Infrastructure`.
