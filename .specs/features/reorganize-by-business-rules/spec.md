# Reorganização conforme as regras de negócio — Specification

**Status**: especificação retroativa, escrita depois da implementação. O plano foi aprovado em conversa pelo desenvolvedor em 2026-12-17 e 2026-12-18 (escopo, decisões de D1, D2, D4, histórico e extração da lógica da Web). Não houve aprovação formal desta spec antes da implementação.

## Problem Statement

A documentação (seção 13 e README) divergia do código; havia desvios de segurança e de configuração em relação às diretrizes da seção 12 do `REGRAS-DE-NEGOCIO.md`; e as senhas fixas do seed estavam no código e no histórico do git. Fonte dos requisitos: `prd.md` desta pasta.

## Goals

- [x] Documentação coerente com o código (seção 13, README, planos, auditoria).
- [x] Invariante "reunião cancelada não pode ser alterada" também em `EscalateToHuman()`.
- [x] Desvios D1-D8 corrigidos conforme as decisões do desenvolvedor.
- [x] Projeto de testes sem referência à Web.
- [x] Senhas removidas do histórico local e do remoto reescrito.

## Out of Scope

| Item | Motivo |
| ---- | ------ |
| Mover pastas ou namespaces do código | Já espelham as áreas de regra |
| Dividir `ConversationFlowService` | Sem benefício demonstrado para este pedido (YAGNI) |
| Demo offline sem Google Calendar | Decisão do desenvolvedor: não alterar |
| Testes de atributos MVC (RNF16) e `ForcePasswordChangeFilter` (RF23) | Exigiriam referência Tests → Web, proibida pelo harness |
| Refatorar usos de Infrastructure na Web fora de `Program.cs` | Preexistente; fora de escopo do harness |
| `feature/telegram-channel` | Branch de terceiros |

## Decisões e hipóteses

| Decisão | Valor | Origem |
| ------- | ----- | ------ |
| Senha do administrador inicial | `UserAdmin:InitialAdminPassword`, sem padrão | Requisito informado |
| Admin só é criado se a senha estiver configurada e o e-mail não existir | Contas existentes nunca são alteradas | Requisito informado |
| Webhook sem `HmacKey` | 403 fora de Development | Requisito informado |
| `Agent:SendAdvanceHours` | Removido | Requisito informado |
| `EscalateToHuman()` em reunião cancelada | Lança `DomainException` | Requisito informado |
| Pasta de worktrees | `.worktrees/` ignorada pelo git | Requisito informado |
| Pasta dos planos | `docs/planos/` | Requisito informado |
| Substituir AWS por Azure | Remover `deploy/` AWS; manter `DEPLOY-AZURE.md` e `.azure/config` | Requisito informado |
| Sessão e passo de alternativas | `UserAdmin:SessionTimeoutMinutes` e `Agent:AlternativeSearchStepMinutes`, padrão 30 | Decisão técnica proposta |
| Nome das regras novas | RG-ADM.5, RG-CANAL.1, RG19.5 | Decisão técnica proposta |
| Histórico | Substituição textual por `***REMOVED***` via `git filter-branch`, sem alterar mensagens, autores ou datas | Decisão técnica proposta |

## Design

- **Domínio:** `Meeting.EscalateToHuman()` chama `EnsureNotCancelled()`. Os três chamadores em `ConversationFlowService` só são alcançados depois do retorno antecipado para `Cancelled`.
- **Seed:** `DatabaseSeeder.SeedAsync(IServiceProvider)` lê `IOptions<UserAdminOptions>`; sem senha, não cria e registra aviso sem conter a senha; falha do Identity lança `InvalidOperationException` sem incluir a senha.
- **Webhook:** contrato `IWebhookSignatureValidator` em `Application/Messaging`; implementação `WahaWebhookSignatureValidator` em `Infrastructure/Messaging/WhatsApp` (HMAC-SHA512 em hex minúsculo, comparação em tempo constante). `AddInfrastructure(configuration, allowUnsignedWebhooks = false)` recebe `IsDevelopment()` de `Program.cs`. O controller devolve 403/200 como antes.
- **Auditoria de acesso negado:** `IAuditService.RecordAccessDeniedAsync(returnUrl)` em `Application/Abstractions/AuditServiceExtensions`; só o caminho local é gravado, sem query, truncado em 200 caracteres.
- **Opções:** `UserAdmin:SessionTimeoutMinutes` e `Agent:AlternativeSearchStepMinutes` com validação maior que zero; ambos documentados na seção 10.
- **Configuração:** `appsettings.json` com `Waha:BaseUrl`, `Smtp:Username` e `Smtp:FromAddress` vazios (canais caem no fallback de log, RNF07) e `Waha:Session` com o padrão do código.

## Critérios de aceite verificados

| Critério | Evidência |
| -------- | --------- |
| Build e testes | 390 testes aprovados, 0 falhas |
| Senhas ausentes do histórico | Pickaxe e varredura de objetos sem ocorrências |
| Referências de projeto | `MeetingAgent.Tests.csproj` idêntico ao do `origin/master` |
| Webhook | Teste manual: Production sem chave 403; Development sem chave 200; com chave, assinatura válida 200 e inválida ou ausente 403 |
| Commits | Conventional Commits em uma linha, sem coautoria de IA |

## Lacunas conhecidas

Sem teste automatizado: atributos de autorização de `UsersController` (RNF16), `ForcePasswordChangeFilter` (RF23), repasse de áudio no controller do webhook, `AccountController` e provedores reais. Detalhes em `docs/AUDITORIA-CONFORMIDADE.md`.
