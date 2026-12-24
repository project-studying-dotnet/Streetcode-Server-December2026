#!/usr/bin/env bash
# Looks up the current resource IDs and creates or updates the dashboard stack.
# Usage: AWS_PROFILE=streetcode bash deploy/monitoring/deploy.sh
set -euo pipefail

export AWS_REGION="${AWS_REGION:-eu-north-1}" AWS_PAGER=""
env_name="${ENV_NAME:-streetcode-staging}"
jenkins_name="${JENKINS_NAME:-streetcode-dev}"
dir="$(cd "$(dirname "$0")" && pwd)"

# Fail with a clear message instead of passing an empty value or "None" on.
need() {
  [[ -n "$2" && "$2" != "None" && "$2" != *[[:space:]]* ]] || {
    echo "Expected exactly one $1, got: '$2'" >&2
    exit 1
  }
}

eb() {
  aws elasticbeanstalk describe-environment-resources \
    --environment-name "$env_name" --query "$1" --output text
}

asg="$(eb 'EnvironmentResources.AutoScalingGroups[].Name')"
need "Auto Scaling group" "$asg"
lb_arn="$(eb 'EnvironmentResources.LoadBalancers[].Name')"
need "load balancer" "$lb_arn"
tg_arn="$(aws elbv2 describe-target-groups --load-balancer-arn "$lb_arn" \
  --query 'TargetGroups[].TargetGroupArn' --output text)"
need "target group" "$tg_arn"
jenkins_id="$(aws ec2 describe-instances \
  --filters "Name=tag:Name,Values=$jenkins_name" \
    'Name=instance-state-name,Values=pending,running,stopping,stopped' \
  --query 'Reservations[].Instances[].InstanceId' --output text)"
need "Jenkins instance" "$jenkins_id"
db="$(aws rds describe-db-instances --db-instance-identifier "$env_name" \
  --query 'DBInstances[].DBInstanceIdentifier' --output text)"
need "database" "$db"
fs="$(aws efs describe-file-systems \
  --query "FileSystems[?starts_with(Name || '', '${env_name%-staging}')].FileSystemId" \
  --output text)"
need "file system" "$fs"

aws cloudformation deploy \
  --stack-name streetcode-monitoring \
  --template-file "$dir/cloudwatch-dashboard.yaml" \
  --no-fail-on-empty-changeset \
  --parameter-overrides \
    "AutoScalingGroupName=$asg" \
    "JenkinsInstanceId=$jenkins_id" \
    "LoadBalancer=${lb_arn#*:loadbalancer/}" \
    "TargetGroup=${tg_arn##*:}" \
    "DBInstanceIdentifier=$db" \
    "FileSystemId=$fs"

aws cloudformation describe-stacks --stack-name streetcode-monitoring \
  --query 'Stacks[0].Outputs[0].OutputValue' --output text
