# Staging on AWS Elastic Beanstalk (#36)

One Elastic Beanstalk environment behind an Application Load Balancer,
2–4 instances in every AZ of the default VPC, Docker on Amazon Linux 2023.
The infrastructure is CloudFormation (`cloudformation/`); Jenkins builds the
images and rolls them out.

```
browser ──▶ Route 53: <domain>            (subdomain delegated to Route 53)
   ──443──▶ Application Load Balancer     ACM certificate, TLS 1.2/1.3, 80 → nginx → 301
   ──80───▶ EB instances, Auto Scaling 2..4 (t3.small, CPU > 60 % adds one)
              web          nginx: React client, /api and /swagger to the API, /healthz for the ALB
               ├─▶ oauth2-proxy   GitHub sign-in (team members only), session in the cookie
               └─▶ api            Streetcode API
                            │ 1433, from the EB security group only
                            ▼
             API VM (streetcode-dev): socat proxy → MS SQL 2022 (Docker) + Jenkins
```

| Piece | Where | Why |
|---|---|---|
| Images | ECR `<prefix>-api`, `<prefix>-web` (immutable tags, scan on push) | Jenkins builds, EB pulls |
| Bundles | S3 `<prefix>-eb-versions-<account>` (private, TLS only, 30 days, access logs) | one zip per build, pins image tags |
| Uploads | regional EFS, a mount target per subnet, TLS + IAM mount | shared by all instances, survive replacement |
| Domain, TLS | Route 53 zone (`dns.yaml`), ACM certificate on the ALB | see [Domain](#domain) |
| Secrets | SSM Parameter Store `<ssm prefix>/*` (SecureString) | EB injects them at boot, nothing in git or in the stack |
| On/off | `Running`, or the nightly schedule `ScheduleEnabled` | see [Switching on and off](#switching-on-and-off) |

`<prefix>` is the stack parameter `NamePrefix` (default `streetcode`),
`<ssm prefix>` is `SsmPrefix` (default `/streetcode/staging`).

## Files

- `cloudformation/dns.yaml`: the Route 53 zone of the site domain (stack `<prefix>-dns`)
- `cloudformation/staging.yaml`: ECR, S3, EFS, security groups, IAM, ACM,
  the EB application and environment, the DNS record (stack `<prefix>-staging`)
- `cloudformation/deploy.sh`: creates or updates either stack; looks up the
  default VPC, its subnets and the API VM's security group
- `bundle/`: what EB runs: `docker-compose.yml` and platform hooks
  - `prebuild/00_imds.sh` blocks the instance metadata service for containers,
    `01_efs.sh` mounts EFS (remounts if root cannot write),
    `02_ecr_login.sh` logs Docker in to ECR
  - `predeploy/01_split_env.sh` gives each container only its own variables
- `web/`: nginx + client image (TLS ends on the ALB)
- `package.sh`: builds the bundle zip with pinned image references
- `jenkins-deploy.sh`: push to ECR, upload the bundle, update the
  environment, then check the version and the load balancer targets
- `jenkins-profile.sh`: puts the Jenkins instance profile on the API VM
- `ssm-seed.sh`: creates the four SSM parameters
- `../ansible/roles/eb_sql_proxy`: MS SQL on the VM's private address for EB

## First rollout

Run from your machine with the `streetcode` AWS profile (`eu-north-1`; other
regions are blocked by the organisation's SCP). Order matters.

### 1. GitHub OAuth App

One OAuth App per stack: it has a single callback host. Create it under the
organisation (or your own account); the callback is set in step 6. An org
with OAuth App restrictions must approve it before org and team membership
can be checked; until then `OAUTH_GITHUB_USERS` lets listed logins in.

### 2. Secrets in SSM

EB fails the deployment if a referenced parameter is missing, so create
them first. Keep secrets alphanumeric: EB escapes `$` in the `.env` it writes.

```bash
deploy/eb/ssm-seed.sh
```

Optional integrations (Monobank, Instagram, SMTP): create the parameter under
the same prefix and add one `environmentsecrets` line for it in
`staging.yaml`, next to the four there.

### 3. Domain

```bash
export DOMAIN_NAME=<the delegated subdomain>
deploy/eb/cloudformation/deploy.sh dns
```

Add the four name servers it prints as `NS` records of the subdomain in the
parent zone. Check: `dig +short NS <domain>` shows the AWS servers.

### 4. Staging stack

```bash
export ADMIN_CIDR=$(curl -s https://checkip.amazonaws.com)/32
export OAUTH_CLIENT_ID=<client id of the OAuth App>
deploy/eb/cloudformation/deploy.sh staging
```

Optional: `HTTP_CIDR` (who may open the site, default `ADMIN_CIDR`),
`SITE_SUBDOMAIN`, `OAUTH_GITHUB_USERS`, `RUNNING`, `SCHEDULE_ENABLED`.
The stack waits until ACM sees its validation record (up to 30 minutes),
then creates the environment (about 15 minutes). The environment starts
with the EB sample app; the real stack arrives with the first deploy.

The one change outside the stack is the 1433 rule on the API VM's security
group (`LiveSqlAccess`).

### 5. MS SQL for EB

MS SQL listens on 127.0.0.1 on the VM. A socat container on the host network
forwards the VM's private address to it, and firewalld lets the VPC in.
Neither touches the running API or MS SQL containers:

```bash
cd deploy/ansible && ansible-playbook site.yml --tags eb_sql
```

Check from an EB instance (SSM Run Command):
`timeout 3 bash -c '</dev/tcp/<VM private ip>/1433' && echo open`.
`No route to host` means firewalld; a timeout means the security group.

### 6. Callback URL

In the GitHub OAuth App set the homepage to the stack output `SiteUrl` and
the callback to `<SiteUrl>/oauth2/callback`.

### 7. Jenkins

Jenkins runs on the API VM and deploys with the VM's instance role:

```bash
deploy/eb/jenkins-profile.sh attach
ssh streetcode-dev hostname    # SSM still works
```

The profile also carries `AmazonSSMManagedInstanceCore`: the VM reaches SSM
through Default Host Management, and once it has a profile the agent may
switch to it. `jenkins-profile.sh detach` takes the profile off again.

Then set `EB_DEPLOY = 'true'` in the `Jenkinsfile` (a PR to `dev`). Every
green build runs: build and test → API and web images → Trivy (fixable
CRITICAL fails the web image, marks the API unstable) → push to ECR →
bundle to S3 → `update-environment` → check that the environment runs the
new version and every load balancer target is healthy.

Without Jenkins (or for the very first rollout) run the same script from a
machine with Docker and the profile:

```bash
docker build --pull -t streetcode-api:local .
docker build --pull --build-arg CLIENT_REF=main -t streetcode-web:local deploy/eb/web
deploy/eb/jenkins-deploy.sh streetcode-api:local streetcode-web:local 1-$(git rev-parse --short=7 HEAD)
```

### 8. Check

- `<SiteUrl>`: padlock, GitHub sign-in, then the client
- `<SiteUrl>/swagger/index.html` after sign-in; any GET returns 200
- `<SiteUrl>/dash` never reaches Hangfire (SPA page only)
- API → SQL: the API log shows `Starting Hangfire Server using job storage: 'SQL Server: ...'`
  and no `SqlException`
- Hook and container logs: CloudWatch `/aws/elasticbeanstalk/<prefix>-staging/*` (7 days)

## Moving over from a test copy

The stack was first built and tested as a Terraform copy with the prefix
`streetcode-test`. Names and SSM paths differ, so both can exist, except
for three things there is only one of:

1. **The domain.** One subdomain is delegated to one Route 53 zone. Either
   give the team stack another subdomain, or destroy the test copy first and
   replace the `NS` records in the parent zone with the ones of `<prefix>-dns`.
2. **The instance profile on the API VM.** An instance has one profile;
   `jenkins-profile.sh attach` refuses to replace a foreign one. Detach the
   test profile first.
3. **The Jenkins job.** It follows one repository and branch
   (`deploy/ansible/roles/jenkins/templates/casc.yaml.j2`).

## Switching on and off

| Parameter | Effect |
|---|---|
| `RUNNING=false` | the group goes to 0 instances (EB health turns Grey) |
| `RUNNING=true` | `MinInstances` (2) up to `MaxInstances` (4) |
| `SCHEDULE_ENABLED=true` | 0 instances at `StopCronUtc`, `MinInstances` at `StartCronUtc` |

Rerun `deploy.sh staging` with the new value. The ALB keeps running (and
billing) while the group is at 0. A deploy needs running instances: with
`RUNNING=false` the Jenkins stage waits for nothing.

The schedule is always declared and paused with `Suspend`: a named EB
setting removed from the template would stay in EB. Check what EB has:

```bash
aws elasticbeanstalk describe-configuration-settings --application-name streetcode --environment-name streetcode-staging --query "ConfigurationSettings[].OptionSettings[?Namespace=='aws:autoscaling:scheduledaction']"
```

Cron is UTC, the API VM's schedule is Europe/Kyiv. From 28.03.2027 (summer
time) 00:00/07:00 UTC become 03:00/10:00 Kyiv, an hour after the VM.

## Operations

- **Rollback:** `aws elasticbeanstalk update-environment --environment-name streetcode-staging --version-label <older label>`
  (labels: `aws elasticbeanstalk describe-application-versions --application-name streetcode`)
- **Secret change:** rerun `ssm-seed.sh` (or `put-parameter` one value), then
  `update-environment` with the current version label: EB reads secrets only
  when it deploys. `restart-app-server` is not enough: it left the containers
  running with the old value (seen on 22.12, moving to RDS).
- **Your IP changed:** the site hangs and nginx logs nothing. Rerun
  `deploy.sh staging` with the new `ADMIN_CIDR`.
- **Certificate:** ACM renews it by itself while the validation record stays
  in the zone.
- **Deploys:** `Rolling`, batch of 1: EB takes one instance at a time out of
  the target group, deploys and puts it back while the other serves. Not
  `RollingWithAdditionalBatch`: its extra instance does not fit the account's
  8 vCPU quota.
- **Stack updates** keep the running application version: Jenkins owns it.

## Troubleshooting (seen on the test copy)

| Symptom | Cause | Fix (already in the code) |
|---|---|---|
| hook `01_efs.sh`: `cannot change owner /mnt/efs/blobs` | EFS policy without `ClientRootAccess` squashes root | `ClientRootAccess` in the file system policy; the hook remounts if root cannot write |
| `Invalid option value: '0.0' (... 'MinInstancesInService')` | rolling updates need MinInstancesInService below MaxSize, and `Running=false` makes MaxSize 0 | rolling updates are on only with `Running=true` |
| Jenkins: `not authorized to perform: logs:CreateLogGroup` | the first deploy creates the streamed log groups with the caller's rights | the Jenkins role may create log groups under `/aws/elasticbeanstalk/<env>/` only |
| Jenkins: `UpdateStack` fails with `S3 error: Access Denied` | behind the ALB every deploy updates the environment's own stack, and CloudFormation reads EB's templates by object version with the caller's rights | `EbStackTemplates` in the Jenkins role |
| Jenkins: `vCPU limit of 8` | `RollingWithAdditionalBatch` starts an extra instance | `Rolling` |
| Jenkins: deploy done but the stage fails on health `Red` | EB's colour keeps old Auto Scaling events for a while | the stage checks the version and the target health instead |
| `ConfigurationValidationException: LoadBalancer type option cannot be changed` | an environment created as SingleInstance cannot get an ALB in place | create it load-balanced from the start (this template does) |
| API: `No route to host` to 1433 | firewalld on the API VM | rich rule for the VPC in `eb_sql_proxy` |
| Trivy gate fails on the web image | CVEs in the stable nginx line | nginx mainline + `apk upgrade` |
| Jenkins: `Skipping file /work/eb-<tag>.zip. File/Directory is not readable` | SELinux enforcing on the Jenkins host | `jenkins-deploy.sh` mounts its temp dir with `:z` |
| EB event: `not authorized to perform: s3:GetObjectAcl` / `s3:GetBucketPolicy` / `s3:DeleteObject` | `UpdateEnvironment` works on the bundle and on EB's storage bucket with the caller's rights | the Jenkins role has these actions on the two buckets only; add the next one EB names, not the EB admin policy |

If a deploy still fails with AccessDenied, add the one action CloudTrail
names to the Jenkins role, not `AdministratorAccess-AWSElasticBeanstalk`.

## Domain

ACM issues nothing for `*.elb.amazonaws.com`, and the course account cannot
buy a domain (Route 53 Domains: `Free Tier accounts are not supported`).
Hosted zones and ACM work, so one subdomain of an existing domain is
delegated to Route 53; the parent domain and its other records do not
change. To take the delegation back, delete the four `NS` records in the
parent zone.

Several instances need nothing shared beyond EFS and SSM: oauth2-proxy
keeps the session in the cookie and every instance has the same cookie
secret, so there are no sticky sessions and no Redis. Hangfire keeps its
queue in MS SQL with distributed locks, so a job runs on one instance only.

## Cost (eu-north-1, approximate)

| Item | Per month |
|---|---|
| t3.small, per instance and hour it runs | ~$0.022 (~$16 around the clock) |
| Application Load Balancer (around the clock, also with 0 instances) | ~$18–20 |
| Route 53 hosted zone | $0.50 |
| ACM public certificate | free |
| gp3 20 GB root disk, per instance (only while it exists) | ~$1.7 |
| EFS regional, < 1 GB | < $0.4 |
| ECR (15 images per repo), S3 bundles, CloudWatch logs 7 days | ~$1–2 |

Two instances and the ALB around the clock: about $55 a month; with the
nightly schedule (7 hours off) about $45. EB itself is free.
