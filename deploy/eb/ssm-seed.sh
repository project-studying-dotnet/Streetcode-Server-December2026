#!/usr/bin/env bash
# Create the four SecureString parameters the EB stack reads at boot.
#   SSM_PREFIX=/streetcode/staging deploy/eb/ssm-seed.sh
#
# The prefix must match the SsmPrefix parameter of the CloudFormation stack. Values go through
# a private temp dir, never argv or shell history. The MS SQL password and
# the blob key come from deploy/ansible/.secrets (the values Ansible put on
# the API VM: EB uses the same database and blob key). The OAuth client secret
# is asked for, because every stack has its own GitHub OAuth App.
set -euo pipefail
export AWS_PROFILE=${AWS_PROFILE:-streetcode} AWS_REGION=${AWS_REGION:-eu-north-1}
PREFIX=${SSM_PREFIX:-/streetcode/staging}
S=$(cd "$(dirname "$0")/../ansible/.secrets" && pwd)
APP_NAME=${APP_INSTANCE_NAME:-streetcode-dev}

APP_IP=$(aws ec2 describe-instances \
  --filters "Name=tag:Name,Values=$APP_NAME" Name=instance-state-name,Values=running,stopped \
  --query 'Reservations[0].Instances[0].PrivateIpAddress' --output text)
echo "Prefix: $PREFIX"
echo "MS SQL address for the connection string: $APP_IP"

read -rsp "Client secret of this stack's GitHub OAuth App: " oauth; echo
[[ -n "$oauth" ]] || { echo "empty secret" >&2; exit 1; }

umask 077; tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
# The deploy role prefixes the generated SA password with "Sc1-"
fmt='Server=%s,1433;Database=StreetcodeDb;User Id=sa;Password=%s;TrustServerCertificate=True;MultipleActiveResultSets=true'  # gitleaks:allow (format string)
printf "$fmt" "$APP_IP" "Sc1-$(tr -d '\n' < "$S/sa_password")" > "$tmp/db"
tr -d '\n' < "$S/blob_store_key" > "$tmp/blob"
printf '%s' "$oauth" > "$tmp/oauth"; unset oauth
# A fresh cookie secret: stacks never share sign-in sessions
openssl rand -hex 16 | tr -d '\n' > "$tmp/cookie"

put() {
  local name=$1 file=$2
  aws ssm put-parameter --type SecureString --overwrite \
    --name "$PREFIX/$name" --value "file://$file" >/dev/null
  echo "ok  $PREFIX/$name"
}
put db_connection_string       "$tmp/db"
put blob_store_key             "$tmp/blob"
put oauth2_proxy_client_secret "$tmp/oauth"
put oauth2_proxy_cookie_secret "$tmp/cookie"
