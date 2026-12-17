# PRD — MeetingAgent | Harness e Estrutura do Projeto

## 1. Objetivo

Definir a estrutura inicial do projeto MeetingAgent, estabelecendo um padrão de organização, arquitetura, documentação e desenvolvimento para garantir consistência, manutenibilidade e escalabilidade.

O projeto será desenvolvido como uma aplicação monolítica, contendo frontend e backend na mesma solução, utilizando C# e .NET 10.

A arquitetura deverá seguir os princípios de Onion Architecture e DDD, respeitando a separação de responsabilidades e aplicando YAGNI para evitar abstrações e implementações desnecessárias.

## 2. Stack tecnológica

- .NET 10
- C#
- ASP.NET Core Web
- XUnit para testes automatizados.
- FluentValidation para validações.
- Onion Architecture.
- DDD (Domain-Driven Design).

O frontend deverá ser integrado ao projeto Web, mantendo a aplicação como um monólito.

Não criar microsserviços ou aplicações independentes para frontend e backend.

## 3. Estrutura da solução

A solução deverá seguir a seguinte organização:

```text
MeetingAgent/
│
├── MeetingAgent.sln
├── CLAUDE.md
├── .gitignore
│
├── .claude/
│   ├── rules/
│   │   ├── Architecture.md
│   │   ├── DependencyRules.md
│   │   ├── DevelopmentPrinciples.md
│   │   ├── DirectoryStructure.md
│   │   ├── NamingConventions.md
│   │   └── TestingConventions.md
│   │
│   └── skills/
│       └── tlc-spec-driven/
│
├── .spec/
│   └── feature/
│       └── {feature-name}/
│           ├── spec.md
│           └── prd.md
│
├── MeetingAgent.Domain/
│   ├── Constants/
│   ├── Entities/
│   ├── ValueObjects/
│   ├── Enums/
│   ├── Validators/
│   ├── Repositories/
│   └── Exceptions/
│
├── MeetingAgent.Application/
│   ├── DTOs/
│   ├── Interfaces/
│   ├── Services/
│   ├── Validators/
│   └── Exceptions/
│
├── MeetingAgent.Infrastructure/
│   ├── Persistence/
│   ├── Repositories/
│   ├── Services/
│   └── Configurations/
│
├── MeetingAgent.Web/
│   ├── Controllers/
│   ├── Endpoints/
│   ├── Extensions/
│   ├── Middleware/
│   ├── Models/
│   ├── Views/
│   ├── wwwroot/
│   ├── Components/
│   ├── Program.cs
│   └── appsettings.json
│
└── MeetingAgent.Tests/
    ├── Domain/
    ├── Application/
    ├── Infrastructure/
    └── Web/
```

A estrutura deverá ser ajustada conforme a necessidade real do projeto. Não criar pastas vazias ou estruturas sem utilização.

## 4. Responsabilidades dos projetos

### 4.1. MeetingAgent.Domain

Responsável pelas regras de negócio centrais da aplicação.

Deverá conter:

- Entidades.
- Value Objects.
- Enums.
- Constantes de domínio.
- Exceções de domínio.
- Contratos de repositórios.
- Validadores de domínio, quando necessários.

Regras:

- Não possuir dependências de Infrastructure ou Web.
- Não conhecer detalhes de persistência.
- Não depender de frameworks de apresentação.
- Concentrar as regras de negócio no domínio.

### 4.2. MeetingAgent.Application

Responsável pela orquestração dos casos de uso.

Deverá conter:

- Serviços de aplicação.
- DTOs.
- Interfaces de serviços externos.
- Validações de entrada.
- Orquestração de operações.
- Exceções de aplicação.

Regras:

- Depender exclusivamente do Domain e de abstrações necessárias.
- Não acessar diretamente o banco de dados.
- Não conter regras de apresentação.
- Não implementar serviços de infraestrutura.

### 4.3. MeetingAgent.Infrastructure

Responsável pelas implementações técnicas e integrações externas.

Deverá conter:

- Contexto de persistência.
- Configurações do banco de dados.
- Implementações dos repositórios.
- Integrações externas.
- Implementações de serviços.
- Configurações técnicas.

Regras:

- Implementar contratos definidos nas camadas internas.
- Não concentrar regras de negócio.
- Não depender da camada Web.
- Manter detalhes técnicos isolados.

### 4.4. MeetingAgent.Web

Responsável pela aplicação web e pela comunicação entre frontend e backend.

Deverá conter:

- Controllers e/ou endpoints.
- Views e componentes de apresentação.
- Arquivos estáticos.
- Modelos de apresentação.
- Middlewares.
- Extensions para configuração da aplicação.
- Configuração de injeção de dependência.
- Configuração do pipeline HTTP.
- Program.cs.

Regras:

- Ser o ponto de entrada da aplicação.
- Consumir os casos de uso da Application.
- Não implementar regras de negócio.
- Não acessar diretamente os repositórios.
- Centralizar configurações de apresentação e inicialização.
- Manter frontend e backend no mesmo processo de aplicação.

### 4.5. MeetingAgent.Tests

Responsável pelos testes automatizados.

Organizar os testes conforme a camada correspondente:

- Domain: regras e comportamentos do domínio.
- Application: casos de uso e orquestração.
- Infrastructure: persistência e integrações.
- Web: endpoints, middlewares e comportamento da aplicação web.

Utilizar XUnit.

Os testes devem ser independentes, previsíveis e não depender de serviços externos reais.

## 5. Regras de dependência

A arquitetura deverá respeitar o seguinte fluxo:

```text
          MeetingAgent.Web
                 |
                 v
        MeetingAgent.Application
                 |
                 v
          MeetingAgent.Domain

        MeetingAgent.Infrastructure
                 |
                 v
          MeetingAgent.Application
                 |
                 v
          MeetingAgent.Domain
```

Regras obrigatórias:

1. Domain não depende de nenhum outro projeto.
2. Application depende de Domain.
3. Infrastructure depende de Application e Domain.
4. Web depende de Application e Infrastructure.
5. Domain e Application não podem depender de Web.
6. Infrastructure não pode depender de Web.
7. Não permitir dependências circulares.

## 6. Harness — Documentação e regras para agentes de IA

O projeto deverá possuir um Harness documentado para orientar o desenvolvimento assistido por IA.

### 6.1. CLAUDE.md

Criar o arquivo principal `CLAUDE.md` na raiz.

Deverá conter:

- Descrição do projeto.
- Stack tecnológica.
- Arquitetura adotada.
- Estrutura dos projetos.
- Referências às regras disponíveis em `.claude/rules/`.
- Orientações para desenvolvimento.
- Orientações para execução dos testes.
- Fluxo de desenvolvimento de novas funcionalidades.

O arquivo deverá funcionar como ponto central de orientação, evitando duplicação de regras.

### 6.2. Rules

Criar as seguintes regras:

**Architecture.md**

Documentar os princípios da Onion Architecture e DDD, responsabilidades das camadas e limites arquiteturais.

**DependencyRules.md**

Documentar as dependências permitidas entre projetos e proibir referências circulares.

**DevelopmentPrinciples.md**

Estabelecer os princípios:

- YAGNI.
- KISS.
- DRY, evitando abstrações prematuras.
- Single Responsibility Principle.
- Separation of Concerns.
- Preferência por soluções simples.

**DirectoryStructure.md**

Documentar a estrutura dos diretórios, suas responsabilidades e critérios para criação de novas pastas.

**NamingConventions.md**

Definir os padrões de nomenclatura.

**TestingConventions.md**

Documentar padrões de testes, organização, nomenclatura e critérios de cobertura.

### 6.3. Skills

Manter a estrutura:

`.claude/skills/tlc-spec-driven/`

A skill deverá orientar o processo de desenvolvimento orientado por especificações, utilizando os documentos de feature como referência.

Não criar skills adicionais sem necessidade comprovada.

## 7. Padrões de nomenclatura

Adotar os seguintes padrões:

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

Os nomes deverão ser claros, objetivos e representar sua responsabilidade.

## 8. Organização dos repositórios

Os contratos de repositórios deverão ser definidos no Domain.

As implementações deverão permanecer no Infrastructure.

Organizar os repositórios por módulo de negócio, seguindo o padrão:

```text
Domain/
└── Repositories/
    └── Calendar/
        └── ICalendarRepository.cs

Infrastructure/
└── Repositories/
    └── Calendar/
        └── CalendarRepository.cs
```

Não criar repositórios genéricos sem necessidade real.

## 9. Especificações de funcionalidades

Cada nova funcionalidade deverá possuir documentação própria em:

```text
.spec/
└── feature/
    └── {feature-name}/
        ├── spec.md
        └── prd.md
```

**spec.md**

Deverá descrever a especificação técnica e funcional da implementação.

**prd.md**

Deverá descrever os requisitos, objetivos, regras de negócio e critérios de aceite.

As especificações deverão orientar a implementação e os testes.

## 10. Versionamento e Git

Adotar Conventional Commits.

Exemplos:

- feat: add calendar event creation
- fix: correct event date validation
- refactor: simplify calendar services
- test: add calendar domain tests
- docs: update architecture rules

Branches deverão seguir o padrão:

`<type>/<description>`

A descrição deverá possuir preferencialmente de 4 a 5 palavras.

Não criar convenções adicionais de Git sem necessidade.

## 11. Princípios obrigatórios

Todas as implementações deverão respeitar:

1. YAGNI: implementar somente o necessário.
2. KISS: priorizar soluções simples.
3. Onion Architecture: respeitar os limites arquiteturais.
4. DDD: manter as regras de negócio no domínio.
5. Separation of Concerns: manter responsabilidades separadas.
6. Testabilidade: permitir testes independentes.
7. Manutenibilidade: evitar acoplamento desnecessário.

Não implementar padrões, abstrações, interfaces ou camadas adicionais sem justificativa técnica.

## 12. Critérios de aceite

A implementação será considerada concluída quando:

- [ ] Solução MeetingAgent.sln criada.
- [ ] Projetos Domain, Application, Infrastructure, Web e Tests criados.
- [ ] Referências entre projetos respeitam as regras arquiteturais.
- [ ] Projeto Web executa corretamente.
- [ ] Frontend e backend estão integrados no monólito.
- [ ] Program.cs possui inicialização organizada.
- [ ] Estrutura de Extensions criada quando necessária.
- [ ] XUnit configurado.
- [ ] Documentação CLAUDE.md criada.
- [ ] Arquivos de Rules criados.
- [ ] Estrutura da Skill criada.
- [ ] Estrutura de documentação de Features criada.
- [ ] Padrões de nomenclatura documentados.
- [ ] Testes iniciais executam com sucesso.
- [ ] Nenhuma funcionalidade de negócio desnecessária foi implementada.

## 13. Restrições

- Não implementar funcionalidades de calendário neste PRD.
- Não criar microsserviços.
- Não separar frontend e backend em soluções independentes.
- Não criar infraestrutura de mensageria sem necessidade.
- Não adicionar bibliotecas sem justificativa.
- Não implementar abstrações prematuras.
- Não criar regras duplicadas entre CLAUDE.md e os arquivos de Rules.
- Não implementar funcionalidades além da estrutura inicial do Harness.

## 14. Resultado esperado

Ao finalizar este PRD, o MeetingAgent deverá possuir uma estrutura monolítica organizada, com frontend e backend integrados no projeto Web, arquitetura Onion, separação de responsabilidades, testes automatizados e Harness documentado para orientar o desenvolvimento assistido por IA.

A estrutura deverá permitir a implementação incremental de funcionalidades, mantendo consistência arquitetural e aplicando YAGNI em todas as decisões técnicas.
