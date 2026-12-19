# MeetingAgent

Agente de IA para **confirmação e reagendamento de reuniões de implantação**. O agente sincroniza a agenda, gera a mensagem de confirmação por IA, envia pelo canal do cliente (WhatsApp/e-mail), interpreta a resposta, confirma/reagenda/cancela, lembra o cliente antes da reunião, escala para um humano quando necessário e estima o risco de não comparecimento (no-show).

> **Roda offline por padrão.** Sem credenciais configuradas, todas as integrações externas (IA, calendário, WhatsApp, e-mail) usam fallbacks determinísticos e a aplicação sobe sem quebrar. Ao preencher as chaves (segredos, variáveis de ambiente ou `appsettings.json`), as integrações reais entram automaticamente. As reuniões, porém, só entram no sistema pela sincronização do Google Calendar (RF01).

---

## Stack

- .NET 10 · ASP.NET Core MVC + Razor
- Arquitetura em camadas: **Domain · Application · Infrastructure · Web** (+ Tests)
- EF Core + SQLite (dev)
- IA: OpenAI via `Microsoft.Extensions.AI` (`gpt-4o-mini`)
- Canais: WhatsApp via WAHA (WhatsApp HTTP API) e SMTP (MailKit)
- Calendário: Google Calendar API (service account)

---

## Fluxo do agente

```mermaid
flowchart TD
    A[Google Calendar / seed] -->|Sincroniza próximo dia útil · RF01/RF72| B[Reuniões do próximo dia útil]
    B -->|Gera confirmação por IA · RF03/RNF07| C[Mensagem de confirmação]
    C -->|Escolhe destinatário/canal · RF02/RF03.1| D{Cliente tem telefone?}
    D -->|Sim| E[WhatsApp via WAHA]
    D -->|Não| F[E-mail SMTP]
    E --> G[Cliente responde]
    F --> G
    G -->|Classifica intenção · RF05| H{Intenção}
    H -->|Confirmar| I[Reunião confirmada]
    H -->|Reagendar · RF07| J[Propõe horários]
    J --> K[Cliente escolhe horário]
    K -->|Dentro do limite · RF09| L[Reagendada]
    K -->|Excedeu 3x · RF09| M[Escala p/ humano + notifica implantador]
    H -->|Cancelar| N[Cancelada + notifica implantador]
    H -->|Dúvida / Atraso / Não entendido · RF06| O[Resposta por template]
    I -->|30 min antes · RF14| P[Lembrete]
    L -->|30 min antes · RF14| P
    I --> Q[Score de risco de no-show]

    style M fill:#f8d7da,stroke:#c00
    style N fill:#f8d7da,stroke:#c00
    style Q fill:#fff3cd,stroke:#c90
```

Todas as chamadas externas (IA, WhatsApp, e-mail, calendário) têm **fallback determinístico** — se a credencial não estiver configurada ou a chamada falhar, o fluxo continua (RNF07).

---

## Como rodar

### Pré-requisitos
- SDK do .NET 10

### Passos
```bash
# na raiz do repositório
dotnet build MeetingAgent.slnx

# defina a senha do administrador inicial (guardada em User Secrets, fora do repositório)
dotnet user-secrets set "UserAdmin:InitialAdminPassword" "<senha-forte>" --project src/MeetingAgent.Web

# subir a aplicação web
dotnet run --project src/MeetingAgent.Web --launch-profile http
```

A aplicação sobe em **http://localhost:5095**. O banco SQLite é criado e migrado automaticamente no primeiro start. Apenas o usuário administrador é provisionado — não há reuniões ou dados de exemplo pré-inseridos.

### Usuário inicial

| Papel          | E-mail                            | Senha                                        |
|----------------|-----------------------------------|----------------------------------------------|
| Administrador  | `admin@meetingagent.local`        | a definida em `UserAdmin:InitialAdminPassword` |

- A senha **não** fica no repositório. Defina-a por User Secrets (comando acima, válido em desenvolvimento) ou pela variável de ambiente `UserAdmin__InitialAdminPassword` (ex.: App Settings no Azure). Mínimo de 8 caracteres.
- Sem essa configuração, o administrador **não é criado** e a inicialização registra um aviso no log. Uma conta já existente nunca é alterada pelo seed.
- O **Administrador** vê todas as reuniões e pode executar a rotina do agente.
- O **Implantador** vê apenas as próprias reuniões e recebe as notificações.

### Rodar os testes
```bash
dotnet test
```

---

## Roteiro de demonstração

> Sugestão: comece logado como **Administrador** para acionar a rotina e depois use o **Implantador** para ver as notificações.
>
> Pré-requisito: as reuniões só existem depois da sincronização com o **Google Calendar** (seção `GoogleCalendar` configurada). Sem ela a sincronização retorna uma agenda vazia e não há reuniões para demonstrar.

### 1. Executar a rotina do agente
1. Entre como **Administrador** e vá em **Reuniões**.
2. Clique em **Executar rotina do agente**. Isso, em uma passada:
   - sincroniza a agenda do próximo dia útil (Google Calendar),
   - dispara as **confirmações** das reuniões desse dia (mensagem por IA ou template),
   - envia os **lembretes** das reuniões confirmadas que começam em breve.
3. Observe o status das reuniões mudando (ex.: *Agendada → Confirmação enviada*) e a coluna **Risco no-show**.

Também é possível usar **Sincronizar agenda** na lista e, nos **Detalhes** de uma reunião, **Enviar confirmação agora** / **Enviar lembrete agora** (cartão "Envio manual", somente Administrador). Cada envio fica no **Histórico da conversa**.

### 2. Resposta do cliente (fluxo de conversa)
A resposta do cliente entra pelo **webhook do WAHA** (`POST /webhooks/whatsapp`), com o telefone do cliente cadastrado na reunião. Em um ambiente real, o WAHA envia cada mensagem recebida para esse endereço (ver [WhatsApp via WAHA](#whatsapp-via-waha-whatsapp-http-api)).

Para demonstrar localmente sem o WAHA, envie ao webhook um payload no mesmo formato (o telefone deve corresponder ao do cliente de uma reunião ativa, em dígitos). Sem `Waha:HmacKey`, o webhook só aceita entregas em `Development`; em qualquer outro ambiente responde `403` (RG-CANAL.1). Para o exemplo abaixo, rode com `ASPNETCORE_ENVIRONMENT=Development` e `HmacKey` vazia:

```bash
curl -X POST http://localhost:5095/webhooks/whatsapp \
  -H "Content-Type: application/json" \
  -d '{"event":"message","payload":{"from":"5511999990001@c.us","fromMe":false,"body":"Sim, pode confirmar"}}'
```

Com `Waha:HmacKey` configurada, a entrega precisa do header `X-Webhook-Hmac` com o HMAC-SHA512 do corpo em hexadecimal minúsculo (senão a resposta é `403`):

```bash
SIG=$(printf '%s' "$BODY" | openssl dgst -sha512 -hmac "$HMAC_KEY" -hex | sed 's/^.* //')
curl -X POST http://localhost:5095/webhooks/whatsapp -H "Content-Type: application/json" -H "X-Webhook-Hmac: $SIG" -d "$BODY"
```

O endpoint responde `200` mesmo quando nenhuma reunião ativa casa com o telefone. Abra os **Detalhes** da reunião para ver a intenção detectada, a ação do agente e a resposta no **Histórico da conversa**.

Cenários para demonstrar (valor de `body`):

| Envie algo como…                 | O agente…                                                        |
|----------------------------------|------------------------------------------------------------------|
| `Sim, pode confirmar`            | confirma a reunião (status **Confirmada**)                       |
| `Preciso remarcar`               | propõe horários e fica **Reagendamento solicitado**              |
| `Pode ser a opção 1`             | efetiva o reagendamento (status **Reagendada**)                  |
| `Qual é o link da reunião?`      | responde a dúvida                                                |
| `Vou me atrasar uns 10 minutos`  | registra o aviso de atraso                                       |
| `Quero cancelar`                 | cancela e **notifica o implantador**                             |

Mensagens de voz seguem o mesmo caminho: o webhook recebe o evento com a mídia de áudio, baixa o arquivo do WAHA, transcreve (STT) e processa a transcrição como texto.

### 3. Limite de reagendamentos e escalonamento (RF09)
Peça para remarcar e escolha um horário **repetidas vezes** (`Preciso remarcar` → `opção 1`, e repita). Ao ultrapassar o limite de reagendamentos (padrão **3**), o agente **escala para um humano** (status **Aguardando implantador**) e **notifica o implantador**.

### 4. Notificações do implantador
Entre como **Implantador**. Na navbar, **Notificações** mostra um **contador de não-lidas**. Abra a página para ver os avisos de escalonamento/cancelamento, ir direto à reunião e marcar como lida.

### 5. Score de risco de no-show
Na lista e nos detalhes das reuniões, o badge **Risco no-show** (Baixo/Médio/Alto) resume a probabilidade de falta com base em heurística (status, reagendamentos, ausência de telefone, proximidade sem confirmação). Nos detalhes, os **fatores** que compõem a nota são listados.

---

## Configuração das chaves (integrações reais)

O arquivo [`.env.example`](.env.example) lista todas as variáveis de ambiente suportadas (`Secao__Chave`). O ASP.NET Core **não lê `.env` sozinho**: use-o como referência, com `docker run --env-file .env`, ou exportando as variáveis no shell. Localmente prefira `dotnet user-secrets`; no Azure use App Settings ([DEPLOY-AZURE.md](DEPLOY-AZURE.md)). O `.env` real é ignorado pelo git.

Todas as integrações são opcionais e configuradas nas seções do arquivo `src/MeetingAgent.Web/appsettings.json`, mostradas abaixo. **Seção vazia = fallback offline** (a aplicação continua funcionando sem a credencial).

Basta preencher a seção desejada no `appsettings.json` e rodar o projeto — nenhum passo adicional. Em produção, essas mesmas chaves podem ser definidas nas App Settings do Azure (ver [deploy-azure.md](deploy-azure.md)).

> Segurança: se o repositório for compartilhado ou público, não faça commit de segredos reais no `appsettings.json`.

### OpenAI (geração de mensagem e classificação de intenção)
```json
"OpenAI": {
  "ApiKey": "sk-...",
  "Model": "gpt-4o-mini"
}
```
- **Vazio →** mensagens por template e classificação de intenção por palavras-chave (determinístico).
- **Configurado →** geração e classificação por IA, com fallback automático em caso de erro.

### WhatsApp via WAHA (WhatsApp HTTP API)
```json
"Waha": {
  "BaseUrl": "http://localhost:3000",
  "ApiKey": "sua-chave-do-waha",
  "Session": "default",
  "HmacKey": "um-segredo-qualquer",
  "ResolveChatId": true
}
```
`Session` deve ser o nome da sessão iniciada no WAHA (padrão `default`; defina `Waha__Session` se a sua tiver outro nome, pois o envio usa esse valor).

Pré-requisito: uma instância do WAHA no ar com uma **sessão iniciada e QR escaneado** (WhatsApp Web). Segredos ficam fora do repositório (User Secrets em dev; variáveis de ambiente / App Settings em produção).

- **Envio (saída):** com `BaseUrl` + `ApiKey` preenchidos, o canal resolve o `chatId` pelo `GET /api/contacts/check-exists` (recomendado para números brasileiros, por causa do nono dígito) e envia por `POST /api/sendText`. Vazio → o canal registra a entrega em log (simulada), mantendo o fluxo (RNF07). `ResolveChatId: false` monta o `chatId` direto a partir dos dígitos, sem o check-exists.
- **Recebimento (webhook):** aponte o webhook da sessão do WAHA para `https://<seu-host>/webhooks/whatsapp`, assinando o evento `message` (via `WHATSAPP_HOOK_URL`/`WHATSAPP_HOOK_EVENTS` ou na config da sessão).
  - `HmacKey` (`WHATSAPP_HOOK_HMAC_KEY`): quando preenchido, a assinatura `X-Webhook-Hmac` (HMAC-SHA512) de cada entrega é validada. Vazio → a entrega é rejeitada com `403`, exceto em `Development` (demonstração local); fora dele, `Waha__HmacKey` é obrigatória para receber mensagens.
  - Mensagens próprias (`fromMe`) e de grupo são ignoradas; a resposta é roteada para a reunião ativa mais recente do cliente pelo telefone (comparação por dígitos).

### SMTP (e-mail ao cliente e ao implantador)
```json
"Smtp": {
  "Host": "smtp.seuprovedor.com",
  "Port": 587,
  "UseStartTls": true,
  "Username": "usuario",
  "Password": "senha",
  "FromAddress": "no-reply@suaempresa.com",
  "FromName": "MeetingAgent",
  "DefaultSubject": "Confirmação de reunião de implantação"
}
```
- **Vazio (`Host`/`FromAddress`) →** o canal de e-mail registra a entrega em log (simulada).

### Google Calendar (sincronização da agenda)
```json
"GoogleCalendar": {
  "ServiceAccountJsonPath": "C:/caminho/para/service-account.json",
  "ApplicationName": "MeetingAgent",
  "ImpersonateUsers": true
}
```
- Use uma **service account** com *domain-wide delegation* para ler a agenda de cada implantador (o e-mail do implantador é usado como `calendarId`).
- **Vazio →** a sincronização é ignorada (retorna agenda vazia), sem quebrar o fluxo.

### Parâmetros operacionais do agente
Seção `Agent` (ajustáveis): horário comercial, **máximo de reagendamentos** (`MaxConsecutiveReschedules`, padrão 3), quantidade de horários sugeridos, passo da busca de alternativas (`AlternativeSearchStepMinutes`, padrão 30), timeout sem resposta, minutos de antecedência do lembrete e intervalo do scheduler.

### Administração de usuários
```json
"UserAdmin": {
  "TemporaryPasswordLength": 12,
  "TemporaryPasswordTtlHours": 48,
  "PublicBaseUrl": "http://localhost:5095",
  "InitialAdminPassword": ""
}
```
- Senha temporária gerada automaticamente e **enviada por e-mail** (reaproveita o canal SMTP; offline cai no log). `PublicBaseUrl` é o endereço incluído no e-mail de credenciais.
- `InitialAdminPassword` é a senha do administrador inicial. Mantenha-a vazia no arquivo e informe o valor por User Secrets ou variável de ambiente (ver [Usuário inicial](#usuário-inicial)).

---

## Como o agente decide o canal

Prioriza **WhatsApp** quando o cliente tem telefone; caso contrário usa **e-mail**. A entrega real depende da configuração do canal correspondente (senão cai no fallback de log).

---

## Estrutura da solução

```
src/
  MeetingAgent.Domain           Entidades e regras (Meetings, Conversations, Clients, Notifications, Identity, Auditing, Repositories)
  MeetingAgent.Application      Casos de uso por área de regra (AI, Calendar, Conversations, Scheduling,
                                Messaging, Notifications, Risk, Users, Meetings, Common/Time)
  MeetingAgent.Infrastructure   EF Core (Persistence), OpenAI (AI), WhatsApp/SMTP (Messaging), Google Calendar,
                                Identity, Scheduling (hosted service), Time
  MeetingAgent.Web              MVC + Razor (Controllers, Views, Webhooks, Filters)
tests/
  MeetingAgent.Tests            Testes xUnit organizados por módulo: AI, Abstractions, Calendar, Clients, Common, Conversations, Meetings,
                                Messaging, Notifications, Persistence, Risk, Scheduling, Time, Users, Webhooks
docs/
  planos/                       Planos históricos de implementação (PLANO-RFxx-RFyy.md)
REGRAS-DE-NEGOCIO.md            Fonte canônica das regras de negócio
DEPLOY-AZURE.md                 Guia de deploy no Azure App Service
Dockerfile                      Imagem de container da aplicação web (não usada pelo deploy no Azure)
```

---

## Requisitos atendidos

### Funcionais

| Código   | Requisito                                   | Como é atendido                                                                                       | Status   |
|----------|---------------------------------------------|------------------------------------------------------------------------------------------------------|----------|
| RF01     | Sincronização da agenda (próximo dia útil)  | `CalendarSyncService.SyncNextBusinessDayAsync` + Google Calendar (ou fallback), gatilho manual e no scheduler | Completo |
| RF02     | Envio pelo canal do cliente                 | `MessageDispatcher` roteia WhatsApp/e-mail conforme o destinatário inferido                           | Completo |
| RF03     | Geração da mensagem de confirmação por IA   | `OpenAiMessageGenerator` (`gpt-4o-mini`) com fallback por template                                    | Completo |
| RF03.1   | Inferência do destinatário                  | `RecipientInferenceService` (telefone → WhatsApp, senão e-mail)                                       | Completo |
| RF05     | Classificação da intenção da resposta       | `OpenAiIntentClassifier` (saída estruturada) com fallback por palavras-chave                          | Completo |
| RF06     | Resposta ao cliente conforme a intenção     | `ConversationFlowService` + `ConversationReplyTemplates`                                              | Completo |
| RF07     | Sugestão de horários para reagendamento     | `SlotSuggestionService` (dias úteis) + `RescheduleChoiceInterpreter` (dois passos)                   | Completo |
| RF09     | Limite de reagendamentos consecutivos       | `Meeting.CanRescheduleAutomatically` (padrão 3) → escala para humano ao exceder                       | Completo |
| RF11     | Tratar cliente sem resposta                 | `NoResponseDispatchService` (varredura no scheduler) marca `NoResponse` após o timeout e notifica o implantador | Completo |
| RF14     | Lembrete antes da reunião (30 min)          | `ReminderDispatchService` + `MeetingSchedulerHostedService`                                           | Completo |
| —        | Notificação ao implantador (escalonamento/cancelamento/sem resposta) | `NotificationService`: painel in-app + e-mail em melhor esforço                | Completo |
| —        | Score de risco de no-show                   | `NoShowRiskService` (heurística), badge na lista e nos detalhes                                       | Completo |
| RF19     | Gerenciamento de usuários (admin)           | `UsersController` [Authorize Administrador]: listar/buscar, criar, editar, alterar perfil, ativar/desativar, excluir | Completo |
| RF20     | Criação de usuário + e-mail único           | `UserAdminService.CreateUserAsync` valida duplicado (nome, e-mail, perfil, status)                    | Completo |
| RF21     | Geração automática de senha segura          | `TemporaryPasswordGenerator` (aleatória, 4 categorias, tamanho configurável)                          | Completo |
| RF22     | Envio das credenciais por e-mail            | `UserCredentialsEmailTemplate` via canal de e-mail (nome, login, senha temp, URL, orientação)         | Completo |
| RF23     | Troca obrigatória no primeiro acesso        | `ForcePasswordChangeFilter` + `AccountController.ChangePassword`                                       | Completo |
| RF24     | Exclusão de usuário (com confirmação)       | `Delete` GET (tela de confirmação) + POST; salvaguarda de último administrador ativo                  | Completo |
| RF25     | Proteção contra revogar o próprio acesso    | Menu de ações esconde "Revogar" para o próprio usuário; bloqueio também no servidor                   | Completo |
| RF26     | Logout após excluir a própria conta         | Auto-exclusão → `SignOutAsync` → redireciona para o login                                             | Completo |
| RF27     | Leitura/extração de informações do evento   | `MeetingContextExtractor` (rótulos) e `OpenAiMeetingContextExtractor` (texto livre); `Meeting.Context` | Completo |
| RF28/RF29 | Contexto da reunião na conversa (dados reais) | `IMeetingQuestionResponder` responde data/implantador/objetivo/link a partir do contexto; sem inventar | Completo |
| RF30–RF32 | Reconhecimento e resposta a cumprimentos    | Intenção `Greeting`: `KeywordIntentClassifier`/`OpenAiIntentClassifier` + resposta natural sem reiniciar | Completo |
| RF33–RF36 | Envio manual (admin) + histórico            | `SendConfirmation`/`SendReminder` nos detalhes, `DispatchForMeetingAsync` + histórico por `MessageKind` | Completo |
| RF37     | Atualização das informações antes de usar   | `MeetingCalendarRefresher` relê o evento específico no envio manual; fallback mantém o estado (RNF07)  | Completo |
| RF38     | Extração estruturada do contexto            | `MeetingContext` (owned) preenchido a partir da descrição estruturada ou texto livre                  | Completo |
| RF39     | Tratamento de informação ausente            | Respostas reconhecem ausência de dado sem inventar (fallback determinístico + IA)                     | Completo |
| RF40     | Horário local como referência de negócio    | `IClock.LocalNow`/`ToLocal`/`ToUtc` (`SystemClock`, `TimeZoneId`); armazenamento em UTC, decisão e exibição em local | Completo |
| RF41/RF45 | Reagendamento por horário solicitado (prioridade) | `KeywordRescheduleRequestParser` + `ConversationFlowService` (horário explícito prevalece sobre a classificação fraca) | Completo |
| RF42     | Validação de disponibilidade no Calendar    | `MeetingReschedulingService.CheckAvailabilityAsync` + `AvailabilityService`                          | Completo |
| RF43     | Reagendamento automático no Google Calendar | `MeetingReschedulingService.TryRescheduleAsync` → `ICalendarProvider.UpdateEventScheduleAsync`        | Completo |
| RF44     | Horário indisponível: alternativa           | `AvailabilityService.FindAlternativeAsync` (mesmo dia, depois próximo dia útil; uma alternativa por vez) | Completo |
| RF46/RF47/RF50 | Fluxo padrão, confirmação após Calendar e consulta atualizada | `ConversationFlowService` (`FinalizeRescheduleAsync`) só confirma ao cliente após sucesso do Calendar | Completo |
| RF48/RF49 | Comunicação natural e concisa              | `ConversationReplyTemplates` e prompts de IA; respostas contextuais curtas                             | Completo |
| RF51–RF60 | Entrada por áudio (WhatsApp)               | `WhatsAppWebhookController` + `ISpeechToTextService` (`OpenAiSpeechToTextService`/`NullSpeechToTextService`) + `ConversationFlowService.ProcessInboundAudioReplyAsync`; `MessageKind.ClientAudio` | Completo |
| RF61     | Status da reunião como resultado efetivo    | `Meeting` (máquina de estados) + `DisplayLabels.ForStatus`/`StatusCss` (categorias de negócio)        | Completo |
| RF62/RF63 | Cancelamento sem reagendamento             | `ConversationFlowService.Cancel` (encerra o fluxo, sem sugerir horários) + notificação ao implantador | Completo |
| RF64/RF65/RF66 | Confirmação somente após sucesso do Calendar | `MeetingConfirmationService.TryConfirmAsync` → `ICalendarProvider.AcceptEventAsync`; falha mantém o status e registra o erro | Completo |
| RF67/RF70 | Dias úteis e horário comercial (09h–18h, duração completa) | `BusinessCalendar` (`IsBusinessDay`, `IsWithinBusinessHours`), `BusinessHourStart`/`BusinessHourEnd` | Completo |
| RF68/RF69/RF71/RF76 | Fim de semana e fora do expediente  | `MeetingReschedulingService` classifica `UnavailableReason`; `ConversationFlowService` + `ConversationReplyTemplates.WeekendNoBusiness`/`OutsideBusinessHoursReply` | Completo |
| RF72–RF75 | Rotina de confirmação pelo próximo dia útil | `BusinessCalendar.NextBusinessDay`, `ConfirmationDispatchService.DispatchForNextBusinessDayAsync`, `CalendarSyncService.SyncNextBusinessDayAsync`, `MeetingSchedulerHostedService` (sexta cobre segunda) | Completo |

### Não funcionais

| Código   | Requisito                          | Como é atendido                                                                       | Status   |
|----------|------------------------------------|---------------------------------------------------------------------------------------|----------|
| RNF07    | Resiliência / fallback             | IA, calendário e canais têm fallback determinístico; a demo roda offline              | Completo |
| RNF08    | Credenciais seguras                | Google via service account; segredos por configuração (fora do código)                | Completo |
| RNF09    | Parâmetros configuráveis           | Seção `Agent` (limites, janelas, horários, intervalo do scheduler)                    | Completo |
| RNF14    | Lembrete confiável                 | Agendamento determinístico via `IClock`, coberto por testes                            | Completo |
| RNF15    | Proteção de senhas                 | Hash do Identity (PBKDF2); senha temporária só exibida/enviada na criação             | Completo |
| RNF16    | Restrição de administração         | `[Authorize(Roles = Administrador)]`; Implantador recebe acesso negado                 | Completo |
| RNF17    | Validade da senha temporária       | `TemporaryPasswordExpiresAtUtc` (48h) checada no login; ação de reenvio reinicia o TTL | Completo |
| RNF18    | Integridade da sessão              | `SecurityStampValidator` (validação a cada requisição): conta excluída/desativada tem a sessão invalidada | Completo |
| RNF21    | Consistência de fuso horário       | Dias úteis, janelas de sincronização/confirmação e rotina diária calculados em `IClock.LocalNow` (não UTC) | Completo |

> **390 testes** (xUnit) cobrem as regras de negócio: domínio (`Meeting`), fluxo de conversa, reagendamento, horário comercial, rotina de confirmação e scheduler, intenção, extração de contexto, risco, sem resposta, lembretes, mensagens, assinatura HMAC do webhook, privacidade do áudio, parâmetros configuráveis, auditoria de acesso negado, administração de usuários, seed do administrador, notificações e geração de senha.

---

## Observações conhecidas

- `SQLitePCLRaw.lib.e_sqlite3` gera o aviso **NU1903** (vulnerabilidade). Desaparece ao migrar de SQLite para SQL Server.
- `GoogleCredential.FromFile` gera **CS0618** (obsoleto) no provider de calendário — não bloqueia.
- A entrada de mensagens do cliente é recebida de verdade pelo **webhook do WAHA** (`/webhooks/whatsapp`); a simulação pela tela de detalhes foi removida. O webhook de inbound de e-mail não faz parte deste MVP.
