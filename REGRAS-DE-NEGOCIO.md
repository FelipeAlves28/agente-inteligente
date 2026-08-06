# Regras de Negócio — MeetingAgent

Documento **canônico** das regras de negócio do projeto. É a fonte da verdade funcional e **deve ser a base para o desenvolvimento de qualquer feature**: toda implementação, refatoração ou correção precisa respeitar e, quando necessário, atualizar este documento.

> Convenção: cada regra tem um identificador (`RFxx` funcional, `RNFxx` não funcional, `RGxx` regra derivada/complementar). Onde há divergência entre a regra e o código, a regra prevalece e o código deve ser ajustado (ou a regra revista de forma explícita).

---

## 1. Glossário e linguagem ubíqua

| Termo | Significado |
|-------|-------------|
| **Reunião** (`Meeting`) | Encontro de implantação entre um implantador e um cliente, com data/hora, tipo e (opcional) link. |
| **Cliente** (`Client`) | Contato externo da reunião. Possui nome, empresa, e-mail e/ou telefone. Deve ter **ao menos e-mail ou telefone**. |
| **Implantador** (`Implanter`) | Usuário responsável por conduzir a reunião. Recebe notificações e enxerga apenas as próprias reuniões. |
| **Administrador** (`Administrator`) | Usuário com acesso à gestão do sistema e de usuários. Enxerga todas as reuniões. |
| **Conversa** (`Conversation`) | Histórico de mensagens (entrada/saída) de uma reunião, com o canal utilizado. |
| **Intenção** (`IntentType`) | Classificação da resposta do cliente. |
| **Canal** (`MessageChannel`) | Meio de entrega: WhatsApp ou E-mail. |
| **Notificação** (`Notification`) | Aviso ao implantador quando uma reunião exige atenção humana. |
| **Risco de no-show** | Estimativa heurística de falta do cliente (Baixo/Médio/Alto). |
| **Contexto da reunião** | Conjunto estruturado de informações da reunião extraídas do Google Calendar e do sistema (cliente, empresa, representante, implantador, data/hora, link, objetivo, observações). Ver seção 2A. |
| **Contexto conversacional** | Histórico da interação: mensagens anteriores, intenções identificadas, confirmações, reagendamentos e dúvidas. Ver seção 4. |

### Papéis (perfis)
- **Administrador**
- **Implantador**

### Status da reunião (`MeetingStatus`)
`Scheduled` (Agendada) → `ConfirmationSent` (Confirmação enviada) → `Confirmed` (Confirmada) · `RescheduleRequested` (Reagendamento solicitado) · `Rescheduled` (Reagendada) · `AwaitingHuman` (Aguardando implantador) · `NoResponse` (Sem resposta) · `Cancelled` (Cancelada).

### Intenções (`IntentType`)
`Greeting`, `Confirm`, `Reschedule`, `Cancel`, `Question`, `DelayNotice`, `NotUnderstood`.

---

## 2. Agenda e sincronização

- **RF01 — Sincronização da agenda (D-1).** O sistema sincroniza as reuniões do **dia seguinte** a partir da agenda de **cada implantador cadastrado** (nunca de todos os usuários do domínio). A agenda lida é a do e-mail do próprio implantador.
- **RG01.1 — Origem do cliente.** Em cada evento, o **cliente** é o primeiro participante cujo e-mail **não é** o do implantador e que não é o organizador; na ausência, usa-se o organizador. O evento só é ignorado quando **não há e-mail identificável nem telefone extraível da descrição** (o cliente precisa ter ao menos e-mail ou telefone — ver seção 2B).
- **RG01.2 — Idempotência.** A sincronização é idempotente por `ExternalCalendarEventId` + implantador (cria se novo, atualiza se existente).
- **RG01.3 — Link da reunião.** O link é extraído do evento (Google Meet/conferência) quando disponível.

## 2A. Contexto da reunião (extração do Calendar)

O agente trabalha com **dois contextos** independentes e complementares:

1. **Contexto da reunião** — dados do Google Calendar e do sistema: descrição do evento, participantes, data/hora, implantador, cliente, link e informações adicionais.
2. **Contexto conversacional** — mensagens anteriores, intenções identificadas, confirmações, reagendamentos e dúvidas (ver seção 4).

Toda geração de mensagem e toda resposta a perguntas sobre a reunião devem consultar **ambos** os contextos.

- **RF27 — Leitura e extração de informações do evento.** O agente interpreta a **descrição** do evento do Google Calendar, além dos demais campos do evento. A IA identifica e estrutura, **quando disponíveis**: nome do cliente; nome da empresa; nome do representante do cliente; nome do implantador; telefone/WhatsApp do cliente; data da reunião; horário de início; horário de término; link da reunião; tipo/objetivo da reunião; observações; e informações adicionais relevantes para o atendimento.
- **RF38 — Extração estruturada do contexto.** As informações extraídas da descrição são transformadas em um **contexto estruturado** para uso pelo agente. O sistema deve funcionar tanto com descrições **estruturadas** (ex.: `Cliente:`, `Empresa:`/`Razão Social:`/`Nome Jurídico:`, `Responsável:`, `Implantador:`, `Objetivo:`, `Link:`, `Telefone:`/`WhatsApp:`, `Observação:`) quanto com descrições em **texto livre** (ex.: "Reunião com a XPTO amanhã. O Carlos será o responsável pela implantação. Precisamos falar sobre o módulo financeiro."). Estrutura de referência (apenas técnica):

  ```json
  {
    "cliente":     { "nome": "João Silva", "empresa": "Empresa XPTO" },
    "representante": "João Silva",
    "implantador": { "nome": "Carlos Souza" },
    "reuniao":     { "data": "2026-08-15", "inicio": "14:00", "fim": "15:00",
                     "link": "https://meet.google.com/abc-defg",
                     "objetivo": "Treinamento do módulo financeiro" },
    "observacoes": ["Participação do time financeiro"]
  }
  ```

- **RF37 — Atualização das informações da reunião.** Antes de **gerar uma mensagem** ou **responder perguntas** sobre a reunião, o agente utiliza os dados **mais recentes** disponíveis no Google Calendar. Quando o implantador altera data, horário, descrição, link, participantes ou informações do cliente, a próxima interação usa os valores atualizados.
- **RG-CTX.1 — Não inventar na extração.** Informação ausente permanece **vazia**: a IA **nunca** preenche campos que não existam na descrição ou nos demais campos do evento (ver RF29 e RF39).
- **RG-CTX.2 — Persistência do contexto.** O contexto estruturado extraído fica associado à reunião e é atualizado a cada sincronização (RF01) e a cada releitura pontual (RG-CTX.3), servindo de fonte para a geração de mensagens (RF03) e para as respostas na conversa (RF28/RF29).
- **RG-CTX.3 — Releitura pontual (RF37).** No **envio manual** (RF33/RF34), antes de gerar a mensagem o agente **relê o evento específico** da agenda (por `ExternalCalendarEventId`) e atualiza a reunião. Se a reunião não tem evento vinculado, o evento não existe mais ou o Calendar está indisponível, mantém-se o estado atual sem interromper o envio (RNF07).

## 2B. Dados de contato do cliente (nome, empresa, e-mail, telefone)

Os dados de contato do cliente são preenchidos a partir dos **participantes do evento** e da **extração da descrição** (RF27/RF38) e exibidos no painel do cliente na tela de detalhes.

- **RG-CLI.1 — Preenchimento do cliente.** Na sincronização (RF01) e no envio manual (RF37), o cliente é preenchido com: **Nome** (nome do participante do Calendar; na ausência, o representante/responsável ou o nome do cliente extraído da descrição); **Empresa** (nome extraído da descrição — RG-CLI.3); **E-mail** (participante ou organizador); e **Telefone** (extraído da descrição — RG-CLI.4).
- **RG-CLI.2 — Atualização no re-sync (merge).** Ao re-sincronizar um evento existente, os dados do cliente são atualizados apenas quando há **valor novo**; um campo já preenchido **não** é apagado por uma extração vazia (protege contra falha transitória de extração — RNF07).
- **RG-CLI.3 — Identificação da empresa.** A empresa é reconhecida: por rótulo com dois-pontos (`Cliente:`, `Empresa:`, `Razão Social:`, `Nome Jurídico:`); pelos mesmos rótulos **sem** dois-pontos (ex.: `Empresa J.A REFORMAS E REVESTIMENTOS LTDA`); ou, sem rótulo, por uma linha terminada em **sufixo jurídico** (`LTDA`, `EIRELI`, `EPP`, `MEI`). A palavra do rótulo é removida do valor. A regra é **conservadora**: texto livre comum não gera empresa (RG-CTX.1).
- **RG-CLI.4 — Telefone: extração e normalização.** O telefone é extraído por rótulo (`Telefone:`, `Fone:`, `Tel:`, `Celular:`, `Cel:`, `WhatsApp:`, `Zap:`, `Wpp:`) e **normalizado para dígitos com DDI 55**: números com DDD e 10–11 dígitos recebem o prefixo `55`; números que já possuem o DDI são preservados; entradas fora desse padrão mantêm apenas os dígitos, sem inferir código. Esse número é o destino do WhatsApp (RF02/RF03.1).
- **RG-CLI.5 — Exibição do telefone.** Na tela de detalhes, o telefone é exibido no padrão **`+55 (DD) NNNNN-NNNN`** (celular) ou **`+55 (DD) NNNN-NNNN`** (fixo). Números fora do padrão brasileiro reconhecido são exibidos como estão.

## 3. Confirmação e comunicação

- **RF02 — Envio pelo canal do cliente.** A comunicação é entregue pelo canal correspondente ao destinatário.
- **RF03 — Geração da mensagem de confirmação por IA.** A mensagem de confirmação é gerada por IA, de forma cordial e profissional, a partir do **contexto da reunião** (RF27/RF38), sem inventar informações além das fornecidas.
- **RF03.1 — Inferência do destinatário/canal.** Regra de escolha de canal: **se o cliente tem telefone → WhatsApp; caso contrário → e-mail**.
- **RF14 — Lembrete pré-reunião.** Enviar um lembrete às reuniões **confirmadas** que começam dentro da janela de antecedência (padrão **30 minutos**). O lembrete não é reenviado (`ReminderSent`).
- **RG03.1 — Janela de confirmação.** A rotina de confirmação atua sobre reuniões **agendadas** para o dia seguinte (D-1), respeitando o horário comercial.
- **RG03.2 — Registro.** Toda mensagem enviada/recebida é registrada no histórico da conversa, com a ação tomada e o resultado da entrega.
- **RG03.3 — Sem marcadores de preenchimento.** A mensagem entregue ao cliente **nunca** contém marcadores como `[Seu Nome]` ou `[Nome da Empresa]`. Quando falta a informação (ex.: dados do remetente para a assinatura), o trecho é **omitido**; a assinatura usa apenas o nome do implantador, quando disponível. Marcadores porventura gerados pela IA são removidos antes do envio, preservando links e URLs legítimos (RF03/RG-CTX.1).

### 3.1 Envio manual da confirmação (Administrador)

- **RF33 — Envio manual pelo administrador.** Um usuário com perfil **Administrador** pode enviar manualmente a **confirmação** e o **lembrete** de uma reunião, sem aguardar a rotina automática (Scheduler). As ações ficam disponíveis na **tela de detalhes da reunião**.
- **RF34 — Envio imediato.** Ao acionar "Enviar confirmação agora" (ou "Enviar lembrete agora"), o sistema, na mesma operação: busca os dados atualizados da reunião (RF37); lê a descrição do evento e extrai o contexto (RF27/RF38); identifica o destinatário e o canal (RF03.1); gera a mensagem por IA (RF03); envia imediatamente por WhatsApp ou e-mail conforme disponibilidade; e registra o envio no histórico (RF36). O administrador **não** precisa aguardar o próximo ciclo do Scheduler.
- **RF35 — Controle de envio manual.** O sistema controla o estado de cada envio manual (confirmação e lembrete): `Aguardando` → `Enviando…` → `Sucesso` (`Enviado`) ou `Erro` (`Falha no envio`). Após o sucesso, a ação passa a ser **"Reenviar confirmação"** / **"Reenviar lembrete"**. Caso a mensagem já tenha sido enviada automaticamente, o administrador consegue visualizar essa informação.
- **RF36 — Histórico de envios.** Na tela de detalhes é possível visualizar o histórico das mensagens relacionadas à confirmação, diferenciando: **envio automático**; **envio manual** (pelo administrador); **resposta do cliente**; **lembrete**; e **reagendamento**.

## 4. Fluxo de conversa (resposta do cliente)

- **RF05 — Classificação de intenção.** A resposta do cliente é classificada em uma das intenções. O resultado inclui um **grau de confiança**.
- **RF06 — Resposta conforme a intenção.** O agente responde ao cliente de acordo com a intenção detectada:
  - `Greeting` → responde à saudação de forma natural, **sem** reiniciar o fluxo (ver RF30–RF32).
  - `Confirm` → confirma a reunião e agradece.
  - `Cancel` → cancela a reunião e **notifica o implantador**.
  - `Reschedule` → inicia o fluxo de reagendamento (ver seção 5).
  - `Question` → responde a dúvida consultando o **contexto da reunião** (ver RF28/RF29).
  - `DelayNotice` → registra o aviso de atraso e tranquiliza o cliente.
  - `NotUnderstood` → pede reformulação da mensagem.
- **RG06.1 — Memória e auditoria.** Cada interação registra a mensagem recebida (com intenção e confiança), a resposta enviada e uma entrada de **auditoria** correspondente à decisão.
- **RG06.2 — Reunião cancelada.** Uma reunião cancelada não sofre novas ações de negócio; o agente apenas informa que está cancelada.

### 4.1 Contexto da reunião durante a conversa

- **RF28 — Contexto da reunião durante a conversa.** O agente usa as informações extraídas do Google Calendar (RF27/RF38) para responder perguntas sobre a reunião — por exemplo: data, horário, implantador responsável, objetivo e link. As respostas são naturais e contextualizadas (ex.: "Nossa reunião está agendada para 15 de agosto, às 14h.").
- **RF29 — Respostas baseadas em dados reais.** Ao responder perguntas sobre a reunião, o agente **prioriza** as informações vindas do evento do Google Calendar e do contexto armazenado no sistema. **Não** cria nem assume informações indisponíveis. Quando não encontra o dado solicitado, informa de maneira natural, por exemplo: *"Não encontrei essa informação nos dados da reunião. Posso te ajudar com a data, horário ou link da reunião?"*
- **RF39 — Tratamento de informação ausente.** O agente diferencia **informação existente** (pode responder) de **informação inexistente** (não deve inventar). Quando o dado não existe no contexto, responde de forma natural reconhecendo a ausência (ex.: *"Não tenho o telefone do Carlos disponível nos dados dessa reunião."*). A IA **nunca** inventa informações para completar uma resposta.

### 4.2 Cumprimentos (saudações)

- **RF30 — Reconhecimento de cumprimentos.** O agente reconhece diferentes formas de saudação usadas naturalmente pelos clientes (ex.: "Oi", "Olá", "Oie", "Oiee", "Oiii", "Bom dia", "Boa tarde", "Boa noite", "Tudo bem?", "Opa", "E aí", "Olá, tudo bem?", "Oi, tudo bom?") como a intenção `Greeting`, **não** como solicitação desconhecida (`NotUnderstood`).
- **RF31 — Resposta natural a cumprimentos.** Ao receber uma saudação, o agente responde de maneira **amigável e contextualizada**, sem reiniciar desnecessariamente o fluxo. Evita respostas robóticas como *"Não entendi sua solicitação."* para mensagens que sejam claramente cumprimentos.
- **RF32 — Manutenção do contexto após cumprimento.** O reconhecimento de uma saudação **não** reinicia o contexto da conversa. Mensagens subsequentes (ex.: "Qual o horário da reunião mesmo?") são compreendidas como parte da **mesma conversa** e respondidas com base no contexto da reunião (RF28).
- **RG-SAUD.1 — Saudação não altera o estado.** A intenção `Greeting` é apenas informativa: **não** muda o `MeetingStatus` nem dispara ação de negócio; preserva o contexto conversacional (RF32).

## 5. Reagendamento

Fluxo em **dois passos** (proposta → confirmação):

- **RF07 — Sugestão de horários.** Ao pedir para remarcar, o agente propõe **N horários** (padrão **3**) em **dias úteis**, a partir do início do horário comercial. Os horários propostos ficam registrados na reunião (status `RescheduleRequested`), **sem** incrementar o contador de reagendamentos.
- **RG07.1 — Escolha do horário.** Na resposta seguinte, o agente interpreta a escolha do cliente (ordinal, número da opção ou dia do mês). Identificado o horário, a reunião é efetivamente reagendada (`ConfirmReschedule`): novo horário, **contador incrementado**, status `Rescheduled`, propostas limpas.
- **RG07.2 — Escolha não identificada.** Se não for possível identificar a escolha, o agente reapresenta as opções.
- **RF09 — Limite de reagendamentos.** O número máximo de reagendamentos consecutivos é configurável (padrão **3**). Ao **exceder** o limite, o agente **não** propõe novos horários: escala para atendimento humano (`AwaitingHuman`) e **notifica o implantador**.

## 6. Sem resposta e risco de no-show

- **RF11 — Cliente sem resposta.** Uma reunião com **confirmação enviada** cujo cliente não interage dentro do prazo (`NoResponseTimeoutHours`, padrão **4h**, contado a partir da última interação da conversa) é marcada como `NoResponse` por uma varredura periódica do scheduler, e o **implantador é notificado** (`ClientNoResponse`) para acompanhamento. O prazo é reiniciado por qualquer nova interação do cliente.
- **RG-RISCO — Score de risco de no-show (heurística).** Cada reunião recebe um nível **Baixo/Médio/Alto** com base em:
  - Status: `NoResponse` +50 · `AwaitingHuman` +40 · `RescheduleRequested` +30 · `ConfirmationSent` +25 · `Rescheduled` +20 · `Scheduled` +15.
  - Reagendamentos: +15 por reagendamento (teto +30).
  - Cliente sem telefone (só e-mail): +10.
  - Proximidade: reunião em **menos de 24h sem confirmação**: +15.
  - `Confirmed` e `Cancelled` → **Baixo** (0).
  - Faixas: **≥ 50 Alto**, **≥ 25 Médio**, senão **Baixo**.

## 7. Notificação ao implantador

- **RG-NOTIF — Gatilhos.** O implantador responsável é notificado quando:
  1. a reunião é **escalada para humano** (`EscalatedToHuman`);
  2. o **cliente cancela** a reunião (`ClientCancelled`);
  3. a reunião fica **sem resposta** do cliente após o prazo (`ClientNoResponse`, RF11).
- **RG-NOTIF.1 — Canais.** A notificação é **persistida no painel** (fonte da verdade, com contador de não-lidas) e **enviada por e-mail em melhor esforço** ao implantador.
- **RG-NOTIF.2 — Visibilidade.** Cada implantador vê e gerencia apenas as próprias notificações (marcar como lida exige ser o dono).

---

## 8. Administração de usuários (PRD)

- **RF19 — Gerenciamento de usuários.** Área acessível **exclusivamente** por Administradores. O administrador pode: **visualizar** usuários cadastrados; **criar** novos usuários; **alterar informações** dos usuários; **alterar o perfil** do usuário; **ativar ou desativar** usuários; **excluir** usuários; **consultar informações básicas**.
  - **Regras de segurança (RG19):**
    - **RG19.1** — Somente Administradores gerenciam usuários. Implantadores **não** podem: ver a área de gerenciamento; excluir usuários; desativar usuários; alterar permissões/perfil; excluir a própria conta.
    - **RG19.2** — Na lista, o administrador **não** vê a opção de **revogar/desativar o próprio acesso** (ver RF25).
    - **RG19.3** — O administrador **pode excluir a própria conta**, quando a funcionalidade estiver disponível (ver RF24/RF26).
    - **RG19.4** — Um administrador **pode excluir outros administradores** e usuários com perfil **Implantador**.
- **RG-ADM.4 — Revogar ≠ Excluir.** *Revogar/desativar* é **reversível** (o usuário pode ser reativado); *excluir* é uma operação **destrutiva** e irreversível. As duas devem ser oferecidas e auditadas separadamente.
- **RF20 — Criação de usuário.** Campos obrigatórios: **Nome completo, E-mail, Perfil, Status**. Perfis iniciais: **Administrador** e **Implantador**. O sistema valida se o e-mail já está cadastrado; existindo, **impede a criação** e informa o administrador.
- **RF21 — Geração automática de senha.** No cadastro, o sistema gera automaticamente uma senha aleatória e segura que deve: ser gerada automaticamente; ter **tamanho mínimo configurável**; conter combinação de **letras, números e caracteres especiais**; **não** usar informações pessoais do usuário; ser **diferente a cada criação**. O administrador **não** define a senha manualmente.
- **RF22 — Envio das credenciais por e-mail.** Após a criação, o sistema envia automaticamente um e-mail contendo: **nome do usuário; e-mail de login; senha temporária; endereço de acesso; orientação para alterar a senha no primeiro acesso**.
- **RF23 — Primeiro acesso.** Ao acessar pela primeira vez com a senha temporária, o usuário é **obrigatoriamente** direcionado à tela de alteração de senha. Enquanto não trocar a senha temporária, **não** consegue acessar as demais funcionalidades.
- **RF24 — Exclusão de usuário.** Operação **exclusiva de Administradores**. Antes de excluir, o sistema apresenta uma **confirmação explícita** (ex.: "Excluir usuário? Você está prestes a excluir o usuário X. Essa ação removerá o acesso desse usuário. [Cancelar] [Excluir usuário]").
  - **Excluir outro usuário:** confirmada a operação, o usuário é excluído e seu acesso revogado.
  - **Excluir a própria conta:** confirmada a operação, a conta é excluída, a **sessão é invalidada**, o usuário é **deslogado automaticamente** e **redirecionado para a tela de login** (ver RF26).
- **RF25 — Proteção contra revogação do próprio acesso.** Na lista, ao visualizar o próprio registro, a opção **"Revogar acesso"/"Desativar" não deve aparecer**. Deve existir, porém, a opção **"Excluir minha conta"**. Para os demais usuários, aparecem Editar · Revogar/Ativar · Excluir.
- **RF26 — Logout após exclusão da própria conta.** Ao excluir a própria conta, o sistema deve: concluir a exclusão; invalidar a sessão atual; remover tokens/sessão do cliente; realizar logout automático; redirecionar para a tela de autenticação. O usuário **não** pode continuar usando o sistema após a exclusão.

### Parâmetros de administração (defaults)
- Tamanho da senha temporária: **12** (`TemporaryPasswordLength`).
- Validade da senha temporária: **48h** (`TemporaryPasswordTtlHours`).
- Endereço público no e-mail de credenciais: `PublicBaseUrl`.

### Regras complementares
- **RG-ADM.1 — Reenvio de credenciais.** O administrador pode reenviar o acesso: gera nova senha temporária, reinicia a validade e reenvia o e-mail.
- **RG-ADM.2 — Desativação.** Desativar um usuário invalida suas sessões ativas. Usuário inativo não consegue autenticar.
- **RG-ADM.3 — A senha temporária não deve ser exibida no formulário de criação.** É gerada pelo sistema; pode ser apresentada **uma única vez** no momento da criação e enviada por e-mail, nunca recuperável depois.

---

## 9. Requisitos não funcionais

- **RNF07 — Resiliência / fallback.** Toda integração externa (IA, calendário, WhatsApp, e-mail) possui **fallback determinístico**; a indisponibilidade de credenciais ou falha de chamada **não** interrompe o fluxo. O sistema opera **offline** por padrão.
- **RNF08 — Credenciais seguras.** Integrações usam credenciais fora do código (configuração/segredos). Google via *service account* com *domain-wide delegation*.
- **RNF09 — Parâmetros configuráveis.** Limites, janelas, horários e intervalos são configuráveis (seção `Agent`).
- **RNF14 — Lembrete confiável.** O agendamento é determinístico (relógio abstraído por `IClock`) e coberto por testes.
- **RNF15 — Proteção de senhas.** Senhas **nunca** são armazenadas em texto puro — apenas o **hash** (algoritmo apropriado do Identity). A senha temporária é apresentada/enviada **somente** na criação e **não** é recuperável depois.
- **RNF16 — Restrição de administração.** Criar, alterar, ativar, desativar e gerenciar usuários é **exclusivo** de Administradores. Implantador que tentar acessar recebe **acesso negado**.
- **RNF17 — Segurança do e-mail de credenciais.** A senha temporária enviada por e-mail tem **validade limitada** (ver `TemporaryPasswordTtlHours`).
- **RNF18 — Integridade da sessão.** O sistema valida a **existência e o status** da conta em operações autenticadas. Se uma conta for **excluída ou desativada** enquanto tiver sessão ativa, novas operações são **impedidas** e a sessão é **invalidada** — inclusive quando um administrador exclui/desativa outro administrador que esteja logado.

---

## 10. Parâmetros configuráveis (defaults)

| Parâmetro | Default | Regra relacionada |
|-----------|---------|-------------------|
| `SendAdvanceHours` | 24 | RF01/RF03 (D-1) |
| `BusinessHourStart` / `BusinessHourEnd` | 9 / 18 | RF07 (horário comercial) |
| `MaxConsecutiveReschedules` | 3 | RF09 |
| `SuggestedSlotsCount` | 3 | RF07 |
| `NoResponseTimeoutHours` | 4 | RF11 |
| `ReminderMinutesBefore` | 30 | RF14 |
| `SchedulerPollSeconds` | 60 | Scheduler |
| `TemporaryPasswordLength` | 12 | RF21 |
| `TemporaryPasswordTtlHours` | 48 | RNF17 |

---

## 11. Máquina de estados da reunião

```
Scheduled ──confirmação enviada──▶ ConfirmationSent
Scheduled/ConfirmationSent ──cliente confirma──▶ Confirmed
Confirmed/ConfirmationSent ──cliente pede remarcar──▶ RescheduleRequested ──escolhe horário──▶ Rescheduled
qualquer estado ──excede limite de reagendamento / não entendido crítico──▶ AwaitingHuman
qualquer estado ──cliente cancela──▶ Cancelled
ConfirmationSent ──sem interação após timeout (RF11)──▶ NoResponse
```
- **Invariante:** uma reunião `Cancelled` não pode ser alterada.
- **Interações sem transição:** as intenções `Greeting` (RF30–RF32) e `Question` (RF28/RF29) são **informativas** — o agente responde consultando o contexto da reunião, mas o `MeetingStatus` **não** muda. O envio manual da confirmação (RF33–RF35) leva `Scheduled → ConfirmationSent`, igual ao envio automático.

---

## 12. Diretrizes de desenvolvimento (derivadas destas regras)

1. **Fallback sempre (RNF07):** toda nova integração externa deve ter um caminho determinístico que mantenha o fluxo funcionando offline.
2. **Regra no domínio:** invariantes e transições de estado pertencem às entidades (ex.: `Meeting`), não a controllers ou infraestrutura.
3. **Segurança por padrão:** senhas com hash (RNF15), autorização por papel (RNF16), segredos fora do código (RNF08).
4. **Auditoria:** decisões relevantes do agente e ações administrativas devem ser auditáveis.
5. **Configurável, não hard-coded (RNF09):** limites e janelas vêm de opções.
6. **Toda feature nova deve mapear-se a uma regra deste documento** — se não existir, a regra deve ser adicionada aqui antes/junto da implementação.

---

## 13. Situação de implementação (referência rápida)

| Área | Regras | Situação |
|------|--------|----------|
| Sincronização de agenda | RF01 | Implementado |
| Contexto da reunião — extração da descrição, contexto estruturado, atualização pré-uso | RF27, RF37, RF38 | Implementado |
| Confirmação e canais | RF02, RF03, RF03.1, RF14 | Implementado |
| Envio manual de confirmação e lembrete (admin) + histórico de envios | RF33, RF34, RF35, RF36 | Implementado |
| Fluxo de conversa | RF05, RF06 | Implementado |
| Contexto da reunião na conversa — respostas com dados reais e ausência de dados | RF28, RF29, RF39 | Implementado |
| Cumprimentos — reconhecimento, resposta natural e manutenção de contexto | RF30, RF31, RF32 | Implementado |
| Reagendamento | RF07, RF09 | Implementado |
| Sem resposta | RF11 | Implementado |
| Risco de no-show | RG-RISCO | Implementado |
| Notificação ao implantador | RG-NOTIF | Implementado |
| Administração de usuários (criar/listar/ativar/desativar/primeiro acesso) | RF19–RF23 | Implementado |
| Administração — editar, alterar perfil, excluir, auto-proteção | RF19 (revisado), RF24, RF25, RF26 | Implementado |
| Integridade da sessão (exclusão/desativação de logado) | RNF18 | Implementado |
| Não funcionais | RNF07–RNF09, RNF14–RNF17 | Implementado |

_A entrada de mensagens do cliente é recebida de verdade pelo **webhook do WAHA** (`/webhooks/whatsapp`); a simulação pela tela de detalhes foi removida. O WhatsApp (envio e recebimento) usa o **WAHA (WhatsApp HTTP API)** como provider do canal (RF02); sem credenciais, o canal recorre ao fallback de log (RNF07)._
