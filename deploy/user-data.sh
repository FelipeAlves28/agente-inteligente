#!/usr/bin/env bash
# User-data da EC2 (Amazon Linux 2023, arm64). Roda uma vez no primeiro boot:
# instala Docker, lê os segredos do SSM, monta o compose e sobe o container.
set -euxo pipefail

REGION="us-east-1"
ACCOUNT_ID="443370689855"
ECR_REPO="meetingagent"
ECR_URI="${ACCOUNT_ID}.dkr.ecr.${REGION}.amazonaws.com/${ECR_REPO}:latest"
APP_DIR="/opt/meetingagent"
APP_UID="1654"   # usuário não-root das imagens .NET

dnf -y install docker awscli
systemctl enable --now docker

# Plugin docker compose (arm64)
mkdir -p /usr/libexec/docker/cli-plugins
curl -fsSL "https://github.com/docker/compose/releases/download/v2.29.7/docker-compose-linux-aarch64" \
  -o /usr/libexec/docker/cli-plugins/docker-compose
chmod +x /usr/libexec/docker/cli-plugins/docker-compose

mkdir -p "${APP_DIR}/data" "${APP_DIR}/secrets"
chown -R "${APP_UID}:${APP_UID}" "${APP_DIR}/data"

# Segredos do SSM -> .env
get() { aws ssm get-parameter --region "$REGION" --with-decryption --name "$1" --query Parameter.Value --output text; }
# HmacKey é opcional: ausente => vazio => validação de HMAC desligada (modo atual do código).
get_opt() { aws ssm get-parameter --region "$REGION" --with-decryption --name "$1" --query Parameter.Value --output text 2>/dev/null || echo ""; }
{
  echo "OpenAI__ApiKey=$(get /meetingagent/OpenAI__ApiKey)"
  echo "Smtp__Password=$(get /meetingagent/Smtp__Password)"
  echo "Waha__ApiKey=$(get /meetingagent/Waha__ApiKey)"
  echo "Waha__HmacKey=$(get_opt /meetingagent/Waha__HmacKey)"
} > "${APP_DIR}/.env"

# JSON do service account do Google (opcional). Se o parâmetro existir, materializa o
# arquivo e aponta o caminho; senão deixa o caminho VAZIO para o app usar o calendário
# no-op. Em ambos os casos sobrescreve o valor embutido no appsettings.json.
if aws ssm get-parameter --region "$REGION" --name /meetingagent/GoogleServiceAccountJson >/dev/null 2>&1; then
  get /meetingagent/GoogleServiceAccountJson > "${APP_DIR}/secrets/google-sa.json"
  chown "${APP_UID}:${APP_UID}" "${APP_DIR}/secrets/google-sa.json"
  echo "GoogleCalendar__ServiceAccountJsonPath=/secrets/google-sa.json" >> "${APP_DIR}/.env"
else
  echo "GoogleCalendar__ServiceAccountJsonPath=" >> "${APP_DIR}/.env"
fi
chmod 600 "${APP_DIR}/.env"

cat > "${APP_DIR}/docker-compose.yml" <<EOF
services:
  app:
    image: ${ECR_URI}
    restart: unless-stopped
    ports:
      - "8080:8080"
    env_file: [ .env ]
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_URLS: http://+:8080
      ConnectionStrings__Default: "Data Source=/data/meetingagent.db"
    volumes:
      - ${APP_DIR}/data:/data
      - ${APP_DIR}/secrets:/secrets:ro
EOF

aws ecr get-login-password --region "$REGION" \
  | docker login --username AWS --password-stdin "${ACCOUNT_ID}.dkr.ecr.${REGION}.amazonaws.com"

cd "${APP_DIR}"
docker compose pull
docker compose up -d

# Túnel público (Cloudflare Quick Tunnel) para revisão externa — expõe :8080 como URL HTTPS,
# sem abrir porta de entrada (conexão de saída do cloudflared). A URL é aleatória e muda a cada
# restart do serviço. Para obter a URL atual:
#   journalctl -u cloudflared-quick --no-pager | grep -Eo 'https://[a-z0-9-]+\.trycloudflare\.com' | tail -1
curl -fsSL https://github.com/cloudflare/cloudflared/releases/latest/download/cloudflared-linux-arm64 -o /usr/local/bin/cloudflared
chmod +x /usr/local/bin/cloudflared
cat > /etc/systemd/system/cloudflared-quick.service <<'UNIT'
[Unit]
Description=cloudflared quick tunnel
After=network-online.target docker.service

[Service]
ExecStart=/usr/local/bin/cloudflared tunnel --no-autoupdate --url http://localhost:8080
Restart=always
RestartSec=5
User=root

[Install]
WantedBy=multi-user.target
UNIT
systemctl daemon-reload
systemctl enable --now cloudflared-quick
