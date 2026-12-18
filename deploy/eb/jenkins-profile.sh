#!/usr/bin/env bash
# Put the Jenkins instance profile of the staging stack on the API VM, or
# take it off. CloudFormation cannot attach a profile to an instance it does
# not manage, so this runs once after the stack (cloudformation/deploy.sh).
#   deploy/eb/jenkins-profile.sh attach|detach [instance id] [profile name]
# Defaults: the VM tagged APP_INSTANCE_NAME, the profile <NAME_PREFIX>-jenkins.
# Idempotent; refuses to replace a profile it did not put there.
set -euo pipefail
export AWS_PROFILE=${AWS_PROFILE:-streetcode} AWS_REGION=${AWS_REGION:-eu-north-1}
action=${1:-}
instance=${2:-$(aws ec2 describe-instances \
  --filters "Name=tag:Name,Values=${APP_INSTANCE_NAME:-streetcode-dev}" \
  Name=instance-state-name,Values=running,stopped \
  --query 'Reservations[0].Instances[0].InstanceId' --output text)}
profile=${3:-${NAME_PREFIX:-streetcode}-jenkins}
[[ $instance == i-* ]] || { echo "API VM not found" >&2; exit 1; }

read -r assoc arn < <(aws ec2 describe-iam-instance-profile-associations \
  --filters "Name=instance-id,Values=$instance" Name=state,Values=associated,associating \
  --query 'IamInstanceProfileAssociations[0].[AssociationId,IamInstanceProfile.Arn]' \
  --output text)

case $action in
  attach)
    if [[ $assoc == None ]]; then
      aws ec2 associate-iam-instance-profile --instance-id "$instance" \
        --iam-instance-profile "Name=$profile" >/dev/null
      echo "attached $profile to $instance"
    elif [[ $arn == */$profile ]]; then
      echo "$profile already on $instance"
    else
      echo "$instance already has $arn; not replacing it" >&2
      exit 1
    fi
    ;;
  detach)
    if [[ $assoc != None && $arn == */$profile ]]; then
      aws ec2 disassociate-iam-instance-profile --association-id "$assoc" >/dev/null
      echo "detached $profile from $instance"
    else
      echo "$profile is not on $instance, nothing to do"
    fi
    ;;
  *)
    echo "usage: $0 attach|detach [instance id] [profile name]" >&2
    exit 2
    ;;
esac
