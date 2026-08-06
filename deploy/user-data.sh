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
{
  echo "OpenAI__ApiKey=$(get /meetingagent/OpenAI__ApiKey)"
  echo "Smtp__Password=$(get /meetingagent/Smtp__Password)"
  echo "Waha__ApiKey=$(get /meetingagent/Waha__ApiKey)"
  echo "Waha__HmacKey=$(get /meetingagent/Waha__HmacKey)"
} > "${APP_DIR}/.env"
chmod 600 "${APP_DIR}/.env"

# JSON do service account do Google (opcional; só se o parâmetro existir)
if aws ssm get-parameter --region "$REGION" --name /meetingagent/GoogleServiceAccountJson >/dev/null 2>&1; then
  get /meetingagent/GoogleServiceAccountJson > "${APP_DIR}/secrets/google-sa.json"
  chown "${APP_UID}:${APP_UID}" "${APP_DIR}/secrets/google-sa.json"
fi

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
      GoogleCalendar__ServiceAccountJsonPath: "/secrets/google-sa.json"
    volumes:
      - ${APP_DIR}/data:/data
      - ${APP_DIR}/secrets:/secrets:ro
EOF

aws ecr get-login-password --region "$REGION" \
  | docker login --username AWS --password-stdin "${ACCOUNT_ID}.dkr.ecr.${REGION}.amazonaws.com"

cd "${APP_DIR}"
docker compose pull
docker compose up -d
