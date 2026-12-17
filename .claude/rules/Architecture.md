# Architecture

O MeetingAgent é um monólito .NET 10 em Onion Architecture com DDD. Frontend e backend rodam no mesmo processo, dentro do projeto Web; não criar microsserviços nem aplicações separadas para frontend e backend. As dependências entre projetos estão em [DependencyRules.md](DependencyRules.md); as pastas, em [DirectoryStructure.md](DirectoryStructure.md).

As regras de negócio ficam no Domain (DDD). Cada camada externa só conhece as internas.

## Domain

`MeetingAgent.Domain`: núcleo das regras de negócio.

- Contém entidades (`Meeting`, `Client`, `Conversation`, `Message`, `Notification`, `AuditLog`), enums, constantes, exceções de domínio (`DomainException`, `NotFoundException`) e contratos de repositório (`IMeetingRepository`, `INotificationRepository`).
- Value Objects e validadores de domínio só quando houver necessidade real.
- Não conhece persistência, frameworks de apresentação, Infrastructure nem Web.

## Application

`MeetingAgent.Application`: orquestração dos casos de uso.

- Contém serviços de aplicação (`MeetingAppService`), DTOs, interfaces de serviços externos (`ICalendarProvider`, `IMessageChannel`, `IClock`) e options (`AgentOptions`).
- Depende só do Domain.
- Não acessa o banco de dados, não contém regras de apresentação e não implementa serviços de infraestrutura.

## Infrastructure

`MeetingAgent.Infrastructure`: implementações técnicas e integrações externas.

- Contém `AppDbContext` e configurações EF Core, repositórios, migrações, integrações (OpenAI, WAHA, SMTP, Google Calendar), Identity e o serviço hospedado de agendamento.
- Implementa contratos definidos no Domain e na Application.
- Não concentra regras de negócio e não depende de Web.

## Web

`MeetingAgent.Web`: ASP.NET Core MVC com Razor, ponto de entrada da aplicação.

- Contém controllers, views Razor, ViewModels, filtros, middleware, arquivos estáticos, `Program.cs` e os webhooks em `MeetingAgent.Web/Webhooks`.
- Consome os casos de uso por interfaces da Application.
- Não implementa regras de negócio e não acessa repositórios.
- Centraliza a configuração da injeção de dependência e do pipeline HTTP.

## Tests

`MeetingAgent.Tests`: testes automatizados com xUnit, organizados por módulo. Convenções em [TestingConventions.md](TestingConventions.md).
