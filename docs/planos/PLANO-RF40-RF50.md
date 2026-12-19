# Plano de Desenvolvimento — RF40 a RF50

Horário local da operação, reagendamento por horário solicitado, validação e atualização no Google Calendar, e estilo de comunicação conciso.

> Status: **implementado** na branch `feature/rf40-rf50-horario-local-e-reagendamento` (186 testes verdes). As regras estão em `REGRAS-DE-NEGOCIO.md` (fonte canônica, seções 2C, 3.2, 5.1–5.4, 10, 11, 13). Épicos A–E concluídos com TDD e commits por regra. Pendências conhecidas: extração de data/hora por IA (hoje só determinística — RNF07), exibição do fuso configurável nas telas administrativas e permissão de escrita da service account no Calendar (RNF08) para ativar RF43 em produção.

---

## 1. Objetivo

1. Passar a usar **horário local** da operação como referência de negócio, em vez de UTC (RF40).
2. Permitir reagendamento quando o cliente **informa diretamente** uma data/horário, com validação de disponibilidade real (RF41, RF45).
3. **Consultar** a agenda do implantador no Google Calendar antes de confirmar qualquer horário (RF42, RF50).
4. **Atualizar** o evento existente no Google Calendar e confirmar ao cliente **somente após o sucesso** (RF43, RF47).
5. Buscar **alternativa** (mesmo dia → dia seguinte) quando o horário solicitado está ocupado (RF44, RF46).
6. Comunicar-se de forma **natural, objetiva e concisa** (RF48, RF49).

---

## 2. Situação atual (base para a mudança)

- **Tempo é 100% UTC.** `IClock` expõe apenas `UtcNow` (`src\MeetingAgent.Application\Abstractions\IClock.cs`); `SystemClock` retorna `DateTime.UtcNow`. Não há `TimeZoneInfo` configurado. `Meeting.ScheduledAtUtc` é UTC. Não há fuso em `AgentOptions`.
- **Slots são criados em UTC 09:00.** `SlotSuggestionService` monta `new DateTime(..., BusinessHourStart, 0, 0, DateTimeKind.Utc)` (`SlotSuggestionService.cs:33`) — não converte para o fuso local.
- **Mensagens exibem o UTC cru.** `ConversationReplyTemplates` e `MeetingMessageTemplates` formatam `scheduledUtc:dd/MM HH:mm` diretamente, sem conversão de fuso.
- **Reagendamento só tem o Fluxo A.** `ConversationFlowService.StartReschedule` (linha 211) gera 3 slots algorítmicos; `HandleRescheduleChoice` (linha 183) interpreta ordinal/número/dia do mês (`RescheduleChoiceInterpreter`). **Não** há parsing de "amanhã às 16h".
- **Sem escrita no Calendar.** `ICalendarProvider` só tem `GetEventsAsync`/`GetEventAsync`; `GoogleCalendarProvider` usa escopo **`CalendarReadonly`** (`GoogleCalendarProvider.cs:27`). Não há atualização de evento nem consulta de disponibilidade/free-busy.
- **Confirmação antes do Calendar.** Hoje `meeting.ConfirmReschedule(chosen)` (linha 203) só altera a entidade em memória; nada é escrito no Calendar. Isso viola RF43/RF47 na regra nova.
- **`IntentClassificationResult`** só devolve `Intent` + `Confidence` — não carrega data/horário extraídos.
- **Templates verbosos.** `GreetingAck` e afins são mais longos que o exigido por RF48/RF49.

---

## 3. Escopo dividido em épicos

### Épico A — Horário local da operação (RF40, RG-TZ)

Base para todos os demais épicos (horário comercial, D-1, lembrete, disponibilidade, exibição).

**Application**
- `IClock` estendido: além de `UtcNow`, expor `DateTimeOffset Now` (horário local), `DateTime LocalNow`, `TimeZoneInfo TimeZone` e helpers `ToLocal(DateTime utc)` / `ToUtc(DateTime local)`. Manter `UtcNow` para persistência.
- `AgentOptions`: nova propriedade `TimeZoneId` (default `America/Sao_Paulo`) e `DefaultMeetingDurationMinutes` (default 60). (RNF09)

**Infrastructure**
- `SystemClock` recebe `IOptions<AgentOptions>`, resolve `TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId)` (ICU cross-platform no .NET 10; aceita IDs IANA no Windows) e converte UTC→local. Fallback para `TimeZoneInfo.Local` com log de aviso se o ID for inválido (RNF07).

**Aplicar o horário local nas decisões de negócio** (trocar `UtcNow` por `Now`/local onde a regra é de negócio, mantendo `...Utc` na persistência):
- `SlotSuggestionService` — montar os slots no horário comercial **local** e converter para UTC ao armazenar.
- `ConfirmationDispatchService.GetTomorrowWindowUtc` — "dia seguinte" calculado em local, janela convertida para UTC (RF01/RG03.1).
- `ReminderDispatchService` — janela de 30 min baseada no horário local (RF14) — o cálculo relativo já funciona, mas o "horário comercial" e a exibição usam local.
- `NoResponseDispatchService` — timeout relativo já é correto; validar exibição.
- `NoShowRiskService.ScoreProximity` — proximidade relativa, sem impacto de fuso, apenas revisão.
- **Formatação de mensagens** — `ConversationReplyTemplates` e `MeetingMessageTemplates` convertem `scheduledUtc` para local antes de formatar (`_clock.ToLocal(...)`), ou recebem já o horário local do chamador. Decisão: passar o horário **local** para os templates (mantê-los puros).

**Testes**
- `FakeClock` passa a aceitar `TimeZoneInfo` e expor `Now`/`LocalNow` coerentes.
- Slot gerado às 09:00 local corresponde ao UTC esperado (ex.: 12:00Z para America/Sao_Paulo).
- Mensagem exibe o horário local (14:00) quando `ScheduledAtUtc` é 17:00Z.
- Janela D-1 e lembrete calculados em local.

---

### Épico B — Extração de data/horário no reagendamento (RF41, RF45)

**Application**
- Novo Value Object `RescheduleRequest` (Application/Conversations): `DateOnly? Date`, `TimeOnly? Time`, `bool HasExplicitDateTime`.
- Novo contrato `IRescheduleRequestParser` com dois modos (padrão RNF07):
  - **determinístico** (fallback): reconhece "hoje", "amanhã", "depois de amanhã", dias da semana ("sexta", "quinta-feira"), "dia 11", e horários ("16h", "16:30", "às 10", "10 da manhã"), resolvendo a data absoluta a partir do **horário local** (RF40).
  - **IA** (Infra): extração estruturada via `Microsoft.Extensions.AI`/OpenAI quando configurado, com saída `{ date, time }`.
- Estender o resultado da classificação para transportar o `RescheduleRequest` quando `Intent == Reschedule` (novo campo opcional em `IntentClassificationResult`, ou parsing separado no `ConversationFlowService`). Decisão recomendada: **parser separado**, chamado quando a intenção é `Reschedule`, para não acoplar classificação e extração.

**Infrastructure**
- `OpenAiRescheduleRequestParser` (structured output) → fallback determinístico (RNF07). DI escolhe real vs fallback por `OpenAiOptions.IsConfigured`.

**Testes**
- "amanhã às 16h", "sexta às 10h", "dia 11 às 16", "pode ser hoje 15h" → data/hora corretas em horário local.
- "quero remarcar" (sem data/hora) → `HasExplicitDateTime == false` (cai no Fluxo A).
- Ambiguidade/sem hora → comportamento definido (assume início do horário comercial ou pede a hora).

---

### Épico C — Disponibilidade e escrita no Google Calendar (RF42, RF43)

**Application**
- `ICalendarProvider` ganha:
  - `Task<bool> IsSlotAvailableAsync(string calendarId, DateTimeOffset startUtc, DateTimeOffset endUtc, string? ignoreEventId, ct)` — conflito = existe evento sobreposto (ignorando o próprio evento em reagendamento).
  - `Task<CalendarEvent?> UpdateEventScheduleAsync(string calendarId, string externalEventId, DateTimeOffset startUtc, DateTimeOffset endUtc, ct)` — atualiza início/fim **preservando** os demais campos (patch), retornando o evento atualizado; `null`/exceção em falha (RF43/RF47).
- Novo `IAvailabilityService` (Application/Calendar): dado implantador, data/hora local e duração, valida **horário comercial** (RF07/RF40) + **conflito** no Calendar (RF42). Expõe também `FindAlternativeAsync` para RF44 (mesmo dia a partir do horário solicitado, em passos de `BusinessHourStart..BusinessHourEnd`; senão, primeiro horário livre do dia seguinte).

**Infrastructure**
- `GoogleCalendarProvider`: escopo passa de `CalendarReadonly` para **`CalendarService.Scope.Calendar`** (leitura + escrita) — impacto RNF08 (a service account precisa de permissão de escrita/`domain-wide delegation` de escrita). Implementar `IsSlotAvailableAsync` via `Events.List` na janela (reuso do mapeamento atual) e `UpdateEventScheduleAsync` via `Events.Patch`.
- Manter fallback offline: sem credenciais, o provider "no-op" já existente responde de forma determinística; o serviço de reagendamento aplica RG-REAG.4.

**Persistência**
- Sem migração nova nesta parte (o `ExternalCalendarEventId` já existe em `Meeting`).

**Testes**
- Disponibilidade: horário livre → `true`; sobreposto → `false`; fora do horário comercial → `false`; ignora o próprio evento.
- Alternativa: ocupado às 16h com 17h livre → sugere 17h (mesmo dia); dia cheio → primeiro horário do dia seguinte.
- Update: patch altera só início/fim; falha de API não lança para o fluxo (retorna erro tratável).

---

### Épico D — Orquestração do reagendamento (RF44, RF46, RF47, RF50; Fluxos A e B)

**Domain**
- `Meeting`: revisar `ConfirmReschedule` para deixar claro que a **atualização do Calendar acontece antes** (a entidade só transita para `Rescheduled` após sucesso). O domínio permanece sem I/O; a orquestração de Calendar fica na Application.

**Application — `ConversationFlowService`**
- Quando `Intent == Reschedule`: chamar `IRescheduleRequestParser`.
  - **Fluxo B** (`HasExplicitDateTime`): validar disponibilidade (RF42/RF50) → se disponível, `UpdateEventScheduleAsync` (RF43) → em sucesso, `meeting.ConfirmReschedule(local→utc)` e confirmar (RF47); se indisponível, `FindAlternativeAsync` (RF44) e oferecer **uma** alternativa (sem confirmar); se o Calendar falhar, mensagem de falha (RF47) e, quando aplicável, escalar (RG-REAG.4).
  - **Fluxo A** (sem data/hora): manter proposta de 3 slots, mas **filtrados por disponibilidade** (RF07/RF46); na escolha (`HandleRescheduleChoice`), **revalidar** (RF50) e `UpdateEventScheduleAsync` (RF43) antes de confirmar.
- Respeitar RF09 (limite) em ambos os fluxos antes de qualquer proposta/validação.
- Registrar histórico/`MessageKind.Reschedule` e auditoria como hoje.

**Application — templates**
- `ConversationReplyTemplates`: novas mensagens concisas para "consultando disponibilidade", "horário confirmado após Calendar", "indisponível + alternativa", "falha ao reagendar" (RF44/RF47/RF48/RF49). Reutilizar `RescheduleConfirmed` recebendo horário **local**.

**Testes (comportamentais, TDD)**
- Fluxo B disponível → atualiza Calendar → confirma (`Rescheduled`).
- Fluxo B indisponível mesmo dia → oferece 17h; dia cheio → oferece dia seguinte.
- Fluxo B com Calendar em falha → não confirma; mensagem de verificação; sem transição.
- Fluxo A com slots filtrados por disponibilidade; revalidação na escolha.
- RF45: após 3 sugestões, cliente pede horário específico disponível → reagenda no solicitado.
- RF09: excedido o limite → escala e notifica.
- RG-REAG.4: sem Calendar configurado, Fluxo B não confirma.

---

### Épico E — Estilo de comunicação (RF48, RF49, RG-COM)

**Application**
- Encurtar `ConversationReplyTemplates` (ex.: `GreetingAck` → *"Oi, {nome}! Tudo bem? 😊"*), remover excesso de cortesia e emojis, manter uma ação por resposta.
- Revisar o prompt do respondedor de perguntas (`IMeetingQuestionResponder`) e do gerador de mensagens para instruir concisão e objetividade (RF48/RF49), preservando "não inventar" (RG-CTX.1/RF29).

**Testes**
- Respostas curtas para perguntas diretas ("Qual o horário?" → "Amanhã, às 14h.").
- Ausência de marcadores/excesso de emojis (mantém RG03.3).

---

## 4. Decisões propostas (confirmar antes de codar)

1. **Armazenamento continua em UTC** (`...Utc`), com conversão para local nas decisões e na exibição (RF40 permite explicitamente). Sem migração de dados.
2. **Fuso padrão `America/Sao_Paulo`**, configurável via `AgentOptions.TimeZoneId` (RG-TZ.2).
3. **Escopo do Google Calendar passa a read-write** (`Scope.Calendar`) para permitir RF43. Requer ajuste de permissão da service account (RNF08).
4. **Extração de data/hora por parser dedicado** (determinístico + IA), separado da classificação de intenção, para manter responsabilidades isoladas (SRP).
5. **Disponibilidade via `Events.List`** (janela + sobreposição), não Free/Busy API — mais simples e reaproveita o mapeamento atual (YAGNI).
6. **Fluxo A também valida disponibilidade** (RF46): os 3 slots passam a ser filtrados por disponibilidade e revalidados na escolha.
7. **Offline (RNF07):** Fluxo A degrada para sugestão determinística; Fluxo B não confirma sem Calendar (RG-REAG.4).

---

## 5. Impactos e riscos

- **Segurança/credenciais (RNF08):** escrita no Calendar exige permissão de escrita da service account. Sem isso, RF43 fica indisponível e o sistema recorre a RG-REAG.4.
- **Fuso horário no deploy:** o container precisa dos dados de fuso (ICU). Validar em ECS Fargate (`America/Sao_Paulo`).
- **Amplo alcance do RF40:** troca de `UtcNow`→local em vários serviços; risco de regressão nas janelas (D-1, lembrete, no-response). Mitigar com testes de fuso determinísticos (`FakeClock` com `TimeZoneInfo`).
- **Custo/latência de IA** na extração de data/hora; mitigado por parser determinístico como fallback e caminho rápido para mensagens sem intenção de reagendar.
- **RF47 é uma inversão de ordem:** hoje confirma-se antes de tocar no Calendar; passa a confirmar **depois** do sucesso. Cobrir o caminho de falha com teste (nunca confirmação falsa).
- **Sem quebra de contrato de enum:** `IntentType` não muda; mudanças são aditivas (novo VO, novos métodos de provider, novo campo opcional).

---

## 6. Ordem de execução sugerida (TDD)

1. **Épico A (horário local)** — base para horário comercial, D-1, lembrete, disponibilidade e exibição.
2. **Épico C (disponibilidade + escrita no Calendar)** — capacidade técnica que o reagendamento consome.
3. **Épico B (extração de data/hora)** — insumo do Fluxo B.
4. **Épico D (orquestração dos fluxos A e B)** — reúne A + B + C, aplica RF44/RF46/RF47/RF50.
5. **Épico E (estilo)** — refina as mensagens de todos os fluxos.

Cada épico: escrever testes primeiro (Red), implementar o mínimo (Green), refatorar. Commits pequenos por regra, sem coautoria de IA. PR ao final da branch `feature/rf40-rf50-horario-local-e-reagendamento`.
