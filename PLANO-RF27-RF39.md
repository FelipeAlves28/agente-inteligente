# Plano de Desenvolvimento — RF27 a RF39

Contexto da reunião, conversa contextual, cumprimentos e envio manual da confirmação.

> Status: **implementado** na branch `docs/rf27-rf39-contexto-reuniao-e-envio-manual` (97 testes verdes). As regras estão em `REGRAS-DE-NEGOCIO.md` (fonte canônica) e refletidas no `README.md`. Este documento é mantido como registro da proposta e das decisões.
>
> RF37 (releitura ao vivo): o envio manual faz **fetch do evento específico** no Calendar antes de gerar a mensagem, via `IMeetingCalendarRefresher` (`ICalendarProvider.GetEventAsync` + `IImplanterDirectory.GetImplanterAsync`), com fallback determinístico offline (RNF07).

---

## 1. Objetivo

Evoluir o agente para:

1. Extrair um **contexto estruturado** da descrição do evento do Google Calendar (RF27, RF37, RF38).
2. Responder perguntas do cliente com base em **dados reais** desse contexto, sem inventar (RF28, RF29, RF39).
3. Reconhecer e responder **cumprimentos** naturalmente, preservando o contexto da conversa (RF30, RF31, RF32).
4. Permitir o **envio manual** da confirmação pelo Administrador, com **histórico de envios** tipado (RF33, RF34, RF35, RF36).

O agente passa a operar sobre **dois contextos**: o **contexto da reunião** (Calendar/sistema) e o **contexto conversacional** (histórico de interações).

---

## 2. Situação atual (base para a mudança)

- A **descrição** do evento é lida pelo `GoogleCalendarProvider` (`CalendarEvent.Description`), mas **não é persistida nem usada** — a sincronização grava apenas `Title`, `ScheduledAtUtc` e `MeetingLink` na `Meeting`.
- `MessageGenerationContext` cobre nome/empresa/implantador/data/tipo/link, mas **não** representante, objetivo textual livre nem observações.
- `IntentType` tem 6 valores (`Confirm`, `Reschedule`, `Cancel`, `Question`, `DelayNotice`, `NotUnderstood`). **Não existe `Greeting`** — cumprimentos caem em `NotUnderstood`.
- `Question` responde apenas com o link (ou "vou verificar"). Não consulta data/implantador/objetivo.
- Não há ação de **envio manual** por reunião — só a rotina automática (`RunRoutine`) e o `Sync`.
- `Message` registra `Direction`, `Intent` e `ActionTaken`, mas **não** classifica a origem (automático/manual/lembrete/reagendamento/resposta).

---

## 3. Escopo dividido em épicos

### Épico A — Contexto da reunião (RF27, RF37, RF38, RG-CTX)

Persistir a descrição do evento e derivar um contexto estruturado, mantendo-o atualizado a cada sincronização.

**Domain**
- Novo Value Object `MeetingContext` (imutável): `ClientName`, `CompanyName`, `RepresentativeName`, `ImplanterName`, `StartUtc`, `EndUtc`, `MeetingLink`, `Objective`, `Observations` (lista), `AdditionalNotes`. Campos ausentes ficam nulos/vazios (RG-CTX.1).
- `Meeting`: nova propriedade `Description` (texto bruto do evento) e `Context` (`MeetingContext`), com método de atualização coeso (ex.: `UpdateFromCalendar(...)`) que aplica RF37 na sincronização.

**Application**
- `CalendarEvent` já expõe `Description` e `EndUtc`/`StartUtc`; propagar para o upsert em `CalendarSyncService` (hoje descarta a descrição).
- Novo contrato `IMeetingContextExtractor` em `Application/AI` com dois modos:
  - determinístico (fallback RNF07): parser de descrição **estruturada** (`Rótulo: valor`) e heurística simples para texto livre;
  - IA (Infra): extração via `Microsoft.Extensions.AI` com saída estruturada.
- `MessageGenerationContext` estendido com objetivo/observações/representante (compatível com `TemplateMessageGenerator` e `OpenAiMessageGenerator`).

**Infrastructure**
- `OpenAiMeetingContextExtractor` (structured output) com `try/catch` → fallback determinístico (RNF07). DI escolhe real vs fallback por `OpenAiOptions.IsConfigured`.

**Persistência**
- Migração: coluna `Description` (TEXT) na `Meetings` e `MeetingContext` como colunas *owned* ou uma coluna JSON (`ValueConverter`). Recomendação: **owned entity** (evita JSON opaco e permite consulta).

**Testes**
- Parser estruturado (todos os rótulos), parser de texto livre (extrai empresa/implantador/assunto), campo ausente permanece vazio (RF39/RG-CTX.1), atualização na ressincronização (RF37).

---

### Épico B — Conversa contextual + cumprimentos (RF28, RF29, RF30, RF31, RF32, RF39)

**Domain**
- `IntentType.Greeting = 6` (acrescentado ao fim para **não** renumerar valores persistidos).

**Application**
- `KeywordIntentClassifier`: reconhecer saudações (Oi/Olá/Oie/Oiee/Bom dia/Boa tarde/Boa noite/Tudo bem/Opa/E aí…) como `Greeting`, com prioridade adequada (uma saudação seguida de pergunta — "Oi! Qual a data?" — deve resolver para `Question`, não `Greeting`).
- `OpenAiIntentClassifier`: incluir `Greeting` no prompt/enum de saída.
- Novo `IMeetingQuestionResponder` (Application) que, dado o **contexto da reunião** + a pergunta, produz resposta **fundamentada**:
  - determinístico (fallback): mapeia palavra-chave → campo (data, horário, implantador, objetivo, link) e devolve o valor; se ausente, devolve o texto natural de "não encontrei" (RF29/RF39);
  - IA (Infra): resposta natural fundamentada apenas no contexto (proibido inventar).
- `ConversationFlowService`:
  - roteia `Greeting` para uma resposta amigável (`ConversationReplyTemplates`) **sem** alterar `MeetingStatus` e **sem** reiniciar o contexto (RF31/RF32/RG-SAUD.1);
  - roteia `Question` para o `IMeetingQuestionResponder` (RF28/RF29), substituindo a resposta "só link" atual.

**Infrastructure**
- `OpenAiMeetingQuestionResponder` com fallback determinístico (RNF07).

**Testes**
- Cumprimentos variados → `Greeting`; "Oi! Qual a data?" → `Question`; resposta a data/implantador/objetivo/link a partir do contexto; pergunta sobre dado inexistente → mensagem natural de ausência; saudação não muda status nem apaga histórico.

---

### Épico C — Envio manual + histórico (RF33, RF34, RF35, RF36)

**Domain**
- Enum `MessageKind` (ou `MessageOrigin`): `AutomaticConfirmation`, `ManualConfirmation`, `Reminder`, `Reschedule`, `ClientReply`. `Message` recebe `Kind`.

**Application**
- `ConfirmationDispatchService`: novo `DispatchForMeetingAsync(meetingId)` que executa o fluxo RF34 para **uma** reunião (ressincroniza RF37 → extrai contexto RF27/RF38 → infere destinatário RF03.1 → gera por IA RF03 → envia → registra `ManualConfirmation`). Retorno tipado (`Sucesso`/`Falha`) para RF35.
- `ReminderDispatchService`: novo `DispatchReminderForMeetingAsync(meetingId)` (envio manual do **lembrete**, registra `Reminder`, retorno tipado). O envio manual do lembrete não depende da janela dos 30 min.
- Os serviços de confirmação/lembrete/reagendamento passam a marcar o `MessageKind` correspondente (RF36).

**Web**
- `MeetingsController.SendConfirmation` e `MeetingsController.SendReminder` (POST, `[Authorize(Roles = Administrador)]`, antiforgery).
- `Details.cshtml`: botões **"Enviar confirmação agora"** e **"Enviar lembrete agora"** (viram **"Reenviar…"** após sucesso — RF35), indicação de envio automático prévio, e o **Histórico** passa a exibir o tipo do evento (RF36) com rótulos em `DisplayLabels`.

**Persistência**
- Migração: coluna `Kind` (INTEGER) em `Messages`. Histórico existente assume um valor padrão coerente.

**Testes**
- `DispatchForMeetingAsync`/`DispatchReminderForMeetingAsync` geram e registram o `MessageKind` correto e retornam sucesso; falha de canal retorna erro (RF35); histórico diferencia os cinco tipos (RF36); ação negada para não-administrador (RNF16).

---

## 4. Decisões confirmadas

1. **Persistência do contexto:** *owned entity* `MeetingContext` (não JSON opaco).
2. **Objetivo da reunião:** **reutilizar** `Meeting.Title`/`MeetingType` — sem campo `Objective` dedicado.
3. **Resposta a perguntas (RF28):** **IA fundamentada** quando `OpenAI` estiver configurado, com fallback determinístico offline (RNF07).
4. **Escopo do envio manual:** confirmação **e lembrete** — ambos com envio manual, controle de estado (RF35) e histórico tipado (RF36).

---

## 5. Impactos e riscos

- **Migrações de banco** (Meeting: `Description` + contexto; Message: `Kind`). Compatível com o SQLite de desenvolvimento; dados existentes recebem defaults.
- **Custo/latência de IA** ao responder perguntas em tempo real. Mitigação: contexto estruturado em cache atualizado na sincronização (RF37) e fallback determinístico (RNF07).
- **RNF07 preservado:** toda nova integração externa (extrator e respondedor) tem caminho determinístico; a demo continua rodando offline.
- **Sem quebra de contrato de enum:** `Greeting` e `MessageKind` são acrescentados ao fim.

---

## 6. Ordem de execução sugerida (TDD)

1. Épico A (contexto) — base para B e C.
2. Épico B (conversa/cumprimentos) — consome o contexto.
3. Épico C (envio manual/histórico) — reúne A + geração + registro.

Cada épico: escrever testes primeiro (Red), implementar o mínimo (Green), refatorar. Commits pequenos por regra, sem coautoria de IA. PR ao final da branch `docs/rf27-rf39-contexto-reuniao-e-envio-manual` (ou branch de feature derivada para a implementação).
