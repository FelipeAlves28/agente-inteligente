# Auditoria de conformidade com as regras de negócio

Escopo: código em `src/` e `tests/` contra `REGRAS-DE-NEGOCIO.md` (seção 12 — diretrizes, seção 11 — invariantes, seção 10 — parâmetros). Somente relatório; nenhum desvio abaixo foi corrigido nesta entrega.

Classificação: **Fato** = verificado no código; **Inferência** = depende de como o sistema é operado.

## Conformidades verificadas (sem desvio)

- **Invariantes da seção 11:** `Meeting` bloqueia toda mutação quando `Cancelled` (inclusive `EscalateToHuman`, corrigido nesta branch); `Rescheduled` só após `UpdateEventScheduleAsync` com sucesso (`MeetingReschedulingService.cs:ApplyAsync`); `Confirmed` só após RSVP (`MeetingConfirmationService`). Cobertos por `Domain/MeetingTests.cs`, `MeetingReschedulingServiceTests` e `MeetingConfirmationServiceTests`.
- **Regra no domínio (12.2):** `Status` tem setter privado; a camada de aplicação só chama métodos de `Meeting`.
- **Fallback (RNF07):** `DependencyInjection.cs` registra alternativa determinística para OpenAI/STT, WAHA, SMTP e Google Calendar quando não configurados.
- **Autorização (RNF16/9.1):** `UsersController` e ações administrativas de `MeetingsController` com `[Authorize(Roles = Administrator)]`; POSTs com `[ValidateAntiForgeryToken]`; implantador só acessa as próprias reuniões (`MeetingAppService.GetMeetingDetailAsync`, filtro por `ImplanterUserId` no repositório) e notificações (`NotificationAppService.MarkAsReadAsync`).
- **Auditoria (12.4):** login, logout, sincronização, rotina, envios manuais, decisões da conversa e administração de usuários chamam `IAuditService`.
- **Parâmetros (RNF09):** `AgentOptions`/`UserAdminOptions` cobrem os parâmetros da seção 10; pesos de risco são os da seção 7 (RG-RISCO).

## Desvios encontrados

### D1 — Senha do administrador inicial fixa no código (alta) — Fato
- **Onde:** `src/MeetingAgent.Infrastructure/Persistence/DatabaseSeeder.cs:23` (senha literal); repetida em `README.md` (tabela "Usuário inicial").
- **Regra:** 12.3 / RNF08 (segredos fora do código) e RNF15.
- **Cenário:** o seeder roda em todo start (`Program.cs`, `SeedAsync`), inclusive no Azure; qualquer pessoa com acesso ao repositório conhece a credencial de um Administrador.
- **Impacto:** acesso administrativo total se a senha não for trocada no ambiente publicado. A senha não vem de configuração.
- **Proteção existente:** nenhuma identificada (o seed não força troca de senha).

### D2 — Webhook do WhatsApp aceita qualquer chamada quando `HmacKey` está vazio (média) — Fato (código); Inferência (impacto em produção)
- **Onde:** `src/MeetingAgent.Web/Webhooks/WhatsAppWebhookController.cs:94-95` (`return true` sem segredo) com `[AllowAnonymous]` (linha 19); `appsettings.json` traz `HmacKey` vazio.
- **Regra:** 12.3 (segurança por padrão); 9.3 (validação de entradas externas).
- **Cenário:** em um deploy sem `Waha__HmacKey`, um POST anônimo em `/webhooks/whatsapp` com telefone de um cliente injeta mensagem (ex.: cancelar/confirmar reunião) na conversa.
- **Impacto:** alteração indevida de status de reunião e notificações falsas. O comportamento é documentado como "modo demo" (README e `DEPLOY-AZURE.md`), por isso severidade média e não alta.

### D3 — Duração da sessão fixa em 30 min fora dos parâmetros (baixa) — Fato
- **Onde:** `src/MeetingAgent.Web/Program.cs:33` (`ExpireTimeSpan = TimeSpan.FromMinutes(30)`).
- **Regra:** 12.5 / RNF09 (limites configuráveis). O valor não consta na seção 10.
- **Impacto:** alterar a duração exige recompilar; sem outra consequência funcional.

### D4 — Parâmetro `SendAdvanceHours` sem efeito (baixa) — Fato
- **Onde:** `src/MeetingAgent.Application/Common/Options/AgentOptions.cs:11`; nenhum uso em `src/` (busca por `SendAdvanceHours`). A seção 10 ainda o descreve como "janela por próximo dia útil — RF72".
- **Regra:** 12.5 / RNF09.
- **Cenário:** operador altera `Agent:SendAdvanceHours` esperando mudar a antecedência; a rotina continua usando `BusinessCalendar.NextBusinessDay`.
- **Impacto:** configuração enganosa. O comentário XML ainda cita "D-1".

### D5 — Passo de 30 min da busca de alternativas fixo (baixa) — Fato
- **Onde:** `src/MeetingAgent.Application/Calendar/AvailabilityService.cs:16` (`SlotStepMinutes = 30`).
- **Regra:** 12.5; valor ausente da seção 10.
- **Impacto:** granularidade das alternativas (RF44) não ajustável. Declarar na seção 10 ou tornar configurável.

### D6 — `AuditActions.AccessDenied` nunca registrado (baixa) — Fato
- **Onde:** `src/MeetingAgent.Domain/Auditing/AuditActions.cs:8`; sem uso (`AccountController.AccessDenied` só renderiza a view, linha 122).
- **Regra:** 12.4 (ações relevantes auditáveis) / RNF16.
- **Cenário:** implantador tenta abrir a administração de usuários e recebe acesso negado; nada é auditado.
- **Impacto:** tentativas de acesso indevido não deixam rastro.

### D7 — Configuração versionada aponta para infraestrutura AWS e contém e-mail pessoal (baixa) — Fato
- **Onde:** `src/MeetingAgent.Web/appsettings.json:29` (`Waha.BaseUrl` = ALB interno `*.elb.amazonaws.com`, sessão `01tec-develop-phone-001`) e `:39` (`Smtp.Username` com e-mail pessoal).
- **Regra:** 12.3 / RNF08 (configuração específica de ambiente fora do código); 9.5 (minimização de dados).
- **Impacto:** a infraestrutura AWS foi removida do repositório, mas o default aponta para ela; com `ApiKey` vazio o canal continua em modo log (`WahaOptions.IsConfigured`), logo sem efeito funcional hoje.

## Mapeamento RF → testes (seção 13)

| Regras | Testes identificáveis |
|--------|----------------------|
| RF01, RF72, RF75 (sync) | `CalendarSyncServiceTests` (sempre numa quarta-feira) |
| RF02, RF03.1 | `MessageDispatcherTests`, `RecipientInferenceServiceTests`, `ConfirmationDispatchServiceTests` |
| RF03 | `TemplateMessageGeneratorTests` (fallback); `OpenAiMessageGenerator` sem teste |
| RF05, RF06 | `KeywordIntentClassifierTests`, `ConversationFlowServiceTests`; `OpenAiIntentClassifier` sem teste |
| RF07, RF09 | `SlotSuggestionServiceTests`, `RescheduleChoiceInterpreterTests`, `ConversationFlowServiceTests`, `MeetingTests` |
| RF11 | `NoResponseDispatchServiceTests` |
| RF14 | `ReminderDispatchServiceTests` |
| RF27, RF37, RF38 | `MeetingContextExtractorTests`, `MeetingCalendarRefresherTests`, `CalendarSyncServiceTests` |
| RF28–RF32, RF39 | `KeywordMeetingQuestionResponderTests`, `KeywordIntentClassifierTests`, `ConversationFlowServiceTests` |
| RF33–RF35 | `ConfirmationDispatchServiceTests`, `ReminderDispatchServiceTests` (`DispatchForMeetingAsync`) |
| RF40 | `SystemClockTests` |
| RF41–RF47, RF50 | `KeywordRescheduleRequestParserTests`, `AvailabilityServiceTests`, `MeetingReschedulingServiceTests`, `ConversationFlowServiceTests` |
| RF48, RF49 | sem teste dedicado (cobertura indireta nos textos asseridos em `ConversationFlowServiceTests`) |
| RF51–RF60 | `ConversationFlowServiceTests` (`ProcessInboundAudioReplyAsync_*`), `WahaInboundParserTests`, `NullSpeechToTextServiceTests` |
| RF61 | `Domain/MeetingTests`; `DisplayLabels.StatusCss` sem teste |
| RF62–RF66 | `ConversationFlowServiceTests`, `MeetingConfirmationServiceTests` |
| RF67–RF71, RF76 | `BusinessCalendarTests`, `MeetingReschedulingServiceTests`, `ConversationFlowServiceTests` |
| RF73, RF74 | `ConfirmationDispatchServiceTests`, `BusinessCalendarTests` |
| RG-RISCO | `NoShowRiskServiceTests` |
| RG-NOTIF | apenas via `FakeNotificationService`; sem teste de `NotificationService`/`NotificationAppService` |
| RF21, RF22 | `TemporaryPasswordGeneratorTests`, `UserCredentialsEmailTemplateTests` |

### Regras sem teste identificável
- **RF19, RF20, RF23, RF24, RF25, RF26** (administração de usuários: `UserAdminService`, `ForcePasswordChangeFilter`, auto-exclusão), **RNF15, RNF16, RNF17, RNF18**: nenhum teste.
- **RG-NOTIF.2** (ownership ao marcar como lida): sem teste.
- **RF36** (histórico por `MessageKind`): sem teste dedicado.
- **RF75** (sexta sincroniza a segunda): lógica em `CalendarSyncService.GetNextBusinessDayWindowUtc`, mas os testes de sync rodam só em quarta; o envio na sexta (`ConfirmationDispatchService`) é testado.
- **RNF21** na rotina diária: `MeetingSchedulerHostedService` (gate de `IsBusinessDay` e hora local) não tem teste; a parte em serviços tem.
- **Validação HMAC do webhook** (RNF08/D2) e **RNF20** (áudio não persistido): sem teste.
- **Provedores reais** (`GoogleCalendarProvider`, `OpenAi*`, `SmtpEmailMessageChannel`): sem teste automatizado (dependem de rede).
