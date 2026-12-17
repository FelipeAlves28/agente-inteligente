# Plano de Desenvolvimento — RF67 a RF76 (+ RNF21)

Dias úteis e **horário de atendimento** (segunda a sexta, 09:00–18:00, horário local) como base única de agendamento, reagendamento e da **rotina de confirmação por próximo dia útil** (segunda tratada na sexta), com mensagens naturais para fim de semana e fora de expediente.

> Status: **implementado** na branch `feature/rf67-rf76-horario-comercial` (integrada via merge). As regras já estão em `REGRAS-DE-NEGOCIO.md` (fonte canônica: glossário "Dia útil"/"Horário comercial"/"Próximo dia útil"; seções 2D (RF67/RG-EXP), 3.4 (RF72–RF75/RG-CONF), 5.5 (RF68/RF69/RF70/RF71/RF76/RG-EXP.4), RNF21 e a tabela da seção 13). Cada épico segue TDD (Red → Green → Refactor), com commits pequenos por regra e sem coautoria de IA.

---

## 1. Objetivo

1. Centralizar "dia útil", "horário comercial" e "próximo dia útil" num único componente reutilizável, eliminando a duplicação atual (RF67, RG-EXP.1, RG-EXP.2).
2. Fazer a **rotina de confirmação** e a **sincronização da agenda** trabalharem com **próximo dia útil** em horário local, de modo que reuniões de segunda sejam confirmadas na sexta e o domingo nunca seja usado como gatilho (RF72, RF73, RF74, RF75, RG-CONF, RNF21).
3. Distinguir, no reagendamento, o **motivo** da recusa de um horário — fim de semana, fora de expediente ou conflito — e responder com mensagens curtas e naturais (RF68, RF69, RF71, RF76, RG-EXP.4).
4. Garantir a validação completa do horário solicitado, incluindo a **duração** dentro do expediente (RF70), com testes explícitos.
5. Fechar a inconsistência de fuso na sincronização (hoje em UTC), alinhando tudo ao horário local (RNF21).

---

## 2. Situação atual (base para a mudança)

- **Validação de horário comercial já existe, mas duplicada.** `AvailabilityService.IsWithinBusinessHours` (`AvailabilityService.cs:130`) rejeita sábado/domingo e exige início ≥ `BusinessHourStart` e fim (início + duração) ≤ `BusinessHourEnd` — logo **RF67 e RF70 já estão cobertos no núcleo** (o exemplo 17:30+1h=18:30 já retorna `false`). O salto de fim de semana também aparece em `FindAlternativeAsync`/`FindInDayAsync` (`AvailabilityService.cs:62,79`) e em `SlotSuggestionService.SuggestNextSlots` (`SlotSuggestionService.cs:40`). São **três locais** com a mesma regra de calendário — candidato a extração (SRP/DRY).
- **Rotina de confirmação usa D+1 fixo.** `ConfirmationDispatchService.GetTomorrowWindowUtc` (`ConfirmationDispatchService.cs:117`) calcula `LocalNow.Date.AddDays(1)`. Na sexta olha o sábado (vazio); no domingo olharia a segunda → confirmação de reunião de segunda cairia **no domingo**. Viola RF72/RF73.
- **Sincronização em UTC e D+1 fixo.** `CalendarSyncService.GetTomorrowWindowUtc` (`CalendarSyncService.cs:205`) usa `DateTime.UtcNow.Date.AddDays(1)`. Além de D+1 puro (não sincroniza a segunda na sexta), usa **UTC** — inconsistência com RNF21. Sem sincronizar a segunda na sexta, a rotina de confirmação de segunda não teria reuniões para processar.
- **Repositório por janela.** `MeetingRepository.ListPendingConfirmationAsync` (`MeetingRepository.cs:99`) filtra por `Status == Scheduled` e `ScheduledAtUtc ∈ [from, to)`. Recebe a janela pronta — a mudança de "próximo dia útil" fica no serviço, sem alterar o repositório.
- **Scheduler roda todo dia no `BusinessHourStart`.** `MeetingSchedulerHostedService.RunTickAsync` (`MeetingSchedulerHostedService.cs:71`) dispara a rotina diária uma vez por dia. Hoje **não** pula sábado/domingo; com "próximo dia útil", precisa evitar despacho no fim de semana (RG-CONF.2).
- **Fluxo B responde genérico.** `ConversationFlowService.ProposeRequestedTimeAsync` (`ConversationFlowService.cs:341`) chama `CheckAvailabilityAsync` e, quando indisponível, usa `RescheduleAlternative`/`RescheduleNoAvailability` sem distinguir fim de semana ou fora de expediente. `MeetingReschedulingService.CheckAvailabilityAsync` (`MeetingReschedulingService.cs:36`) só devolve `RequestedAvailable | AlternativeAvailable | NoAvailability` — **não** carrega o motivo. Faltam RF68/RF69/RF71/RF76.
- **Parser aceita fim de semana.** `KeywordRescheduleRequestParser` (`KeywordRescheduleRequestParser.cs`) resolve "sábado"/"domingo" normalmente — correto: quem trata a invalidez é a camada de disponibilidade/fluxo, não o parser.
- **Relógio.** `IClock` expõe `UtcNow`, `LocalNow`, `ToLocal`, `ToUtc` (`IClock.cs`) — base suficiente para todo o cálculo em horário local.

---

## 3. Escopo dividido em épicos

### Épico A — Calendário útil compartilhado (RF67, RG-EXP.1, RG-EXP.2, RNF21)

**Application — novo `IBusinessCalendar` (`Common/Time` ou `Calendar`)**
- Métodos determinísticos, sem I/O, parametrizados por `AgentOptions` (`BusinessHourStart`/`BusinessHourEnd`):
  - `bool IsBusinessDay(DateOnly date)` — segunda a sexta.
  - `bool IsWithinBusinessHours(DateTime startLocal, int durationMinutes)` — dia útil + início ≥ start + (início+duração) ≤ end (RG-EXP.1/RF70).
  - `DateOnly NextBusinessDay(DateOnly reference)` — primeiro dia útil após a data, saltando fim de semana (RG-EXP.2; sexta → segunda).
  - `DateOnly PreviousBusinessDay(DateOnly reference)` — usado por RF74 (dia de envio = dia útil anterior ao da reunião), se necessário na apresentação.
- **Ponto de extensão para feriados (RF74/RG-EXP.3):** a interface é o único lugar onde feriados entrariam depois. **Não implementar feriados agora** (YAGNI) — apenas manter a assinatura estável.

**Refatoração (comportamento preservado, protegido por testes existentes)**
- `AvailabilityService.IsWithinBusinessHours` e os saltos de fim de semana passam a delegar ao `IBusinessCalendar`.
- `SlotSuggestionService` passa a usar `IsBusinessDay`/`NextBusinessDay` em vez do teste inline `DayOfWeek is Saturday or Sunday`.

**Testes**
- `IsBusinessDay` para os sete dias da semana.
- `IsWithinBusinessHours`: 09:00 início ok; 08:59 fora; 17:00+60min ok; 17:30+60min fora (RF70); sábado/domingo fora.
- `NextBusinessDay`: seg→ter, qui→sex, **sex→seg**, sáb→seg, dom→seg.
- Regressão: os testes atuais de `AvailabilityService` e `SlotSuggestionService` continuam verdes após a delegação.

---

### Épico B — Rotina de confirmação por próximo dia útil (RF72, RF73, RF74, RF75, RG-CONF, RNF21)

**Application — `ConfirmationDispatchService`**
- Trocar `GetTomorrowWindowUtc` por `GetNextBusinessDayWindowUtc`: `alvoLocal = IBusinessCalendar.NextBusinessDay(_clock.LocalNow.Date)`; janela `[alvoLocal 00:00, alvoLocal +1 dia)` convertida para UTC via `_clock.ToUtc` (RG-TZ.1). Renomear `DispatchForTomorrowAsync` → `DispatchForNextBusinessDayAsync` (atualizar a interface `IConfirmationDispatchService` e chamadas).
- Resultado: sexta → segunda (RF73/RF75); ter–sex → dia seguinte; domingo nunca é alvo isolado.

**Application — `CalendarSyncService`**
- Trocar `GetTomorrowWindowUtc` (UTC, D+1) pela mesma janela de **próximo dia útil em horário local** (RNF21), reutilizando `IBusinessCalendar` + `IClock`. Renomear `SyncTomorrowAsync` → `SyncNextBusinessDayAsync` (atualizar interface e chamada no scheduler). Assim, na sexta a agenda de segunda é sincronizada **antes** do despacho.

**Infrastructure — `MeetingSchedulerHostedService`**
- `RunDailyRoutineAsync`: só executa sync + confirmação quando `IBusinessCalendar.IsBusinessDay(hoje)` (RG-CONF.2), evitando despacho duplicado no sábado/domingo. Manter lembrete (RF14) e no-response (RF11) rodando todos os dias.
- Usar o **horário local** para decidir o disparo diário (hoje o gate lê `IClock.UtcNow.Hour` em `MeetingSchedulerHostedService.cs:71`) — alinhar a `LocalNow` (RNF21).

**Testes**
- `DispatchForNextBusinessDayAsync`: com `LocalNow` = sexta → janela = segunda; = quarta → janela = quinta; = sábado/domingo → não é chamado pela rotina (gate no scheduler).
- Reunião **segunda 10/08 14:00** + hoje **sexta 07/08** → entra na janela e é confirmada (RF73, cenário do PRD).
- `SyncNextBusinessDayAsync` cobre a segunda quando hoje é sexta; janela calculada em local, não UTC (RNF21).
- Scheduler não despacha confirmação em sábado/domingo (RG-CONF.2); ainda envia lembretes.

---

### Épico C — Motivo da indisponibilidade e mensagens de expediente (RF68, RF69, RF70, RF71, RF76, RG-EXP.4)

**Application — enriquecer o desfecho do reagendamento**
- Ampliar `RescheduleOutcomeKind` (ou adicionar um `UnavailableReason` ao `RescheduleOutcome`) com os motivos: `Weekend`, `OutsideBusinessHours`, `Conflict`. `CheckAvailabilityAsync` (`MeetingReschedulingService.cs:36`) passa a classificar, **antes** de consultar o Calendar (RG-EXP.1/RG-EXP.4):
  - data em fim de semana → `Weekend` (RF68).
  - dia útil, mas início < 09:00 ou fim > 18:00 → `OutsideBusinessHours` (RF71/RF70).
  - dentro do expediente, mas ocupado → busca alternativa (RF44) / `Conflict`.
- Para `Weekend`, calcular sugestões a partir da **próxima segunda-feira** reutilizando `SlotSuggestionService` + `IAvailabilityService`, respeitando **até 3** horários (RF69/RF76). Reaproveitar o mesmo padrão de `ConversationFlowService.SuggestAvailableSlotsAsync` (`ConversationFlowService.cs:479`).

**Application — `ConversationReplyTemplates`** (novas mensagens, seguindo RF48/RF49)
- `WeekendNoBusiness(DayOfWeek requested, IReadOnlyList<DateTime> slotsLocal)`:
  - sem slots → *"Aos sábados não temos expediente. Posso verificar um horário na segunda-feira para você."* (RF68) / variação para domingo / genérica RF76.
  - com slots → *"No fim de semana não temos expediente. Na segunda-feira tenho 10h, 14h e 16h disponíveis. Qual prefere?"* (RF69/RF76).
- `OutsideBusinessHours(DateTime requestedLocal)` → *"Às 19h estamos fora do horário de atendimento. Posso verificar um horário disponível até às 18h."* (RF71).

**Application — `ConversationFlowService.ProposeRequestedTimeAsync`** (`ConversationFlowService.cs:341`)
- Novo `switch` sobre o motivo: `Weekend` → mensagem RF68/RF69/RF76 + registrar as sugestões como propostas (`RequestReschedule`, status `RescheduleRequested`) para o cliente escolher; `OutsideBusinessHours` → RF71 (oferece buscar horário válido); `Conflict`/`AlternativeAvailable` → comportamento atual (RF44). Manter "aguarda o sim antes de gravar" (RF47/RF50).

**Testes**
- Cliente pede sábado → `Weekend`; resposta cita sábado e oferece a segunda; até 3 slots (RF68/RF69).
- Cliente pede domingo às 14h → resposta cita domingo + slots da segunda (cenário do PRD).
- Cliente pede 19h em dia útil → `OutsideBusinessHours`; resposta RF71.
- Cliente pede sexta 17h30 com reunião de 1h → inválido por duração (RF70) → sugere horário válido.
- Fim de semana com Calendar offline (RNF07) → mantém sugestão determinística da segunda, sem confirmação falsa.

---

### Épico D — Ajustes finos de fuso e documentação (RNF21)

- Revisar usos remanescentes de `DateTime.UtcNow`/`DateTime.Now` fora do `IClock` nas rotinas de negócio (grep) e substituir por `IClock` local onde a decisão for de negócio.
- Atualizar `README`/comentários que citem "D-1" para "próximo dia útil" quando descreverem a rotina.
- Confirmar a tabela da seção 13 de `REGRAS-DE-NEGOCIO.md` ao final (mover linhas de "Planejado" para "Implementado").

---

## 4. Parâmetros (sem novos defaults)

Nenhum parâmetro novo é necessário. Reutilizam-se `BusinessHourStart`/`BusinessHourEnd` (9/18), `TimeZoneId`, `SuggestedSlotsCount` (3), `DefaultMeetingDurationMinutes` (60) e `SendAdvanceHours`. Feriados (RF74) ficam como ponto de extensão do `IBusinessCalendar`, sem configuração até haver demanda real (YAGNI/RG-EXP.3).

---

## 5. Ordem de execução e dependências

1. **Épico A** (calendário útil) — base para todos; refatoração protegida pelos testes atuais.
2. **Épico B** (rotina próximo dia útil) — depende de A; corrige o maior gap (RF72–RF75).
3. **Épico C** (mensagens de expediente) — depende de A; melhora a experiência do reagendamento.
4. **Épico D** (fuso/limpeza + status na seção 13) — fecha RNF21 e a documentação.

Cada épico é uma sequência de commits pequenos (`feat`/`refactor`/`test`), sem tocar `master` diretamente. PR único ao final da branch, com resumo objetivo.

---

## 6. Riscos e decisões

- **Renomear métodos públicos** (`DispatchForTomorrowAsync`, `SyncTomorrowAsync`) impacta interfaces e o scheduler; fazer via refactor com testes verdes antes e depois.
- **Idempotência da rotina no fim de semana:** garantir que segunda não seja confirmada duas vezes (sexta + eventual execução de sábado). Solução: gate `IsBusinessDay` no scheduler (RG-CONF.2) + o filtro por `Status == Scheduled` no repositório (uma vez enviada, deixa de ser `Scheduled`).
- **Fuso na virada do dia:** todo cálculo de "hoje"/"próximo dia útil" usa `_clock.LocalNow`, nunca `UtcNow` (RNF21) — atenção especial no `CalendarSyncService`, que hoje está em UTC.
- **RF67/RF70 já implementados:** o épico A é majoritariamente **refatoração** (centralização), não mudança de comportamento; o valor está em DRY e em habilitar B e C. Não reescrever a lógica correta existente.
