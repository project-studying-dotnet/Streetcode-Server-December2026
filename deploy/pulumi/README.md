# Staging alarms with Pulumi (#137)

CloudWatch alarms for the staging, described in C#. It is a separate stack: the
CloudFormation stacks are not touched.

| Alarm | Fires when |
|---|---|
| `streetcode-staging-alb-5xx` | more than 5 responses with 5xx in 5 minutes |
| `streetcode-staging-unhealthy-hosts` | an instance fails the health check for 10 minutes |
| `streetcode-staging-rds-free-storage` | the database has less than 2 GB free |

Alarms send an e-mail through the SNS topic `streetcode-staging-alerts`.

## Before the first run

- .NET 10 SDK, the [Pulumi CLI](https://www.pulumi.com/docs/iac/download-install/)
  and the AWS profile `streetcode`.
- The state bucket, once per account: `state.yaml`
  (stack `streetcode-pulumi-state`).
- The address for the alerts in SSM:
  `aws ssm put-parameter --name /streetcode/staging/alert_email --type String --value <e-mail>`

## Usage

```bash
export AWS_PROFILE=streetcode AWS_REGION=eu-north-1
export PULUMI_CONFIG_PASSPHRASE=
pulumi login s3://streetcode-pulumi-state-<account_id>-eu-north-1
cd deploy/pulumi
pulumi stack select --create staging
pulumi preview
pulumi up
```

The passphrase is empty on purpose: the configuration holds no secrets, and the
state bucket is private and encrypted. Do not add secrets to this stack without
changing that.

AWS sends a confirmation letter to the address after the first `pulumi up`;
alerts arrive only after the link in it is opened.

## Removing

```bash
pulumi destroy
```
