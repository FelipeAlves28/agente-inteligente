# DependencyRules

Referências permitidas entre projetos, iguais aos `ProjectReference` dos `.csproj`:

| Projeto | Referencia |
|---|---|
| Domain | nenhuma |
| Application | Domain |
| Infrastructure | Domain, Application |
| Web | Application, Infrastructure |
| Tests | Domain, Application, Infrastructure |

## Regras

- Domain não tem `ProjectReference` nem `PackageReference`.
- Domain, Application e Infrastructure não dependem de Web.
- Web usa Infrastructure somente em `Program.cs`, para registrar a injeção de dependência, sem exceções. Controllers, filtros, middleware e webhooks acessam os casos de uso por interfaces da Application.
- Referência circular entre projetos é proibida.
- Qualquer `ProjectReference` fora da tabela exige aprovação do usuário.
