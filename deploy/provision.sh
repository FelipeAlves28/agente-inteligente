#!/usr/bin/env bash
# Provisiona a infra mínima do MeetingAgent (custo baixíssimo) na conta Obra Prima - Dev.
# Cria/reaproveita: repositório ECR, security group, IAM role + instance profile e uma
# EC2 t4g.micro (arm64) na subnet application-zn-a, que se autoconfigura pelo user-data.
# Pré-requisitos: imagem já publicada no ECR e parâmetros SSM /meetingagent/* criados
# (veja DEPLOY-AWS.md, seções 1 e 2).
set -euo pipefail

export AWS_PROFILE="${AWS_PROFILE:-ObraPrima-global.administrator-443370689855}"
export AWS_DEFAULT_REGION="${AWS_DEFAULT_REGION:-us-east-1}"

VPC_ID="vpc-0acb9823a84a432d1"
SUBNET_ID="subnet-09076b2047fb4f9a1"   # obraprima-application-zn-a (privada, com rota p/ WAHA)
WAHA_CIDR="172.96.0.0/16"
APP_PORT="8080"
INSTANCE_TYPE="t4g.micro"
ECR_REPO="meetingagent"
NAME="meetingagent"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

ACCOUNT_ID="$(aws sts get-caller-identity --query Account --output text)"
echo ">> Conta ${ACCOUNT_ID} / região ${AWS_DEFAULT_REGION}"

# 1. Security Group ---------------------------------------------------------
SG_ID="$(aws ec2 describe-security-groups \
  --filters "Name=group-name,Values=${NAME}-sg" "Name=vpc-id,Values=${VPC_ID}" \
  --query 'SecurityGroups[0].GroupId' --output text 2>/dev/null || true)"
if [ "$SG_ID" = "None" ] || [ -z "$SG_ID" ]; then
  SG_ID="$(aws ec2 create-security-group --group-name "${NAME}-sg" \
    --description "MeetingAgent - webhook do WAHA" --vpc-id "$VPC_ID" \
    --query GroupId --output text)"
  aws ec2 authorize-security-group-ingress --group-id "$SG_ID" \
    --protocol tcp --port "$APP_PORT" --cidr "$WAHA_CIDR" >/dev/null
fi
echo ">> SG ${SG_ID} (ingress ${APP_PORT} de ${WAHA_CIDR}; sem SSH — acesso por SSM)"

# 2. IAM role + instance profile -------------------------------------------
ROLE="${NAME}-role"
if ! aws iam get-role --role-name "$ROLE" >/dev/null 2>&1; then
  aws iam create-role --role-name "$ROLE" \
    --assume-role-policy-document '{"Version":"2012-10-17","Statement":[{"Effect":"Allow","Principal":{"Service":"ec2.amazonaws.com"},"Action":"sts:AssumeRole"}]}' >/dev/null
  aws iam attach-role-policy --role-name "$ROLE" --policy-arn arn:aws:iam::aws:policy/AmazonSSMManagedInstanceCore
  aws iam attach-role-policy --role-name "$ROLE" --policy-arn arn:aws:iam::aws:policy/AmazonEC2ContainerRegistryReadOnly
  aws iam put-role-policy --role-name "$ROLE" --policy-name ssm-params-read --policy-document \
    "{\"Version\":\"2012-10-17\",\"Statement\":[{\"Effect\":\"Allow\",\"Action\":[\"ssm:GetParameter\",\"ssm:GetParameters\",\"ssm:GetParametersByPath\"],\"Resource\":\"arn:aws:ssm:${AWS_DEFAULT_REGION}:${ACCOUNT_ID}:parameter/meetingagent/*\"},{\"Effect\":\"Allow\",\"Action\":\"kms:Decrypt\",\"Resource\":\"*\",\"Condition\":{\"StringEquals\":{\"kms:ViaService\":\"ssm.${AWS_DEFAULT_REGION}.amazonaws.com\"}}}]}"
  aws iam create-instance-profile --instance-profile-name "$ROLE" >/dev/null
  aws iam add-role-to-instance-profile --instance-profile-name "$ROLE" --role-name "$ROLE"
  echo ">> Aguardando propagação do instance profile..."
  sleep 12
fi
echo ">> IAM ${ROLE}"

# 3. AMI Amazon Linux 2023 arm64 (parâmetro público do SSM) ----------------
AMI_ID="$(aws ssm get-parameter \
  --name /aws/service/ami-amazon-linux-latest/al2023-ami-kernel-default-arm64 \
  --query 'Parameter.Value' --output text)"
echo ">> AMI ${AMI_ID}"

# 4. EC2 --------------------------------------------------------------------
INSTANCE_ID="$(aws ec2 run-instances \
  --image-id "$AMI_ID" --instance-type "$INSTANCE_TYPE" \
  --iam-instance-profile "Name=${ROLE}" \
  --subnet-id "$SUBNET_ID" --security-group-ids "$SG_ID" \
  --no-associate-public-ip-address \
  --block-device-mappings '[{"DeviceName":"/dev/xvda","Ebs":{"VolumeSize":8,"VolumeType":"gp3","DeleteOnTermination":true}}]' \
  --metadata-options 'HttpTokens=required,HttpEndpoint=enabled' \
  --user-data "file://${SCRIPT_DIR}/user-data.sh" \
  --tag-specifications "ResourceType=instance,Tags=[{Key=Name,Value=${NAME}},{Key=project,Value=meetingagent}]" \
  --query 'Instances[0].InstanceId' --output text)"
echo ">> EC2 ${INSTANCE_ID} — aguardando running..."
aws ec2 wait instance-running --instance-ids "$INSTANCE_ID"
PRIVATE_IP="$(aws ec2 describe-instances --instance-ids "$INSTANCE_ID" \
  --query 'Reservations[0].Instances[0].PrivateIpAddress' --output text)"

echo ""
echo "=== PRONTO ==="
echo "Instance  : ${INSTANCE_ID}"
echo "IP privado: ${PRIVATE_IP}"
echo "Webhook   : http://${PRIVATE_IP}:${APP_PORT}/webhooks/whatsapp  (configure no WAHA)"
echo "UI admin  : aws ssm start-session --target ${INSTANCE_ID} \\"
echo "            --document-name AWS-StartPortForwardingSession \\"
echo "            --parameters '{\"portNumber\":[\"8080\"],\"localPortNumber\":[\"8080\"]}'"
echo "            depois abra http://localhost:8080"
echo "O container leva ~2-3 min para subir no primeiro boot (pull da imagem)."
