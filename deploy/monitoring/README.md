# CloudWatch dashboard

`Streetcode-staging` in `eu-north-1` shows built-in AWS metrics for the
application nodes, the Jenkins VM, the load balancer, RDS and EFS.

## Deploy

```bash
AWS_PROFILE=streetcode bash deploy/monitoring/deploy.sh
```

Run it again after a resource is recreated (new Auto Scaling group, load
balancer or VM): the dashboard refers to resources by ID.

## Limits

- Memory and disk usage of the VMs are not collected: that needs the CloudWatch
  agent, which publishes custom metrics.
- Built-in public dashboard sharing creates Amazon Cognito resources in
  `us-east-1`, which the organisation's SCP denies. Use the page below instead.

## Public page (no authentication)

A Lambda function URL that renders the dashboard graphs as PNG images:

```bash
aws cloudformation deploy --profile streetcode --region eu-north-1 \
  --stack-name streetcode-dashboard-page \
  --template-file deploy/monitoring/public-page.yaml \
  --capabilities CAPABILITY_IAM
```

The page also lists the alarms of the last 7 days (`deploy/pulumi`). For 5xx
it counts the failed requests from the web container log and shows known paths
only (`/oauth2/callback`, `/api/<controller>/<action>`), without query strings,
addresses or user names.

Anyone with the URL sees staging load and errors. The page is cached for
5 minutes because `GetMetricWidgetImage` is billed. To take it down:

```bash
aws cloudformation delete-stack --profile streetcode --region eu-north-1 \
  --stack-name streetcode-dashboard-page
```

## Teardown after the course (22.01.2027)

Both stacks are independent of the application stacks. Delete the public page
first, then the dashboard:

```bash
export AWS_PROFILE=streetcode AWS_REGION=eu-north-1
aws cloudformation delete-stack --stack-name streetcode-dashboard-page
aws cloudformation delete-stack --stack-name streetcode-monitoring
```

Check that neither is left:

```bash
aws cloudformation list-stacks --stack-status-filter CREATE_COMPLETE UPDATE_COMPLETE DELETE_FAILED --query 'StackSummaries[].StackName'
```
