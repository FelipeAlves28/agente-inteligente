# PRD — MeetingAgent | Reorganização conforme as regras de negócio

Origem: pedido do desenvolvedor em 2026-12-17 ("considerando as regras de negócio do repo, revisar o projeto para reorganizar de acordo com as regras") e decisões registradas na conversa de planejamento. Este documento é retroativo: foi escrito depois da implementação, a partir dessas decisões.

## 1. Objetivo

Alinhar o repositório às regras de negócio de `REGRAS-DE-NEGOCIO.md` e às regras do harness (`.claude/rules`), eliminando divergências entre documentação e código e corrigindo os desvios encontrados em auditoria de conformidade.

## 2. Escopo escolhido pelo desenvolvedor

- Documentação.
- Estrutura de código por área de regra.
- Auditoria de conformidade (relatório).
- Testes espelhando as regras.

Resultado da investigação sobre a estrutura de código: pastas e namespaces já espelham as áreas de regra; nenhuma movimentação de código foi feita.

## 3. Requisitos

### 3.1 Documentação

- Seção 13 do `REGRAS-DE-NEGOCIO.md` reflete o estado real de RF67-RF76 e RNF21.
- README lista os requisitos RF40-RF76 e RNF21 e a estrutura real da solução.
- Planos `PLANO-*.md` ficam em `docs/planos/`, com status correto.
- Relatório de auditoria em `docs/AUDITORIA-CONFORMIDADE.md`.
- Roteiro de demonstração do README descreve apenas o que existe no código.

### 3.2 Regras de domínio

- Reunião cancelada não pode ser alterada, inclusive por `EscalateToHuman()` (decisão do desenvolvedor).
- O sistema nunca fica sem Administrador ativo (regra já implementada; documentada como RG19.5).

### 3.3 Segurança e configuração (desvios da auditoria)

| Desvio | Decisão do desenvolvedor |
| ------ | ------------------------ |
| D1 senha do administrador inicial fixa no código | Senha vem de configuração (`UserAdmin:InitialAdminPassword`); sem ela o administrador não é criado e há aviso no log |
| D2 webhook aceita entrega sem `HmacKey` | Rejeitar com 403, exceto em Development |
| D3 sessão de 30 min fixa | Parâmetro configurável |
| D4 `SendAdvanceHours` sem uso | Remover |
| D5 passo de 30 min da busca de alternativas fixo | Parâmetro configurável |
| D6 acesso negado não auditado | Registrar auditoria |
| D7 configuração apontando para AWS e e-mail pessoal | Limpar o padrão e documentar o WAHA como serviço externo |
| D8 texto de `ConfirmationFailed` impreciso | Corrigir |

### 3.4 Infraestrutura

- Substituir a infraestrutura AWS pela do Azure, mantendo `DEPLOY-AZURE.md` e `src/MeetingAgent.Web/.azure/config` sem alteração de configuração.
- Criar `.env.example` com as variáveis de ambiente suportadas.

### 3.5 Testes

- Cobrir regras de negócio sem cobertura identificada na auditoria: `Meeting`, administração de usuários, seed, validação HMAC, notificações, privacidade do áudio e scheduler.
- O projeto de testes não referencia a Web (`DependencyRules.md`, `TestingConventions.md`): a lógica testada por controller foi extraída para Application e Infrastructure.

### 3.6 Histórico do git

- Remover do histórico as senhas fixas do seed (atual e anterior), preservando mensagens, autores e datas.

## 4. Fora de escopo

- Demo offline sem Google Calendar (decisão: não alterar).
- Reorganização de pastas ou namespaces do código.
- Divisão de `ConversationFlowService`.
- Testes de atributos MVC (RNF16) e do filtro de troca de senha (RF23): sem cobertura, por regra do harness.
- Usos preexistentes de tipos de Infrastructure na Web fora de `Program.cs`.
- `feature/telegram-channel`.

## 5. Critérios de aceite

- `dotnet build` sem erros e `dotnet test` sem falhas.
- Nenhuma ocorrência das senhas antigas em qualquer commit alcançável do repositório.
- Cada regra marcada como implementada na seção 13 tem evidência no código e nos testes.
- Nenhum `ProjectReference` fora de `DependencyRules.md`.
- Mensagens de commit em Conventional Commits, em uma linha, sem coautoria de IA.

## 6. Riscos e compatibilidade

- Ambientes existentes precisam definir `UserAdmin__InitialAdminPassword` em banco novo e `Waha__HmacKey` para receber mensagens fora de Development.
- `Waha:Session` assume `default` quando não definida.
- A reescrita de histórico exige que clones anteriores sejam refeitos e não invalida cópias existentes: as senhas devem ser rotacionadas.
