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
| C13 | greps `Onion Architecture`, `DDD`, `regras de negÃ³cio` in Architecture.md | yes |
| C14 | greps `ASP.NET Core MVC`, `Razor`, `mesmo processo`, `microsserviÃ§o` | yes |
| C15 | greps `MeetingAgent.Web/Webhooks` and `test -d` the folder | yes |
| C16 | compares each DependencyRules row text with the csproj `ProjectReference` names | yes |
| C17 | greps `Program.cs`, `sem exceÃ§Ãµes`, `interfaces da Application` | yes |
| C18 | greps `circular`, `aprovaÃ§Ã£o do usuÃ¡rio` | yes |
| C19 | greps `PackageReference` in the doc, none in the Domain csproj | yes |
| C20 | greps the exact sentence, no `MeetingAgent.Web` in the three csproj | yes |
| C21 | per Domain module: `grep -q name` anywhere in the file plus `test -d` | no - the name matches anywhere; deleting `â”œâ”€â”€ Identity/` from the Domain tree still passes (Infrastructure tree has `Identity/`), same for Auditing, Meetings, Notifications, Common |
| C22 | greps 8 substrings anywhere in the file; `test -d` on Web folders | no - `Controllers`, `Infrastructure`, `css/js/img`, `Views/<Controller>` are never grepped in the doc; deleting `â”œâ”€â”€ Controllers/` passes |
| C23 | greps `Domain/Repositories/`, `repositÃ³rios genÃ©ricos`; `test -f` both repository files | no - the statement that implementations live in the Infrastructure module is not asserted, only that the file exists |
| C24 | greps `pastas vazias`, `.specs/features/<feature>/`, `spec.md`, `prd.md` | yes |
| C25 | greps `^\| <Elemento> \|` for ten rows, `IPascalCase`, `MeetingAgent.Nome` | no - the convention column is not checked; `\| VariÃ¡veis \| PascalCase \|` passes |
| C26 | greps ten tokens plus `entidade`, `partial` | no - `<Name>Repository` is a substring of `I<Name>Repository`, so deleting the repository implementation row still passes; the view row is not asserted |
| C27 | greps `xUnit 2.9.3` in the doc and the csproj `Version="2.9.3"`, plus the other phrases | yes |
| C28 | greps the pattern, the example and the location; the example exists in `tests` | yes |
| C29 | greps `independentes`, `determinÃ­stic`, `serviÃ§os externos reais`, `dotnet test` | yes |
| C30 | greps both statements; csproj does not reference `MeetingAgent.Web` | yes |
| C31 | `grep -cE '^## (6 names)$' DevelopmentPrinciples.md` = 6 | no - a count: a duplicated heading with another missing still gives 6 |
| C32 | greps `justificativa tÃ©cnica`, `biblioteca`, `camada` | yes |
| C33 | `grep -rlF` of the test-name pattern, `\| Domain, Application \|`, `â”œâ”€â”€` each returns only the owner file | yes |
| C34 | greps the three link strings | yes |
| C35 | `git diff --name-only master...HEAD` filtered by an anchored allow-list regex | yes |
| C36 | `git ls-files --error-unmatch` on spec.md and prd.md plus the PRD title grep | yes |
| C37 | `dotnet build MeetingAgent.slnx && dotnet test` (257 pass in proofs.md) | yes |

## Findings

| Finding | Evidence | Fix | Closed |
| --- | --- | --- | --- |
/|/ /t/a/s/k/s/./m/d/ /i/s/ /c/o/r/r/u/p/t/e/d/:/ /a/ /b/l/o/c/k/ /i/s/ /s/p/l/i/c/e/d/ /i/n/ /a/n/d/ /d/u/p/l/i/c/a/t/e/d/,/ /s/o/ /t/h/e/ /f/i/l/e/ /c/a/r/r/i/e/s/ /t/w/o/ /`/#/#/ /G/a/t/e/ /C/h/e/c/k/ /C/o/m/m/a/n/d/s/`/,/ /t/w/o/ /`/#/#/ /E/x/e/c/u/t/i/o/n/ /P/l/a/n/`/,/ /t/w/o/ /`/#/#/ /T/a/s/k/ /B/r/e/a/k/d/o/w/n/`/ /a/n/d/ /a/ /h/e/a/d/i/n/g/ /`/#/#/ /C/h/e/c/k/s/`/,/ /u/m/a/ /p/o/r/ /c/r/i/t/Ã/©/r/i/o/./././`/ /t/h/a/t/ /i/s/ /n/o/t/ /a/ /h/e/a/d/i/n/g/ /|/ /`/t/a/s/k/s/./m/d/:/2/3/4/`/ /(/`/#/#/ /C/h/e/c/k/s/`/,/ /u/m/a/ /p/o/r/ /c/r/i/t/Ã/©/r/i/o/,/ /m/a/i/s/ /o/ /b/u/i/l/d/ /g/a/t/e/)/ /|/ /-/ /|/ /b/u/i/l/d/ /g/a/t/e/ /o/n/l/y/ /|/`/)/,/ /d/u/p/l/i/c/a/t/e/s/ /a/t/ /2/3/7/-/4/6/6/;/ /t/h/e/ /f/i/l/e/ /h/a/s/ /6/0/2/ /l/i/n/e/s/ /a/n/d/ /T/1/ /a/p/p/e/a/r/s/ /t/w/i/c/e/ /|/ /r/e/m/o/v/e/ /l/i/n/e/s/ /2/3/4/-/4/6/6/ /(/t/h/e/ /d/u/p/l/i/c/a/t/e/d/ /b/l/o/c/k/)/ /a/n/d/ /r/e/s/t/o/r/e/ /t/h/e/ /T/e/s/t/ /C/o/v/e/r/a/g/e/ /M/a/t/r/i/x/ /r/o/w/s/,/ /k/e/e/p/i/n/g/ /a/ /s/i/n/g/l/e/ /`/#/#/ /C/h/e/c/k/s/`/ /|/ /1/5/b/d/e/6/6/ /|/
| Count-only proofs (C2, C12, C31) accept a wrong heading set | C2 with `## Comandos` removed and `## Regras` duplicated still counts 7; same shape for C12 (5) and C31 (6) | check each heading with its own `grep -qx` | 15bde66 |
| C21 and C22 pass when the folder is missing from its own tree | C21 and C22 grep names anywhere in `DirectoryStructure.md`; `Identity` appears in the Infrastructure tree, `Controllers`, `css`, `js`, `img` are never grepped | grep each folder inside its own section, for example `sed -n '/^## Domain$/,/^## Application$/p'` | 15bde66 |
/|/ /C/2/5/ /d/o/e/s/ /n/o/t/ /h/o/l/d/ /t/h/e/ /c/o/n/v/e/n/t/i/o/n/ /v/a/l/u/e/s/ /t/h/e/ /c/r/i/t/e/r/i/o/n/ /f/i/x/e/s/ /|/ /`/N/a/m/i/n/g/C/o/n/v/e/n/t/i/o/n/s/./m/d/:/1/1/`/ /-/ /t/h/e/ /p/r/o/o/f/ /g/r/e/p/s/ /t/h/e/ /r/o/w/ /l/a/b/e/l/,/ /n/o/t/ /t/h/e/ /v/a/l/u/e/;/ /`/|/ /V/a/r/i/Ã/¡/v/e/i/s/ /|/ /P/a/s/c/a/l/C/a/s/e/ /|/`/ /p/a/s/s/e/s/ /|/ /g/r/e/p/ /e/a/c/h/ /f/u/l/l/ /r/o/w/,/ /f/o/r/ /e/x/a/m/p/l/e/ /`/|/ /V/a/r/i/Ã/¡/v/e/i/s/ /|/ /c/a/m/e/l/C/a/s/e/ /|/`/ /|/ /1/5/b/d/e/6/6/ /|/
/|/ /C/2/6/ /p/a/s/s/e/s/ /w/i/t/h/o/u/t/ /t/h/e/ /r/e/p/o/s/i/t/o/r/y/ /i/m/p/l/e/m/e/n/t/a/t/i/o/n/ /r/o/w/ /a/n/d/ /t/h/e/ /v/i/e/w/ /r/o/w/ /|/ /`/</N/a/m/e/>/R/e/p/o/s/i/t/o/r/y/`/ /i/s/ /a/ /s/u/b/s/t/r/i/n/g/ /o/f/ /`/I/</N/a/m/e/>/R/e/p/o/s/i/t/o/r/y/`/ /(/`/N/a/m/i/n/g/C/o/n/v/e/n/t/i/o/n/s/./m/d/:/2/3/-/2/4/`/)/;/ /n/o/ /t/o/k/e/n/ /a/s/s/e/r/t/s/ /`/V/i/e/w/s///</C/o/n/t/r/o/l/l/e/r/>///</A/c/t/i/o/n/>/./c/s/h/t/m/l/`/ /|/ /g/r/e/p/ /`/|/ /I/m/p/l/e/m/e/n/t/a/Ã/§/Ã/£/o/ /d/e/ /r/e/p/o/s/i/t/Ã/³/r/i/o/ /|/ /`/</N/a/m/e/>/R/e/p/o/s/i/t/o/r/y/`/`/,/ /a/n/d/ /t/h/e/ /v/i/e/w/ /r/o/w/ /|/ /1/5/b/d/e/6/6/ /|/
| C4 and C23 are looser than the criterion | C4 does not require one line per project; C23 does not assert that implementations live in the Infrastructure module folder | grep per-project bullet lines; grep the Infrastructure implementation sentence | 15bde66 |

Probes (no finding): the doc tables and trees match the real tree (`src/*`, `tests/*`, `Views/*`, `wwwroot/{css,js,img,lib}`, `Messaging/{Email,WhatsApp}`, `Persistence/{Configurations,Migrations}`, `Application/Common/{Options,Time}`, `Meetings/Dtos`, `Users/Dtos`), and the named types exist (`IClock`, `AgentOptions`, `DomainException`, `NotFoundException`, `NoShowRiskService`, `MeetingListItemDto`, `FakeClock`, `FakeMessageChannel`, `MeetingRepositoryTests`, `_meetingRepository`); `.claude/rules/sub/x.md` is not ignored and `.claude/settings.json`, `.claude/skills/*`, `.claude/worktrees/*` are ignored; the branch commits (master..HEAD, 9) carry no `Co-Authored-By` or `Generated with` trailer; `git diff --name-only master...HEAD` touches only `CLAUDE.md`, `.gitignore`, `.claude/rules/*.md` and `.specs/**`. Observation, not a finding (spec Out of Scope): `DependencyRules.md` says Web uses Infrastructure only in `Program.cs` with no exceptions, while `AccountController.cs`, `UsersController.cs`, `ForcePasswordChangeFilter.cs` and `WhatsAppWebhookController.cs` use `MeetingAgent.Infrastructure`.
