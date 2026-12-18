#!/usr/bin/env bash
# Create or update the staging stacks (#36).
#   deploy/eb/cloudformation/deploy.sh dns       # step 1: the Route 53 zone
#   deploy/eb/cloudformation/deploy.sh staging   # step 2: EB, ALB, ECR, EFS, IAM
#
# Settings come from the environment, nothing secret among them:
#   DOMAIN_NAME      zone of the site, e.g. staging.example.org   (required)
#   ADMIN_CIDR       your public IP as /32                         (required, staging)
#   OAUTH_CLIENT_ID  client ID of the GitHub OAuth App             (required, staging)
#   HTTP_CIDR, SITE_SUBDOMAIN, OAUTH_GITHUB_USERS, NAME_PREFIX, SSM_PREFIX,
#   SCHEDULE_ENABLED, RUNNING, LIVE_SQL_ACCESS: see the stack parameters
# The VPC, its default subnets and the API VM's security group are looked
# up, not typed. Secrets are in SSM already (deploy/eb/ssm-seed.sh).
set -euo pipefail
export AWS_PROFILE=${AWS_PROFILE:-streetcode} AWS_REGION=${AWS_REGION:-eu-north-1}
here=$(cd "$(dirname "$0")" && pwd)
prefix=${NAME_PREFIX:-streetcode}
: "${DOMAIN_NAME:?set DOMAIN_NAME}"

case ${1:-} in
  dns)
    aws cloudformation deploy --stack-name "$prefix-dns" \
      --template-file "$here/dns.yaml" --no-fail-on-empty-changeset \
      --parameter-overrides "DomainName=$DOMAIN_NAME"
    echo "Add these NS records for $DOMAIN_NAME in the parent zone:"
    aws cloudformation describe-stacks --stack-name "$prefix-dns" \
      --query "Stacks[0].Outputs[?OutputKey=='NameServers'].OutputValue" --output text
    ;;
  staging)
    : "${ADMIN_CIDR:?set ADMIN_CIDR}" "${OAUTH_CLIENT_ID:?set OAUTH_CLIENT_ID}"
    zone=$(aws cloudformation describe-stacks --stack-name "$prefix-dns" \
      --query "Stacks[0].Outputs[?OutputKey=='HostedZoneId'].OutputValue" --output text)
    vpc=$(aws ec2 describe-vpcs --filters Name=is-default,Values=true \
      --query 'Vpcs[0].VpcId' --output text)
    subnets=$(aws ec2 describe-subnets \
      --filters "Name=vpc-id,Values=$vpc" Name=default-for-az,Values=true \
      --query 'Subnets[].SubnetId' --output text | tr '\t' ',')
    app_sg=$(aws ec2 describe-security-groups \
      --filters "Name=vpc-id,Values=$vpc" "Name=group-name,Values=${APP_SG_NAME:-streetcode-app}" \
      --query 'SecurityGroups[0].GroupId' --output text)
    [[ $app_sg == sg-* ]] || { echo "API VM security group not found" >&2; exit 1; }

    aws cloudformation deploy --stack-name "$prefix-staging" \
      --template-file "$here/staging.yaml" --no-fail-on-empty-changeset \
      --capabilities CAPABILITY_NAMED_IAM CAPABILITY_AUTO_EXPAND \
      --parameter-overrides \
        "NamePrefix=$prefix" \
        "SsmPrefix=${SSM_PREFIX:-/streetcode/staging}" \
        "VpcId=$vpc" "SubnetIds=$subnets" "AppSecurityGroupId=$app_sg" \
        "LiveSqlAccess=${LIVE_SQL_ACCESS:-true}" \
        "AdminCidr=$ADMIN_CIDR" "HttpCidr=${HTTP_CIDR:-}" \
        "DomainName=$DOMAIN_NAME" "HostedZoneId=$zone" \
        "SiteSubdomain=${SITE_SUBDOMAIN:-}" \
        "OAuthClientId=$OAUTH_CLIENT_ID" \
        "OAuthGithubUsers=${OAUTH_GITHUB_USERS:-}" \
        "Running=${RUNNING:-true}" "ScheduleEnabled=${SCHEDULE_ENABLED:-true}"
    aws cloudformation describe-stacks --stack-name "$prefix-staging" \
      --query 'Stacks[0].Outputs[].[OutputKey,OutputValue]' --output table
    ;;
  *)
    echo "usage: $0 dns|staging" >&2
    exit 2
    ;;
esac
