# Deploy AWS — MeetingAgent (custo baixíssimo)

Publicação do MeetingAgent.Web em uma única EC2 `t4g.micro` (ARM) na VPC `obraprima`,
alcançando o WAHA pelo peering existente. Sem ALB, sem RDS (SQLite em EBS), sem IP público.
Acesso à UI por túnel do SSM Session Manager.

## Topologia

- Conta `443370689855` (Obra Prima - Dev), região `us-east-1`.
- VPC `vpc-0acb9823a84a432d1`, subnet `subnet-09076b2047fb4f9a1` (`application-zn-a`, privada).
- WAHA em `172.96.0.0/16` (conta `015256609190`), alcançável via peering `pcx-0b92bdccef956268e`.
- Webhook: `POST /webhooks/whatsapp` na porta `8080`.

## Custo estimado

`t4g.micro` ~US$0,0084/h + EBS 8 GB gp3 ~US$0,64/mês. ~US$7/mês se ligado 24/7;
**menos de US$1 para um teste de 3–4 dias**. Para zerar: `teardown.sh` (termina EC2 + EBS).

## Pré-requisitos

- AWS CLI logado no profile `ObraPrima-global.administrator-443370689855` (SSO).
- Docker com buildx (para gerar imagem arm64) na máquina de build.
- Session Manager plugin instalado (para o túnel da UI).

---

## 1. Segredos no SSM Parameter Store (SecureString, grátis)

Rode uma vez. Os valores saem do seu ambiente local (User Secrets), não do repositório.

```bash
export AWS_PROFILE=ObraPrima-global.administrator-443370689855
export AWS_DEFAULT_REGION=us-east-1

put() { aws ssm put-parameter --type SecureString --overwrite --name "$1" --value "$2"; }
put /meetingagent/OpenAI__ApiKey  "sk-...";        # chave da OpenAI (rotacione a antiga!)
put /meetingagent/Smtp__Password  "...";           # app-password do Gmail
put /meetingagent/Waha__ApiKey    "key_...";       # ApiKey do WAHA
put /meetingagent/Waha__HmacKey   "";              # HMAC do webhook (defina junto com o WAHA)
```

**Google Calendar (opcional).** O provider lê um arquivo (`GoogleCredential.FromFile`),
então o JSON inteiro vai como um único SecureString e o `user-data` o materializa em
`/secrets/google-sa.json` no container. Sem este parâmetro, o app roda sem calendário.

```bash
aws ssm put-parameter --type SecureString --overwrite \
  --name /meetingagent/GoogleServiceAccountJson \
  --value file://"C:/Trabalho/Hackthon - Credenciais API Calendar/meeting-agent-504320-edd4a9220082.json"
```

> O JSON de service account tem ~2,3 KB e cabe no limite de 4 KB do tier Standard. Se um dia
> passar de 4 KB, use `--tier Advanced` (US$0,05/parâmetro/mês) ou guarde o arquivo no S3.

## 2. Build e push da imagem (arm64) para o ECR

```bash
export AWS_PROFILE=ObraPrima-global.administrator-443370689855
export AWS_DEFAULT_REGION=us-east-1
ACCOUNT_ID=443370689855
ECR=$ACCOUNT_ID.dkr.ecr.us-east-1.amazonaws.com/meetingagent

# cria o repositório (idempotente)
aws ecr describe-repositories --repository-names meetingagent >/dev/null 2>&1 \
  || aws ecr create-repository --repository-name meetingagent --image-scanning-configuration scanOnPush=true

# login e build arm64 (rode na RAIZ do repositório)
aws ecr get-login-password | docker login --username AWS --password-stdin $ACCOUNT_ID.dkr.ecr.us-east-1.amazonaws.com
docker buildx build --platform linux/arm64 -t $ECR:latest --push .
```

## 3. Provisionar a EC2

```bash
bash deploy/provision.sh
```

Cria SG, IAM role/instance-profile e sobe a `t4g.micro`. Ao final imprime o `InstanceId`,
o IP privado e o comando do túnel. O container leva ~2–3 min no primeiro boot.

## 4. Configurar o WAHA (lado da conta 015256609190)

Peça ao responsável pelo WAHA para apontar o webhook da sessão para:

```
http://<IP_PRIVADO_DA_EC2>:8080/webhooks/whatsapp
```

e definir a chave HMAC (`WHATSAPP_HOOK_HMAC_KEY`) com o mesmo valor de
`/meetingagent/Waha__HmacKey`. Assim a validação de assinatura do webhook fica ativa.

## 5. Acessar a UI admin (túnel SSM, sem porta aberta)

```bash
aws ssm start-session --target <InstanceId> \
  --document-name AWS-StartPortForwardingSession \
  --parameters '{"portNumber":["8080"],"localPortNumber":["8080"]}'
```

Depois abra `http://localhost:8080`.

## 5b. Acesso público para a equipe de revisão (Cloudflare Tunnel)

O `user-data` sobe um `cloudflared` (systemd `cloudflared-quick`) que expõe a `:8080` como
uma URL HTTPS pública, sem abrir porta de entrada. Para descobrir a URL atual:

```bash
aws ssm start-session --target <InstanceId>
sudo journalctl -u cloudflared-quick --no-pager | grep -Eo 'https://[a-z0-9-]+\.trycloudflare\.com' | tail -1
```

Login de revisão (admin semeado): `admin@meetingagent.local` / `***REMOVED***`.

> A URL do quick tunnel é **aleatória e muda** a cada restart da instância ou do serviço. Para
> uma URL fixa, use um named tunnel do Cloudflare (requer conta + token) em vez do quick tunnel.
> Como o app fica público, troque a senha do admin semeado antes de compartilhar.

## 6. Validar

- Logs do boot: `aws ssm start-session --target <InstanceId>` e depois `sudo docker logs -f $(sudo docker ps -q)`.
- Webhook: um POST de teste do WAHA deve retornar 200.
- Envio: dispare uma mensagem pelo app e confirme a entrega (lembre que o serviço WAHA
  precisa estar de pé — no último diagnóstico o ALB do WAHA retornava 503).

## 7. Encerrar (parar de pagar)

```bash
bash deploy/teardown.sh          # termina a EC2 + EBS (encerra o custo por hora)
bash deploy/teardown.sh --all    # remove também SG, IAM, ECR e parâmetros SSM
```

Observação: neste modelo o SQLite vive no EBS da instância; ao terminar, os dados são
descartados e o `DatabaseSeeder` recria o schema no próximo boot. Para preservar dados,
faça backup do `.db` (ex.: cópia para S3) antes do teardown.

---

## Segurança

- Segredos ficam no SSM (SecureString) e são injetados como variáveis de ambiente — nunca
  no `appsettings.json` versionado.
- As chaves que estavam no repositório (OpenAI, SMTP, WAHA) devem ser **rotacionadas**,
  pois permanecem no histórico do git.
- O SG só libera a `8080` vinda de `172.96.0.0/16`; administração é via SSM (sem porta 22).
