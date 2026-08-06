#!/usr/bin/env bash
# Encerra a cobrança do MeetingAgent. Por padrão só TERMINA a(s) instância(s) EC2
# (e o EBS com DeleteOnTermination), que é o que gera custo por hora.
# Passe --all para remover também SG, IAM role/profile, repositório ECR e parâmetros SSM.
set -euo pipefail

export AWS_PROFILE="${AWS_PROFILE:-ObraPrima-global.administrator-443370689855}"
export AWS_DEFAULT_REGION="${AWS_DEFAULT_REGION:-us-east-1}"
NAME="meetingagent"

IDS="$(aws ec2 describe-instances \
  --filters "Name=tag:project,Values=meetingagent" \
            "Name=instance-state-name,Values=pending,running,stopping,stopped" \
  --query 'Reservations[].Instances[].InstanceId' --output text)"
if [ -n "$IDS" ]; then
  echo ">> Terminando: $IDS"
  aws ec2 terminate-instances --instance-ids $IDS >/dev/null
  aws ec2 wait instance-terminated --instance-ids $IDS
  echo ">> Instâncias terminadas (EBS removido). Cobrança de compute encerrada."
else
  echo ">> Nenhuma instância ativa."
fi

if [ "${1:-}" = "--all" ]; then
  echo ">> Removendo recursos de suporte..."
  SG_ID="$(aws ec2 describe-security-groups --filters "Name=group-name,Values=${NAME}-sg" \
    --query 'SecurityGroups[0].GroupId' --output text 2>/dev/null || true)"
  [ "$SG_ID" != "None" ] && [ -n "$SG_ID" ] && aws ec2 delete-security-group --group-id "$SG_ID" || true
  aws iam remove-role-from-instance-profile --instance-profile-name "${NAME}-role" --role-name "${NAME}-role" 2>/dev/null || true
  aws iam delete-instance-profile --instance-profile-name "${NAME}-role" 2>/dev/null || true
  aws iam delete-role-policy --role-name "${NAME}-role" --policy-name ssm-params-read 2>/dev/null || true
  aws iam detach-role-policy --role-name "${NAME}-role" --policy-arn arn:aws:iam::aws:policy/AmazonSSMManagedInstanceCore 2>/dev/null || true
  aws iam detach-role-policy --role-name "${NAME}-role" --policy-arn arn:aws:iam::aws:policy/AmazonEC2ContainerRegistryReadOnly 2>/dev/null || true
  aws iam delete-role --role-name "${NAME}-role" 2>/dev/null || true
  aws ecr delete-repository --repository-name "${NAME}" --force 2>/dev/null || true
  for p in OpenAI__ApiKey Smtp__Password Waha__ApiKey Waha__HmacKey GoogleServiceAccountJson; do
    aws ssm delete-parameter --name "/meetingagent/${p}" 2>/dev/null || true
  done
  echo ">> Suporte removido."
fi
