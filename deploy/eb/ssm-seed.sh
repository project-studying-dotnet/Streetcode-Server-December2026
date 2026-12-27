#!/usr/bin/env bash
# Create the four SecureString parameters the EB stack reads at deploy time.
#   SSM_PREFIX=/streetcode/staging deploy/eb/ssm-seed.sh
#
# The prefix must match the SsmPrefix parameter of the CloudFormation stack. Values go through
# a private temp dir, never argv or shell history. The database connection
# string and the blob key are never overwritten: a missing connection string
# gets a placeholder (the RDS login is created after the stack, see README),
# a missing blob key is generated. The OAuth client secret is asked for,
# because every stack has its own GitHub OAuth App.
set -euo pipefail
export AWS_PROFILE=${AWS_PROFILE:-streetcode} AWS_REGION=${AWS_REGION:-eu-north-1}
PREFIX=${SSM_PREFIX:-/streetcode/staging}
echo "Prefix: $PREFIX"

read -rsp "Client secret of this stack's GitHub OAuth App: " oauth; echo
[[ -n "$oauth" ]] || { echo "empty secret" >&2; exit 1; }

umask 077; tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
printf '%s' "$oauth" > "$tmp/oauth"; unset oauth
# A fresh cookie secret: stacks never share sign-in sessions
openssl rand -hex 16 | tr -d '\n' > "$tmp/cookie"

put() {
  local name=$1 file=$2
  aws ssm put-parameter --type SecureString --overwrite \
    --name "$PREFIX/$name" --value "file://$file" >/dev/null
  echo "ok  $PREFIX/$name"
}
exists() {
  local name=$1
  aws ssm get-parameter --name "$PREFIX/$name" >/dev/null 2>"$tmp/err" && return 0
  grep -q ParameterNotFound "$tmp/err" && return 1
  cat "$tmp/err" >&2; exit 1
}
if exists db_connection_string; then
  echo "kept $PREFIX/db_connection_string"
else
  printf 'Server=CHANGE-ME' > "$tmp/db"
  put db_connection_string "$tmp/db"
fi
if exists blob_store_key; then
  echo "kept $PREFIX/blob_store_key"
else
  openssl rand -hex 16 | tr -d '\n' > "$tmp/blob"
  put blob_store_key "$tmp/blob"
fi
put oauth2_proxy_client_secret "$tmp/oauth"
put oauth2_proxy_cookie_secret "$tmp/cookie"
