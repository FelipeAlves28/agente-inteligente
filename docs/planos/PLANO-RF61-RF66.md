# Plano de Desenvolvimento — RF61 a RF66 (+ ajuste do RF06)

Status da reunião como **resultado efetivo** da operação, confirmação **somente após sucesso** da operação no Google Calendar, cancelamento sem reagendamento e consistência entre intenção da IA e status final.

> Status: **implementado** na branch `feature/rf61-rf66-status-confirmacao-cancelamento` (já integrada ao histórico principal). As regras já estão em `REGRAS-DE-NEGOCIO.md` (fonte canônica: glossário "Status da reunião", seções 3.3, 4 (RF06 revisado), 4.3, 7 (RG-NOTIF), 11 e 13). Cada épico deve seguir TDD (Red → Green → Refactor) com commits pequenos por regra, sem coautoria de IA.

---

## 1. Objetivo

1. Apresentar o status como o **resultado efetivo** da operação, nunca apenas a intenção detectada pela IA (RF61, RF66).
2. Confirmar a reunião (`Confirmed`) **somente após** o sucesso da operação de confirmação no Google Calendar — RSVP `accepted` (RF64); ajustar o RF06 para essa ordem.
3. Em erro na operação de confirmação: **manter Agendada**, registrar o erro, permitir nova tentativa e notificar (RF65). Sem status "Erro" (RG-STATUS.1).
4. Cancelamento sem reagendamento: encerrar o fluxo, **não** sugerir horários, notificar o implantador e orientá-lo a contatar o cliente diretamente (RF62, RF63).
5. Reconciliar RF64/RF65 com o fallback offline (RNF07): sem Calendar configurado, confirmação é sucesso determinístico (RG-STATUS.2).

---

## 2. Situação atual (base para a mudança)

- **Confirmação não toca no Calendar.** `ConversationFlowService.Confirm` (`ConversationFlowService.cs:505`) apenas chama `meeting.Confirm()` (`Meeting.cs:106`), que seta `Status = Confirmed` em memória. Não há operação de Calendar nem validação de sucesso — viola RF64/RF65/RF66 na regra nova.
- **`ICalendarProvider`** expõe `GetEventsAsync`, `GetEventAsync` e `UpdateEventScheduleAsync` (`ICalendarProvider.cs`). **Não** há operação para atualizar o `responseStatus` de um participante (RSVP). O `GoogleCalendarProvider` já usa escopo de escrita (`Scope.Calendar`, herdado do RF43) e o `NullCalendarProvider` é o fallback offline (RNF07).
- **Cancelamento** já é tratado com prioridade e em qualquer estado (`ConversationFlowService.cs:256`), **não** oferece horários (é resolvido antes do parsing de reagendamento) e já notifica `ClientCancelled` (`NotifyImplanterIfNeededAsync`, linha 223). Falta apenas a **mensagem ao implantador orientando o contato direto** (RF62) e a confirmação explícita de que RF63 está coberto por teste.
- **Notificações/auditoria.** `NotificationReason` = `EscalatedToHuman | ClientCancelled | ClientNoResponse` (`NotificationReason.cs`). `AuditActions` tem `ConversationConfirmed`, `ConversationCancelled`, etc. (`AuditActions.cs`). Não há motivo/ação para **falha de confirmação**.
- **UI de status.** `DisplayLabels.StatusCss` (`DisplayLabels.cs:22`) mapeia `Scheduled → bg-secondary` (cinza), não 🟡. Não há agrupamento nas 4 categorias de negócio do RF61.
- **Máquina de estados.** `Meeting.Confirm()` não tem pré-condição de operação externa; a ordem "operação → sucesso → status" precisa ser garantida na Application, mantendo o domínio sem I/O.

---

## 3. Escopo dividido em épicos

### Épico A — Operação de confirmação no Google Calendar (RF64, RG-STATUS.2)

**Application**
- `ICalendarProvider` ganha:
  - `Task<bool> AcceptEventAsync(string calendarId, string externalEventId, string attendeeEmail, CancellationToken ct)` — marca o `responseStatus` do participante como `accepted` (RSVP). Retorna `true` em sucesso; `false`/exceção tratada em falha (RF65/RNF07).
  - Alternativa de nomeação: `ConfirmAttendanceAsync`. Manter o verbo do domínio ubíquo (confirmar presença).
- Novo `IMeetingConfirmationService` (Application/Conversations), espelhando `IMeetingReschedulingService`:
  - `Task<ConfirmationOutcome> TryConfirmAsync(Meeting meeting, CancellationToken ct)`.
  - `enum ConfirmationOutcomeKind { Confirmed, CalendarFailed }` e `record ConfirmationOutcome(ConfirmationOutcomeKind Kind)`.
  - Regra: sem `ExternalCalendarEventId` **ou** sem `CalendarId` do implantador → **sucesso determinístico** (offline, RG-STATUS.2) → `meeting.Confirm()` → `Confirmed`. Com Calendar configurado → `AcceptEventAsync`; sucesso → `meeting.Confirm()` → `Confirmed`; falha → `CalendarFailed` (não altera status).
  - Reusa `IImplanterDirectory.GetImplanterAsync` para resolver `calendarId`/e-mail do participante (mesmo padrão do `MeetingReschedulingService.ResolveCalendarIdAsync`).

**Infrastructure**
- `GoogleCalendarProvider.AcceptEventAsync` via `Events.Patch` no participante (localiza o attendee pelo e-mail; seta `ResponseStatus = "accepted"`). Sem credenciais, cai no `NullCalendarProvider` (retorna sucesso determinístico → offline).
- `NullCalendarProvider.AcceptEventAsync` retorna `true` (RNF07/RG-STATUS.2).

**Testes**
- Calendar disponível e patch OK → `Confirmed`.
- Calendar disponível e patch falha (retorna false/exceção) → `CalendarFailed`, status inalterado.
- Sem evento vinculado / offline → `Confirmed` (sucesso determinístico).
- `AcceptEventAsync` localiza o attendee correto e seta `accepted`; erro de API não vaza para o fluxo.

---

### Épico B — Confirmação após sucesso no fluxo de conversa (RF06 revisado, RF64, RF65, RF66)

**Application — `ConversationFlowService`**
- Trocar o `Confirm(meeting)` estático (linha 505) por um `ConfirmAsync(meeting, ct)` que chama `IMeetingConfirmationService.TryConfirmAsync` e mapeia o resultado:
  - `Confirmed` → `FlowOutcome(ConfirmationAck, "Cliente confirmou presença", ConversationConfirmed)` (status 🟢).
  - `CalendarFailed` → **não** confirma; `FlowOutcome(ConfirmationFailed template, "Falha ao registrar a confirmação no Calendar", ConversationConfirmationFailed)`; status permanece Agendada (🟡); permite nova tentativa (o cliente pode reenviar "confirmo"); dispara notificação (Épico C).
- Ajustar as duas chamadas de `Confirm`:
  - `HandleAsync` (linha 291/292) `if (intent == IntentType.Confirm) return await ConfirmAsync(...)`.
  - `HandleSlotChoiceAsync` (linha 382): o "sim" que finaliza um **reagendamento** continua no fluxo de reschedule (não é confirmação de reunião) — **não** alterar esse ramo.
- Mensagem de falha: novo template `ConversationReplyTemplates.ConfirmationFailed()` — conciso (RF48/RF49), ex.: *"Tive um problema ao registrar sua confirmação. Já estou verificando e te retorno."* (o cliente **não** recebe confirmação falsa — RF66/RF47-análogo).

**Testes (comportamentais, TDD)**
- `Confirm` + Calendar OK → `Confirmed`, resposta de agradecimento, auditoria `ConversationConfirmed`.
- `Confirm` + Calendar falha → status **inalterado** (Agendada), template de falha, auditoria `ConversationConfirmationFailed`, **sem** `Confirmed`.
- Reenvio após falha → nova tentativa; se OK, `Confirmed` (RF65 "permitir nova tentativa").
- Offline (sem Calendar) → `Confirmed` (RG-STATUS.2), sem regressão dos testes atuais de confirmação.
- RF66: intenção `Confirm` com Calendar em erro **não** produz `Confirmed` (intenção ≠ status).

---

### Épico C — Notificação e auditoria da falha de confirmação (RF65)

**Domain**
- `NotificationReason` ganha `ConfirmationFailed`.
- `AuditActions` ganha `ConversationConfirmationFailed = "conversation.confirmation.failed"`.

**Application — `ConversationFlowService.NotifyImplanterIfNeededAsync`**
- Adicionar o mapeamento `AuditActions.ConversationConfirmationFailed => NotificationReason.ConfirmationFailed`.

**Web**
- `DisplayLabels.ForReason` ganha `ConfirmationFailed => "Falha ao confirmar"`.

**Testes**
- Falha de confirmação gera notificação `ConfirmationFailed` ao implantador (painel + e-mail melhor esforço — RG-NOTIF.1) e registra auditoria.
- O registro da tentativa aparece no histórico da conversa (RF65).

---

### Épico D — Cancelamento sem reagendamento (RF62, RF63, RG-CANCEL)

**Application — `ConversationFlowService.Cancel`**
- Manter a prioridade e o encerramento do fluxo (linha 256 + 514). Ajustar o resumo/ação da notificação para orientar o **contato direto** com o cliente (RF62). A mensagem persistida da notificação (`ActionSummary`) passa a incluir: *"O cliente cancelou a reunião e não solicitou reagendamento. É necessário entrar em contato diretamente com o cliente."*
- Garantir (por teste) que o cancelamento **não** dispara `StartRescheduleAsync` nem apresenta os três horários (RF63) — já é o comportamento atual, formalizar em teste de regressão.

**Testes**
- `Cancel` → status `Cancelled` (🔴), notificação `ClientCancelled` com a orientação de contato direto (RF62).
- `Cancel` → **nenhuma** proposta de horários é enviada (RF63); fluxo encerrado.
- Reunião já `Cancelled` → apenas informa (RG06.2), sem nova ação.

---

### Épico E — Status como resultado efetivo na UI (RF61, RF66)

**Web — `DisplayLabels`**
- Ajustar `StatusCss` para as cores das categorias de negócio do RF61: `Confirmed` → verde (🟢); `Cancelled` → vermelho (🔴); `RescheduleRequested`/`Rescheduled` → laranja/amarelo-escuro (🟠); `Scheduled`/`ConfirmationSent`/`AwaitingHuman`/`NoResponse` → amarelo (🟡). Remover o cinza (`bg-secondary`) do estado Agendada.
- (Opcional, YAGNI) Helper de **categoria de negócio** `ForStatusCategory(MeetingStatus)` retornando "Agendada/Confirmada/Reagendamento solicitado/Cancelada" caso a tela precise exibir o rótulo agrupado do RF61 além do rótulo técnico.

**Testes**
- Mapeamento status → cor cobre as 4 categorias (teste simples de `StatusCss`).

---

## 4. Decisões (já validadas)

1. **Operação de confirmação = RSVP `accepted`** no evento do Google Calendar (não patch de título/descrição, não apenas releitura). Reusa o escopo de escrita já adotado no RF43.
2. **Reconciliação com RNF07:** com Calendar configurado, `Confirmed` exige sucesso da escrita; **erro** mantém Agendada (RF65); **sem** Calendar configurado, sucesso determinístico (RG-STATUS.2). Nunca confirma quando uma operação configurada falhou.
3. **Sem status "Erro":** não adicionar `MeetingStatus.Error`. Falhas viram auditoria/histórico + notificação, mantendo o status real (RG-STATUS.1). A categoria "Erro" do rascunho do RF61 foi **removida** da lista de status.
4. **Domínio sem I/O:** `Meeting.Confirm()` permanece puro; a orquestração (operação → validação → `Confirm()`) fica na Application (`IMeetingConfirmationService`), espelhando o `IMeetingReschedulingService`.
5. **Cancelamento** já satisfaz RF62/RF63 no essencial; a mudança é aditiva (mensagem de contato direto) + testes de regressão.

---

## 5. Impactos e riscos

- **Regressão nos testes de confirmação existentes:** hoje `Confirm` é síncrono e sempre confirma. Passa a depender de `IMeetingConfirmationService`. Mitigar garantindo o **sucesso determinístico offline** (a maioria dos testes roda sem Calendar) e cobrindo o novo caminho de falha.
- **Credenciais/escopo (RNF08):** o RSVP exige permissão de escrita da service account (já necessária pelo RF43). Sem isso, o caminho recai no offline (RG-STATUS.2).
- **Semântica do RSVP:** definir **qual participante** tem o `responseStatus` alterado (implantador dono da agenda vs. cliente). Recomendação: o participante correspondente ao `calendarId` consultado (a própria agenda do implantador). Validar com um evento real antes de fechar o Épico A.
- **Contrato aditivo:** `NotificationReason` e `AuditActions` ganham membros novos (aditivo, sem quebra). `ICalendarProvider` ganha um método novo — atualizar `NullCalendarProvider` e o `FakeCalendarProvider` dos testes.
- **UI:** mudança de cor do estado Agendada (cinza → amarelo) é visual; sem impacto funcional.

---

## 6. Ordem de execução sugerida (TDD)

1. **Épico A** — operação de confirmação (RSVP) + `IMeetingConfirmationService` com fallback offline. Base técnica.
2. **Épico B** — `ConfirmAsync` no fluxo de conversa (RF06/RF64/RF65/RF66), consumindo o Épico A.
3. **Épico C** — notificação e auditoria da falha de confirmação (RF65).
4. **Épico D** — cancelamento sem reagendamento (RF62/RF63): mensagem de contato direto + testes de regressão.
5. **Épico E** — cores/categorias de status na UI (RF61/RF66).

Cada épico: escrever os testes primeiro (Red), implementar o mínimo (Green), refatorar. Commits pequenos por regra. PR ao final da branch `feature/rf61-rf66-status-confirmacao-cancelamento`.
