# DirectoryStructure

Papel de cada projeto em [Architecture.md](Architecture.md). Criar pasta nova somente com arquivo para colocar nela; não criar pastas vazias nem genéricas (`Helpers`, `Utils`, `Managers`).

## Domain

Uma pasta por módulo de negócio. Subpastas por tipo (`Entities/`, `Enums/`) somente quando necessárias; hoje cada módulo é plano.

```text
src/MeetingAgent.Domain/
├── Auditing/
├── Clients/
├── Common/
├── Conversations/
├── Identity/
├── Meetings/
├── Notifications/
└── Repositories/
```

## Application

Uma pasta por módulo, com os serviços, as interfaces e as options do módulo. DTOs em `Dtos/` dentro do módulo que os usa.

```text
src/MeetingAgent.Application/
├── AI/
├── Abstractions/
├── Calendar/
├── Common/
│   ├── Options/
│   └── Time/
├── Conversations/
├── Meetings/
│   └── Dtos/
├── Messaging/
├── Notifications/
├── Risk/
├── Scheduling/
└── Users/
    └── Dtos/
```

## Infrastructure

Organizada por responsabilidade técnica ou integração.

```text
src/MeetingAgent.Infrastructure/
├── AI/
├── Auditing/
├── Calendar/
├── Identity/
├── Meetings/
├── Messaging/
│   ├── Email/
│   └── WhatsApp/
├── Notifications/
├── Persistence/
│   ├── Configurations/
│   └── Migrations/
├── Scheduling/
└── Time/
```

## Web

MVC com Razor. Uma pasta de views por controller, mais `Views/Shared` para layouts e partials.

```text
src/MeetingAgent.Web/
├── Controllers/
├── Filters/
├── Infrastructure/
├── Middleware/
├── Models/
├── Views/
│   ├── Account/
│   ├── Home/
│   ├── Meetings/
│   ├── Notifications/
│   ├── Shared/
│   └── Users/
├── Webhooks/
├── wwwroot/
│   ├── css/
│   ├── img/
│   ├── js/
│   └── lib/
└── Program.cs
```

`Infrastructure/` da Web guarda adaptadores de apresentação (`CurrentUser`, `DisplayLabels`) e não se confunde com o projeto `MeetingAgent.Infrastructure`.

## Tests

Espelha os módulos do código testado. Fakes de um módulo ficam em `Fakes/` dentro da pasta do módulo; fakes compartilhados ficam em `Common/`.

```text
tests/MeetingAgent.Tests/
├── AI/
├── Calendar/
│   └── Fakes/
├── Clients/
├── Common/
├── Conversations/
├── Messaging/
│   └── Fakes/
├── Persistence/
├── Risk/
├── Scheduling/
├── Time/
├── Users/
└── Webhooks/
```

## Repositórios

Os contratos ficam em `Domain/Repositories/` (por exemplo `IMeetingRepository`). As implementações ficam no módulo correspondente da Infrastructure (por exemplo `Infrastructure/Meetings/MeetingRepository.cs`). Não criar repositórios genéricos sem necessidade real.

## Especificações de funcionalidades

Cada funcionalidade nova tem a própria pasta:

```text
.specs/features/<feature>/
├── spec.md
└── prd.md
```

`spec.md` traz a especificação técnica e funcional; `prd.md` traz requisitos, objetivos, regras de negócio e critérios de aceite.

Somente `prd.md` e `spec.md` são commitados, e a cópia deles é o primeiro commit da branch da feature. Arquivos de trabalho como `tasks.md`, `verification.md` e `proofs.md` ficam fora do versionamento.
