# ai-development-harness proofs

**HEAD**: 15bde66
**Tree**: clean
**Shell**: C:/Program Files/Git\bin\bash.exe
**Result**: 39 pass, 0 fail

| Check | Proof | Result |
| --- | --- | --- |
| C1 | `test "$(ls .claude/rules / tr '\n' ' ')" = "Architecture.md DependencyRules.md DevelopmentPrinciples.md Direct` | pass |
| C2 | `test "$(grep -E '^## (Descrição/Tecnologias/Arquitetura/Estrutura/Regras/Comandos/Fluxo de desenvolvimento)$' ` | pass |
| C3 | `s=$(sed -n '/^## Tecnologias$/,/^## Arquitetura$/p' CLAUDE.md); echo "$s" / grep -qF '.NET 10' && echo "$s" / ` | pass |
| C4 | `s=$(sed -n '/^## Estrutura$/,/^## Regras$/p' CLAUDE.md); for p in src/MeetingAgent.Domain src/MeetingAgent.App` | pass |
| C5 | `s=$(sed -n '/^## Regras$/,/^## Comandos$/p' CLAUDE.md); for f in Architecture DependencyRules DevelopmentPrinc` | pass |
| C6 | `s=$(sed -n '/^## Comandos$/,/^## Fluxo de desenvolvimento$/p' CLAUDE.md); echo "$s" / grep -qF 'dotnet build M` | pass |
| C7 | `s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" / grep -qF 'tlc-spec-driven' && echo "$s` | pass |
| C8 | `s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" / grep -qF 'spec.md' && echo "$s" / grep` | pass |
| C9 | `s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" / grep -qF 'Conventional Commits' && ech` | pass |
| C10 | `test "$(wc -l < CLAUDE.md)" -le 100` | pass |
| C11 | `! git check-ignore -q .claude/rules/Architecture.md && git check-ignore -q .claude/settings.local.json` | pass |
| C12 | `test "$(grep -E '^## (Domain/Application/Infrastructure/Web/Tests)$' .claude/rules/Architecture.md / sort -u /` | pass |
| C13 | `f=.claude/rules/Architecture.md; grep -q 'Onion Architecture' $f && grep -q 'DDD' $f && grep -qi 'regras de ne` | pass |
| C14 | `f=.claude/rules/Architecture.md; grep -q 'ASP.NET Core MVC' $f && grep -q 'Razor' $f && grep -qi 'mesmo proces` | pass |
| C15 | `grep -qF 'MeetingAgent.Web/Webhooks' .claude/rules/Architecture.md && test -d src/MeetingAgent.Web/Webhooks` | pass |
| C16 | `f=.claude/rules/DependencyRules.md; grep -qF '/ Domain / nenhuma /' $f && ! grep -q ProjectReference src/Meeti` | pass |
| C17 | `f=.claude/rules/DependencyRules.md; grep -qF 'Program.cs' $f && grep -qi 'sem exceções' $f && grep -qi 'interf` | pass |
| C18 | `f=.claude/rules/DependencyRules.md; grep -qi 'circular' $f && grep -qi 'aprovação do usuário' $f` | pass |
| C19 | `grep -qF 'PackageReference' .claude/rules/DependencyRules.md && ! grep -q 'PackageReference' src/MeetingAgent.` | pass |
| C20 | `grep -qF 'Domain, Application e Infrastructure não dependem de Web' .claude/rules/DependencyRules.md && ! grep` | pass |
| C21 | `f=.claude/rules/DirectoryStructure.md; s=$(sed -n '/^## Domain$/,/^## Application$/p' $f); for m in Auditing C` | pass |
| C22 | `f=.claude/rules/DirectoryStructure.md; a=$(sed -n '/^## Application$/,/^## Infrastructure$/p' $f); w=$(sed -n ` | pass |
| C23 | `f=.claude/rules/DirectoryStructure.md; grep -qF 'Domain/Repositories/' $f && grep -qi 'repositórios genéricos'` | pass |
| C24 | `f=.claude/rules/DirectoryStructure.md; grep -qi 'pastas vazias' $f && grep -qF '.specs/features/<feature>/' $f` | pass |
| C25 | `f=.claude/rules/NamingConventions.md; for r in 'Classes / PascalCase' 'Interfaces / IPascalCase' 'Métodos / Pa` | pass |
| C26 | `f=.claude/rules/NamingConventions.md; for t in '^\/ Contrato de repositório \/ .I<Name>Repository. \/' '^\/ Im` | pass |
| C27 | `f=.claude/rules/TestingConventions.md; grep -qF 'xUnit 2.9.3' $f && grep -qF 'Include="xunit" Version="2.9.3"'` | pass |
| C28 | `f=.claude/rules/TestingConventions.md; grep -qF 'MethodName_WhenScenario_ShouldResult' $f && grep -qF 'Classif` | pass |
| C29 | `f=.claude/rules/TestingConventions.md; grep -qi 'independentes' $f && grep -qi 'determinístic' $f && grep -qi ` | pass |
| C30 | `f=.claude/rules/TestingConventions.md; grep -qi 'limite numérico de cobertura' $f && grep -qi 'endpoints ou mi` | pass |
| C31 | `test "$(grep -E '^## (YAGNI/KISS/DRY/Single Responsibility/Separation of Concerns/Soluções simples)$' .claude/` | pass |
| C32 | `f=.claude/rules/DevelopmentPrinciples.md; grep -qi 'justificativa técnica' $f && grep -qi 'biblioteca' $f && g` | pass |
| C33 | `test "$(grep -rlF 'MethodName_WhenScenario_ShouldResult' CLAUDE.md .claude/rules)" = ".claude/rules/TestingCon` | pass |
| C34 | `grep -qF 'DependencyRules.md' .claude/rules/Architecture.md && grep -qF 'TestingConventions.md' .claude/rules/` | pass |
| C35 | `test -z "$(git diff --name-only master...HEAD / grep -vE '^(CLAUDE\.md/\.gitignore/\.claude/rules/[A-Za-z]+\.m` | pass |
| C36 | `git ls-files --error-unmatch .specs/features/ai-development-harness/spec.md .specs/features/ai-development-har` | pass |
| C37 | `dotnet build MeetingAgent.slnx && dotnet test` | pass |
| Build | `dotnet build MeetingAgent.slnx` | pass |
| Build | `dotnet test` | pass |

## Output

`test "$(ls .claude/rules / tr '\n' ' ')" = "Architecture.md DependencyRules.md DevelopmentPrinciples.md Direct` - exit 0

```
(no output)
```

`test "$(grep -E '^## (Descrição/Tecnologias/Arquitetura/Estrutura/Regras/Comandos/Fluxo de desenvolvimento)$' ` - exit 0

```
(no output)
```

`s=$(sed -n '/^## Tecnologias$/,/^## Arquitetura$/p' CLAUDE.md); echo "$s" / grep -qF '.NET 10' && echo "$s" / ` - exit 0

```
(no output)
```

`s=$(sed -n '/^## Estrutura$/,/^## Regras$/p' CLAUDE.md); for p in src/MeetingAgent.Domain src/MeetingAgent.App` - exit 0

```
(no output)
```

`s=$(sed -n '/^## Regras$/,/^## Comandos$/p' CLAUDE.md); for f in Architecture DependencyRules DevelopmentPrinc` - exit 0

```
(no output)
```

`s=$(sed -n '/^## Comandos$/,/^## Fluxo de desenvolvimento$/p' CLAUDE.md); echo "$s" / grep -qF 'dotnet build M` - exit 0

```
(no output)
```

`s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" / grep -qF 'tlc-spec-driven' && echo "$s` - exit 0

```
(no output)
```

`s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" / grep -qF 'spec.md' && echo "$s" / grep` - exit 0

```
(no output)
```

`s=$(sed -n '/^## Fluxo de desenvolvimento$/,$p' CLAUDE.md); echo "$s" / grep -qF 'Conventional Commits' && ech` - exit 0

```
(no output)
```

`test "$(wc -l < CLAUDE.md)" -le 100` - exit 0

```
(no output)
```

`! git check-ignore -q .claude/rules/Architecture.md && git check-ignore -q .claude/settings.local.json` - exit 0

```
(no output)
```

`test "$(grep -E '^## (Domain/Application/Infrastructure/Web/Tests)$' .claude/rules/Architecture.md / sort -u /` - exit 0

```
(no output)
```

`f=.claude/rules/Architecture.md; grep -q 'Onion Architecture' $f && grep -q 'DDD' $f && grep -qi 'regras de ne` - exit 0

```
(no output)
```

`f=.claude/rules/Architecture.md; grep -q 'ASP.NET Core MVC' $f && grep -q 'Razor' $f && grep -qi 'mesmo proces` - exit 0

```
(no output)
```

`grep -qF 'MeetingAgent.Web/Webhooks' .claude/rules/Architecture.md && test -d src/MeetingAgent.Web/Webhooks` - exit 0

```
(no output)
```

`f=.claude/rules/DependencyRules.md; grep -qF '/ Domain / nenhuma /' $f && ! grep -q ProjectReference src/Meeti` - exit 0

```
(no output)
```

`f=.claude/rules/DependencyRules.md; grep -qF 'Program.cs' $f && grep -qi 'sem exceções' $f && grep -qi 'interf` - exit 0

```
(no output)
```

`f=.claude/rules/DependencyRules.md; grep -qi 'circular' $f && grep -qi 'aprovação do usuário' $f` - exit 0

```
(no output)
```

`grep -qF 'PackageReference' .claude/rules/DependencyRules.md && ! grep -q 'PackageReference' src/MeetingAgent.` - exit 0

```
(no output)
```

`grep -qF 'Domain, Application e Infrastructure não dependem de Web' .claude/rules/DependencyRules.md && ! grep` - exit 0

```
(no output)
```

`f=.claude/rules/DirectoryStructure.md; s=$(sed -n '/^## Domain$/,/^## Application$/p' $f); for m in Auditing C` - exit 0

```
(no output)
```

`f=.claude/rules/DirectoryStructure.md; a=$(sed -n '/^## Application$/,/^## Infrastructure$/p' $f); w=$(sed -n ` - exit 0

```
(no output)
```

`f=.claude/rules/DirectoryStructure.md; grep -qF 'Domain/Repositories/' $f && grep -qi 'repositórios genéricos'` - exit 0

```
(no output)
```

`f=.claude/rules/DirectoryStructure.md; grep -qi 'pastas vazias' $f && grep -qF '.specs/features/<feature>/' $f` - exit 0

```
(no output)
```

`f=.claude/rules/NamingConventions.md; for r in 'Classes / PascalCase' 'Interfaces / IPascalCase' 'Métodos / Pa` - exit 0

```
(no output)
```

`f=.claude/rules/NamingConventions.md; for t in '^\/ Contrato de repositório \/ .I<Name>Repository. \/' '^\/ Im` - exit 0

```
(no output)
```

`f=.claude/rules/TestingConventions.md; grep -qF 'xUnit 2.9.3' $f && grep -qF 'Include="xunit" Version="2.9.3"'` - exit 0

```
(no output)
```

`f=.claude/rules/TestingConventions.md; grep -qF 'MethodName_WhenScenario_ShouldResult' $f && grep -qF 'Classif` - exit 0

```
(no output)
```

`f=.claude/rules/TestingConventions.md; grep -qi 'independentes' $f && grep -qi 'determinístic' $f && grep -qi ` - exit 0

```
(no output)
```

`f=.claude/rules/TestingConventions.md; grep -qi 'limite numérico de cobertura' $f && grep -qi 'endpoints ou mi` - exit 0

```
(no output)
```

`test "$(grep -E '^## (YAGNI/KISS/DRY/Single Responsibility/Separation of Concerns/Soluções simples)$' .claude/` - exit 0

```
(no output)
```

`f=.claude/rules/DevelopmentPrinciples.md; grep -qi 'justificativa técnica' $f && grep -qi 'biblioteca' $f && g` - exit 0

```
(no output)
```

`test "$(grep -rlF 'MethodName_WhenScenario_ShouldResult' CLAUDE.md .claude/rules)" = ".claude/rules/TestingCon` - exit 0

```
(no output)
```

`grep -qF 'DependencyRules.md' .claude/rules/Architecture.md && grep -qF 'TestingConventions.md' .claude/rules/` - exit 0

```
(no output)
```

`test -z "$(git diff --name-only master...HEAD / grep -vE '^(CLAUDE\.md/\.gitignore/\.claude/rules/[A-Za-z]+\.m` - exit 0

```
(no output)
```

`git ls-files --error-unmatch .specs/features/ai-development-harness/spec.md .specs/features/ai-development-har` - exit 0

```
.specs/features/ai-development-harness/prd.md
.specs/features/ai-development-harness/spec.md
```

`dotnet build MeetingAgent.slnx && dotnet test` - exit 0

```
C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\tests\MeetingAgent.Tests\MeetingAgent.Tests.csproj : warning NU1903: Package 'SQLitePCLRaw.lib.e_sqlite3' 2.1.11 has a known high severity vulnerability, https://github.com/advisories/GHSA-2m69-gcr7-jv3q
C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\tests\MeetingAgent.Tests\MeetingAgent.Tests.csproj : warning NU1902: Package 'System.Security.Cryptography.Pkcs' 10.0.0 has a known moderate severity vulnerability, https://github.com/advisories/GHSA-2fmv-rv2c-59x7
C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\tests\MeetingAgent.Tests\MeetingAgent.Tests.csproj : warning NU1903: Package 'System.Security.Cryptography.Pkcs' 10.0.0 has a known high severity vulnerability, https://github.com/advisories/GHSA-846f-f764-76mx
C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\src\MeetingAgent.Infrastructure\MeetingAgent.Infrastructure.csproj : warning NU1902: Package 'Microsoft.AspNetCore.Identity.EntityFrameworkCore' 10.0.10 has a known moderate severity vulnerability, https://github.com/advisories/GHSA-47j5-f64q-w7xc
C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\src\MeetingAgent.Infrastructure\MeetingAgent.Infrastructure.csproj : warning NU1903: Package 'SQLitePCLRaw.lib.e_sqlite3' 2.1.11 has a known high severity vulnerability, https://github.com/advisories/GHSA-2m69-gcr7-jv3q
C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\src\MeetingAgent.Infrastructure\MeetingAgent.Infrastructure.csproj : warning NU1902: Package 'System.Security.Cryptography.Pkcs' 10.0.0 has a known moderate severity vulnerability, https://github.com/advisories/GHSA-2fmv-rv2c-59x7
C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\src\MeetingAgent.Infrastructure\MeetingAgent.Infrastructure.csproj : warning NU1903: Package 'System.Security.Cryptography.Pkcs' 10.0.0 has a known high severity vulnerability, https://github.com/advisories/GHSA-846f-f764-76mx
  MeetingAgent.Domain -> C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\src\MeetingAgent.Domain\bin\Debug\net10.0\MeetingAgent.Domain.dll
  MeetingAgent.Application -> C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\src\MeetingAgent.Application\bin\Debug\net10.0\MeetingAgent.Application.dll
  MeetingAgent.Infrastructure -> C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\src\MeetingAgent.Infrastructure\bin\Debug\net10.0\MeetingAgent.Infrastructure.dll
  MeetingAgent.Tests -> C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\tests\MeetingAgent.Tests\bin\Debug\net10.0\MeetingAgent.Tests.dll
Test run for C:\Users\felip\Estudos\Projetos\agente-inteligente-harness\tests\MeetingAgent.Tests\bin\Debug\net10.0\MeetingAgent.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:   257, Skipped:     0, Total:   257, Duration: 3 s - MeetingAgent.Tests.dll (net10.0)
```
