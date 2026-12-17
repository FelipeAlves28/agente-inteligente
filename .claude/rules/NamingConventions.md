# NamingConventions

Nomes claros, objetivos e que expressam a responsabilidade.

## Elementos

| Elemento | Convenção |
|---|---|
| Classes | PascalCase |
| Interfaces | IPascalCase |
| Métodos | PascalCase |
| Propriedades | PascalCase |
| Enums | PascalCase |
| Constantes | PascalCase |
| Variáveis | camelCase |
| Parâmetros | camelCase |
| Pastas | PascalCase |
| Projetos | MeetingAgent.Nome |

## Tipos do projeto

| Tipo | Padrão | Exemplo |
|---|---|---|
| Entidade | `<Name>` | `Meeting` |
| Contrato de repositório | `I<Name>Repository` | `IMeetingRepository` |
| Implementação de repositório | `<Name>Repository` | `MeetingRepository` |
| Serviço | `<Name>Service` | `NoShowRiskService` |
| Serviço de aplicação consumido pela Web | `I<Name>AppService` e `<Name>AppService` | `IMeetingAppService` |
| DTO | `<Name>Dto` | `MeetingListItemDto` |
| ViewModel | `<Name>ViewModel` | `LoginViewModel` |
| Controller | `<Name>Controller` | `MeetingsController` |
| View | `Views/<Controller>/<Action>.cshtml` | `Views/Meetings/Details.cshtml` |
| Partial view | `_<Name>.cshtml` em `Views/Shared` | `_Icon.cshtml` |
| Options | `<Name>Options` | `AgentOptions` |
| Campo privado | `_camelCase` | `_meetingRepository` |
| Testes | Nome da classe `<Class>Tests`; nome do método em [TestingConventions.md](TestingConventions.md) | `MeetingRepositoryTests` |
