# Auditoria de conformidade com as regras de negócio

Escopo: código em `src/` e `tests/` contra `REGRAS-DE-NEGOCIO.md` (seção 12 — diretrizes, seção 11 — invariantes, seção 10 — parâmetros). Relatório original sem correções; depois dele, **D1–D8 foram corrigidos** (ver status em cada desvio) e a cobertura de testes foi ampliada (ver mapeamento ao final). Todos os desvios listados estão corrigidos.

Classificação: **Fato** = verificado no código; **Inferência** = depende de como o sistema é operado.

## Conformidades verificadas (sem desvio)

- **Invariantes da seção 11:** `Meeting` bloqueia toda mutação quando `Cancelled` (inclusive `EscalateToHuman`, corrigido nesta branch); `Rescheduled` só após `UpdateEventScheduleAsync` com sucesso (`MeetingReschedulingService.cs:ApplyAsync`); `Confirmed` só após RSVP (`MeetingConfirmationService`). Cobertos por `Domain/MeetingTests.cs`, `MeetingReschedulingServiceTests` e `MeetingConfirmationServiceTests`.
- **Regra no domínio (12.2):** `Status` tem setter privado; a camada de aplicação só chama métodos de `Meeting`.
- **Fallback (RNF07):** `DependencyInjection.cs` registra alternativa determinística para OpenAI/STT, WAHA, SMTP e Google Calendar quando não configurados.
- **Autorização (RNF16/9.1):** `UsersController` e ações administrativas de `MeetingsController` com `[Authorize(Roles = Administrator)]`; POSTs com `[ValidateAntiForgeryToken]`; implantador só acessa as próprias reuniões (`MeetingAppService.GetMeetingDetailAsync`, filtro por `ImplanterUserId` no repositório) e notificações (`NotificationAppService.MarkAsReadAsync`).
- **Auditoria (12.4):** login, logout, sincronização, rotina, envios manuais, decisões da conversa e administração de usuários chamam `IAuditService`.
- **Parâmetros (RNF09):** `AgentOptions`/`UserAdminOptions` cobrem os parâmetros da seção 10; pesos de risco são os da seção 7 (RG-RISCO).

## Desvios encontrados

### D1 — Senha do administrador inicial fixa no código (alta) — Fato — **CORRIGIDO**
- **Status:** corrigido em `fb4bcf8` (`fix(seed): exigir senha do admin inicial via configuracao`): a senha vem de `UserAdmin:InitialAdminPassword` (RG-ADM.5 em `REGRAS-DE-NEGOCIO.md`); sem ela o admin não é criado e o start registra um aviso sem senha. README e `DEPLOY-AZURE.md` ajustados (`70c3947`, `f94db24`). **Pendência operacional:** a senha antiga permanece no histórico do git; trate-a como comprometida e rotacione-a em qualquer ambiente em que tenha sido usada (o histórico não foi reescrito).
- **Achado original (preservado abaixo):**
- **Onde:** `src/MeetingAgent.Infrastructure/Persistence/DatabaseSeeder.cs:23` (senha literal); repetida em `README.md` (tabela "Usuário inicial").
- **Regra:** 12.3 / RNF08 (segredos fora do código) e RNF15.
- **Cenário:** o seeder roda em todo start (`Program.cs`, `SeedAsync`), inclusive no Azure; qualquer pessoa com acesso ao repositório conhece a credencial de um Administrador.
- **Impacto:** acesso administrativo total se a senha não for trocada no ambiente publicado. A senha não vem de configuração.
- **Proteção existente:** nenhuma identificada (o seed não força troca de senha).

### D2 — Webhook do WhatsApp aceita qualquer chamada quando `HmacKey` está vazio (média) — Fato (código); Inferência (impacto em produção) — **CORRIGIDO**
- **Status:** corrigido em `f4e1f54` (`fix(webhook): rejeitar entrega sem HmacKey fora de Development`): sem `Waha:HmacKey` a entrega é rejeitada com 403 (aviso sem corpo nem segredos), exceto em `Development` (RG-CANAL.1). Com a chave, o HMAC-SHA512 segue obrigatório. `Waha__HmacKey` passou a ser obrigatória no Azure (`DEPLOY-AZURE.md`). Testes de controller que caracterizavam "sem chave aceita" foram substituídos por decisão do desenvolvedor (Production → 403; Development → aceita). A regra foi extraída do controller para `IWebhookSignatureValidator` (Application) / `WahaWebhookSignatureValidator` (Infrastructure), com `Development` decidido em `Program.cs`.
- **Achado original (preservado abaixo):**
- **Onde:** `src/MeetingAgent.Web/Webhooks/WhatsAppWebhookController.cs:94-95` (`return true` sem segredo) com `[AllowAnonymous]` (linha 19); `appsettings.json` traz `HmacKey` vazio.
- **Regra:** 12.3 (segurança por padrão); 9.3 (validação de entradas externas).
- **Cenário:** em um deploy sem `Waha__HmacKey`, um POST anônimo em `/webhooks/whatsapp` com telefone de um cliente injeta mensagem (ex.: cancelar/confirmar reunião) na conversa.
- **Impacto:** alteração indevida de status de reunião e notificações falsas. O comportamento é documentado como "modo demo" (README e `DEPLOY-AZURE.md`), por isso severidade média e não alta.

### D3 — Duração da sessão fixa em 30 min fora dos parâmetros (baixa) — Fato — **CORRIGIDO**
- **Status:** corrigido em `ecfbb40` (`feat(config): tornar duracao da sessao configuravel`): `UserAdmin:SessionTimeoutMinutes` (default 30, validado > 0) alimenta o cookie em `Program.cs`; consta na seção 10.
- **Achado original (preservado abaixo):**
- **Onde:** `src/MeetingAgent.Web/Program.cs:33` (`ExpireTimeSpan = TimeSpan.FromMinutes(30)`).
- **Regra:** 12.5 / RNF09 (limites configuráveis). O valor não consta na seção 10.
- **Impacto:** alterar a duração exige recompilar; sem outra consequência funcional.

### D4 — Parâmetro `SendAdvanceHours` sem efeito (baixa) — Fato — **CORRIGIDO**
- **Status:** corrigido em `0ae4c59` (`refactor(config): remover parametro SendAdvanceHours sem uso`): propriedade removida de `AgentOptions`, `appsettings.json`, seção 10 e documentação; a janela é definida por RF72/RG-EXP.2.
- **Achado original (preservado abaixo):**
- **Onde:** `src/MeetingAgent.Application/Common/Options/AgentOptions.cs:11`; nenhum uso em `src/` (busca por `SendAdvanceHours`). A seção 10 ainda o descreve como "janela por próximo dia útil — RF72".
- **Regra:** 12.5 / RNF09.
- **Cenário:** operador altera `Agent:SendAdvanceHours` esperando mudar a antecedência; a rotina continua usando `BusinessCalendar.NextBusinessDay`.
- **Impacto:** configuração enganosa. O comentário XML ainda cita "D-1".

### D5 — Passo de 30 min da busca de alternativas fixo (baixa) — Fato — **CORRIGIDO**
- **Status:** corrigido em `b95c06c` (`feat(config): tornar configuravel o passo de busca de alternativas`): `Agent:AlternativeSearchStepMinutes` (default 30, validado > 0) injetado em `AvailabilityService`; consta na seção 10.
- **Achado original (preservado abaixo):**
- **Onde:** `src/MeetingAgent.Application/Calendar/AvailabilityService.cs:16` (`SlotStepMinutes = 30`).
- **Regra:** 12.5; valor ausente da seção 10.
- **Impacto:** granularidade das alternativas (RF44) não ajustável. Declarar na seção 10 ou tornar configurável.

### D6 — `AuditActions.AccessDenied` nunca registrado (baixa) — Fato — **CORRIGIDO**
- **Status:** corrigido em `703f229` (`feat(audit): registrar acesso negado`): `AccountController.AccessDenied` audita `access.denied` com o caminho do recurso (sem query string) para usuários autenticados (a montagem do detalhe está em `AuditServiceExtensions.RecordAccessDeniedAsync`); chamadas anônimas diretas não são auditadas (RNF16).
- **Achado original (preservado abaixo):**
- **Onde:** `src/MeetingAgent.Domain/Auditing/AuditActions.cs:8`; sem uso (`AccountController.AccessDenied` só renderiza a view, linha 122).
- **Regra:** 12.4 (ações relevantes auditáveis) / RNF16.
- **Cenário:** implantador tenta abrir a administração de usuários e recebe acesso negado; nada é auditado.
- **Impacto:** tentativas de acesso indevido não deixam rastro.

### D7 — Configuração versionada aponta para infraestrutura AWS e contém e-mail pessoal (baixa) — Fato — **CORRIGIDO**
- **Status:** corrigido em `77bed25` (`chore(config): remover dados de ambiente do appsettings`): `Waha:BaseUrl`, `Smtp:Username` e `Smtp:FromAddress` agora vazios (canais caem no fallback de log, RNF07; `WahaOptions.IsConfigured` exige `BaseUrl` e `ApiKey`, `SmtpOptions.IsConfigured` exige `Host` e `FromAddress`). `Waha:Session` (`01tec-develop-phone-001`) foi mantido por ser apenas um nome de sessão sem segredo; ajuste-o ao seu ambiente se necessário.
- **Achado original (preservado abaixo):**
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
| RF61 | `Meetings/MeetingTests`; `DisplayLabels.StatusCss` sem teste |
| RF62–RF66 | `ConversationFlowServiceTests`, `MeetingConfirmationServiceTests` |
| RF67–RF71, RF76 | `BusinessCalendarTests`, `MeetingReschedulingServiceTests`, `ConversationFlowServiceTests` |
| RF73, RF74 | `ConfirmationDispatchServiceTests`, `BusinessCalendarTests` |
| RG-RISCO | `NoShowRiskServiceTests` |
| RG-NOTIF | gatilhos via `FakeNotificationService` nos testes de fluxo; `NotificationAppServiceTests` (RG-NOTIF.2, dono), `NotificationServiceTests` (RG-NOTIF.1, painel + e-mail em melhor esforço) |
| RF21, RF22 | `TemporaryPasswordGeneratorTests`, `UserCredentialsEmailTemplateTests`, `UserAdminServiceTests` (senha gerada por criação, e-mail enviado ao usuário) |
| RF19, RF20, RF24, RF25, RF26 (servidor), RG-ADM.1/2/4 | `UserAdminServiceTests` (listar/buscar, criar, e-mail duplicado, editar, perfil, ativar/desativar, excluir, auto-proteção, último administrador, reenvio, auditoria separada de desativar e excluir) |
| RF23 | claim `MustChangePassword` em `UserAdminServiceTests`; o `ForcePasswordChangeFilter` (Web) não tem teste automatizado (ver lacunas) |
| RNF15, RNF17 (emissão), RNF18 (security stamp) | `UserAdminServiceTests` (somente hash; validade = relógio + TTL; stamp muda ao desativar) |
| RNF16 | sem teste automatizado dos atributos `[Authorize(Roles = Administrador)]`/antiforgery do `UsersController` (ver lacunas) |
| RG-ADM.5, RNF08 | `DatabaseSeederTests` (cria só com senha configurada; aviso sem senha; idempotente; não altera existente; senha fora de log/erro) |
| Webhook HMAC (RNF08/RG-CANAL.1) | `WahaWebhookSignatureValidatorTests` (válido, inválido, ausente, adulterado, hex maiúsculo ou malformado → rejeita; sem chave: fora de Development → rejeita e Development → aceita; com chave em Development a assinatura continua obrigatória) |
| RNF09 (sessão, passo de alternativas) | `OptionsConfigurationTests` (defaults, binding e validação > 0), `AvailabilityServiceTests` (passo 15/30/60) |
| RNF16 (auditoria de acesso negado) | `AuditServiceExtensionsTests` (caminho local, query/fragmento descartados, URL ausente ou não local, truncamento em 200); a decisão autenticado/anônimo em `AccountController.AccessDenied` não tem teste (ver lacunas) |
| RG-NOTIF (texto por motivo) | `NotificationServiceTests` (`ConfirmationFailed` distinto da escalada; demais motivos inalterados) |
| RNF20 | `ConversationFlowServiceTests` (só a transcrição é persistida), `AudioPrivacyModelTests` (modelo sem coluna binária) |
| RNF21 (rotina), RG-CONF.2, RF14/RF11 (ciclo) | `MeetingSchedulerHostedServiceTests` (gate por hora/dia no fuso local, sem execução em fim de semana, lembretes e sem-resposta a cada ciclo) |

### Regras sem teste identificável (após esta rodada)
- **Camada Web (por convenção do harness):** o projeto de testes não referencia a Web (`DependencyRules.md`, `TestingConventions.md`: não há testes de endpoints, controllers, filtros ou middlewares). Por decisão do desenvolvedor, os testes que dependiam da Web foram removidos ou migrados. Ficam sem teste automatizado: (a) **RNF16 por atributos** (`[Authorize(Roles = Administrador)]`, ausência de `AllowAnonymous` e antiforgery nos POSTs do `UsersController`); (b) **RF23** (`ForcePasswordChangeFilter` redirecionando para `ChangePassword` e liberando só `ChangePassword`/`Logout`/`AccessDenied`); (c) em `WhatsAppWebhookController`, o repasse do áudio baixado ao fluxo, o download vazio virando áudio vazio (RF60) e o 200 mesmo quando o fluxo lança exceção; (d) em `AccountController.AccessDenied`, que só usuários autenticados são auditados. A validação da assinatura do webhook (D2) e a montagem do detalhe do acesso negado (D6) foram extraídas para `IWebhookSignatureValidator` e `AuditServiceExtensions` e continuam cobertas.
- **Camada web de contas e usuários:** `AccountController` (bloqueio de login de usuário inativo, senha temporária expirada — emissão do prazo é testada, a checagem no login não —, `ChangePassword` limpando `MustChangePassword`) e as ações de `UsersController` (ocultar "Revogar" para o próprio usuário em RF25; logout após auto-exclusão em RF26). Exigem `SignInManager`/MVC e não foram cobertos (a montagem do detalhe da auditoria de `AccessDenied` foi extraída para a Application e é testada; a ação em si não).
- **RNF18 (invalidação efetiva da sessão):** o carimbo de segurança é testado; o `SecurityStampValidatorOptions.ValidationInterval = Zero` e o efeito no cookie não.
- **Ligação da sessão ao cookie (D3):** a opção `SessionTimeoutMinutes` é testada (default, binding, validação), mas o `ExpireTimeSpan` efetivo do cookie em `Program.cs` não tem teste de host.
- **RF36** (histórico por `MessageKind`): sem teste dedicado.
- **RF75** (sexta sincroniza a segunda): lógica em `CalendarSyncService.GetNextBusinessDayWindowUtc`, mas os testes de sync rodam só em quarta; o envio na sexta (`ConfirmationDispatchService`) é testado e o scheduler é testado até o disparo da rotina.
- **Scheduler:** a execução única por dia (`_lastDailyRun`) exige dois ciclos (intervalo mínimo de 30 s) e não foi coberta.
- **Provedores reais** (`GoogleCalendarProvider`, `OpenAi*`, `SmtpEmailMessageChannel`): sem teste automatizado (dependem de rede).

### Achado adicional (corrigido)

#### D8 — Notificação `ConfirmationFailed` usa o texto de escalada (baixa) — Fato — **CORRIGIDO**
- **Status:** corrigido em `30d5047` (`fix(notifications): corrigir texto de falha de confirmacao`): o corpo informa que a confirmação não foi registrada no Calendar e que a reunião permanece Agendada.
- **Achado original (preservado abaixo):**
- **Onde:** `src/MeetingAgent.Infrastructure/Notifications/NotificationService.cs:71-79` (`BuildMessage`): apenas `ClientCancelled` e `ClientNoResponse` têm texto próprio; o ramo padrão ("foi escalada para atendimento humano") atende também `ConfirmationFailed` (`ConversationFlowService.cs:232`).
- **Regra:** RG-NOTIF (4): falha na operação de confirmação (RF65) deve sinalizar a falha, mantendo a reunião Agendada.
- **Impacto:** o implantador recebe no painel e no e-mail um texto que diz "escalada", embora a reunião não seja escalada. O rótulo na lista usa `DisplayLabels` ("Falha ao confirmar"), então só o corpo da mensagem é impreciso.
