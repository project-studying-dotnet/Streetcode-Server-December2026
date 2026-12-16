# DevOps Report

## General Information

- **Period:** 11.12.2026 – 17.12.2026
- **Report date:** 17.12.2026
- **Author:** Oleksandr Korchenko
- **Project:** HistoryCode (StreetCode)
- **Audience:** DevOps mentor
- **Goal:** Move from a single VM to a managed AWS Elastic Beanstalk with a load balancer and several instances. Set up CD through Jenkins, move secrets into SSM, and close staging to everyone outside the team.

## Summary

In one week staging went from a VM with Docker Compose to **Elastic Beanstalk behind an ALB**:
- two instances in two availability zones;
- rolling deploys with no downtime;
- HTTPS with an ACM certificate on its own domain, **https://streetcodelab.brewly.online** (Route 53);
- secrets in SSM Parameter Store, instance access through SSM, no SSH.

Jenkins builds every `develop` commit, scans the images with Trivy, pushes them to ECR and deploys to EB. Its IAM role has no access keys. The old stand (the team VM) keeps running for the team, and signing in to it now requires membership in the GitHub team. Volume for the week: **19 PRs merged in the fork**, **4 PRs merged into the team repo**, **10 approvals** on developer PRs, **55 commits (+3974/−1012)**.

## Goals

**Main goal:** By the mentor meeting on 17.12, have a working EB with a load balancer, several instances, HTTPS on a domain, and deploys from Jenkins.

**Other goals:**
- Take secrets out of `appsettings*.json` and git, and keep them in SSM.
- Close staging to outsiders: GitHub sign-in only for the `net-team-december2026` team.
- A nightly VM schedule to stay within the AWS credits ($200 until 22.01.2027).
- Never stop the developers' work: the old stand and the database stay up throughout.
- Review developer code in the team repo.

## Tasks Completed

| # | Task | Status | Owner | Finished | Notes |
|---|------|--------|-------|----------|-------|
| 1 | SonarCloud for the fork, with EF-generated SQL excluded from analysis | Done | Oleksandr | 13.12.2026 | HC-27, HC-28, [PR #8](https://github.com/mainocean/Streetcode-Server-December2026/pull/8), [#9](https://github.com/mainocean/Streetcode-Server-December2026/pull/9) |
| 2 | Secrets moved out of `appsettings*.json` into environment variables; integration tokens passed through env | Done | Oleksandr | 13.12.2026 | HC-11, [PR #10](https://github.com/mainocean/Streetcode-Server-December2026/pull/10), [#13](https://github.com/mainocean/Streetcode-Server-December2026/pull/13) |
| 3 | `curl` in the build over HTTPS only | Done | Oleksandr | 13.12.2026 | HC-29, [PR #11](https://github.com/mainocean/Streetcode-Server-December2026/pull/11) |
| 4 | Jenkins on staging: build → tests → images pipeline, plugins from a list, UI only through an SSM tunnel | Done | Oleksandr | 13.12.2026 | HC-15, [PR #12](https://github.com/mainocean/Streetcode-Server-December2026/pull/12), [#14](https://github.com/mainocean/Streetcode-Server-December2026/pull/14) |
| 5 | An Elastic IP for the site, so the address survives a VM stop | Done | Oleksandr | 13.12.2026 | HC-23, [PR #15](https://github.com/mainocean/Streetcode-Server-December2026/pull/15) |
| 6 | A separate edge VM: nginx with the client in front of the API VM | Done | Oleksandr | 13.12.2026 | HC-31, [PR #16](https://github.com/mainocean/Streetcode-Server-December2026/pull/16) |
| 7 | Team repo: `.env` removed from git, gitleaks scans every PR to `dev` | Done | Oleksandr | 14.12.2026 | Issues #6, #7, [PR #30](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/30), [#31](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/31) |
| 8 | Team repo: docker compose for local runs, and Terraform for the AWS staging | Done | Oleksandr | 16.12.2026 | [PR #35](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/35), [#37](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/37): 2 approvals each (Andrii, Yevhen), merged 16.12 |
| 9 | Staging sign-in only for the GitHub team `net-team-december2026` (oauth2-proxy, OAuth App approved by the organisation) | Done | Oleksandr | 15.12.2026 | A new member gets in with no config change; anyone who leaves the team loses access |
| 10 | Nightly VM schedule (EventBridge Scheduler: stop at 02:00, start at 09:00 Kyiv) | Done | Oleksandr | 15.12.2026 | HC-26. The first night confirmed in CloudTrail |
| 11 | **Elastic Beanstalk, single instance:** Docker on AL2023, images in ECR, secrets in SSM, files on EFS, Let's Encrypt, access through SSM | Done | Oleksandr | 15.12.2026 | HC-35, [PRs #17–#19](https://github.com/mainocean/Streetcode-Server-December2026/pull/17). A separate test copy with its own tfstate; the live stand was not touched |
| 12 | EB reaches the database with no downtime: a socat proxy instead of restarting `mssql` | Done | Oleksandr | 15.12.2026 | Ansible role `eb_sql_proxy`. The `api` and `mssql` containers were not restarted |
| 13 | **Jenkins CD to EB:** Trivy → ECR → EB, a keyless IAM role with rights narrowed to its own environment | Done | Oleksandr | 15.12.2026 | HC-35, [PRs #20–#24](https://github.com/mainocean/Streetcode-Server-December2026/pull/20). Builds #11 and #12 green |
| 14 | **EB behind an ALB:** 2–4 instances across AZs, CPU-based scaling, `RollingWithAdditionalBatch`, ACM (TLS 1.3), Route 53 for `streetcodelab.brewly.online` (delegated from Cloudflare), regional EFS, a separate SG for the ALB | Done | Oleksandr | 16.12.2026 | HC-38, [PR #25](https://github.com/mainocean/Streetcode-Server-December2026/pull/25). The stack is Green, both targets healthy. Site, sign-in and Swagger checked in the browser |
| 15 | Reviews of developer PRs in the team repo | Done | Oleksandr | 16.12.2026 | 10 approvals: #32, #33, #34, #38, #39, #41, #42, #44, #45, #46 |
| 16 | A presentation for the team, "code delivery and CI/CD", and a demo at meeting #8 | Done | Oleksandr | 16.12.2026 | [Slides](https://claude.ai/artifact/DA4hSexxLtWZDLQ9LjHZLt) |

## Results

**What I did:**
- Described the whole EB platform in Terraform: environment, ALB, ASG, Route 53, ACM, EFS, SGs, IAM, the S3 bucket for versions. Checks before every commit: `fmt`, `validate`, `tflint`, `checkov`, `trivy config`, `pre-commit`.
- Reworked the web image to run behind a load balancer: TLS ends at the ALB, nginx listens on 8080, redirects to HTTPS based on `X-Forwarded-Proto`, and serves a separate `/healthz` for health checks.
- Built CD in Jenkins: a custom deploy wait loop (up to 25 min) instead of the waiter, and a 45-minute pipeline timeout for rolling deploys.
- Kept secrets out of git and out of the tfstate. SSM values are set by the `ssm-seed.sh` script through a 0700 temp folder, never through argv.
- Worked in steps without touching the developers: a separate tfstate for the test copy, and a frozen `release/HC-35-eb-single-instance` branch to roll back to.

**What I achieved:**
- https://streetcodelab.brewly.online: Ready, Green, 2 instances in eu-north-1b and eu-north-1c, certificate ISSUED, TLS 1.3.
- Deploys are designed for zero downtime: rolling one instance at a time with an extra batch. A check on a real merge is the next task.
- Neither Jenkins nor the EB instances hold AWS keys: only IAM roles with conditions on the environment tag.
- No SSH port is open to the outside. Ansible and admin access go through SSM.
- checkov and trivy: 0 open findings, and every exception is explained in the code.

## Problems and Solutions

| # | Problem | Solution | Status |
|---|---------|----------|--------|
| 1 | `apply` failed: `LoadBalancer type option cannot be changed` | The load balancer type is set only when an environment is created. The environment was recreated with `-replace`; the lesson is in the runbook | Done |
| 2 | The recreation failed: `MinInstancesInService` cannot be ≥ `MaxSize 0` | Rolling updates are on only when `eb_running=true` (a conditional `for_each` in Terraform) | Done |
| 3 | Jenkins #13: no `logs:CreateLogGroup` right for the new environment | Added the right for the `/aws/elasticbeanstalk/<env>/*` log groups only | Done |
| 4 | Jenkins #14: `UpdateStack ValidationException S3 error: Access Denied` | CloudTrail showed that the first deploy to a new environment rewrites the CloudFormation stack, which on the old one had always been done by the admin. The first deploy was run as the admin | Workaround in place. To be written into the runbook |
| 5 | The site stopped opening although EB was Green | My ISP changed my public IP, and the ALB allowed only the old one. Updated `admin_cidr`; `apply` changed 2 rules | Done. Proposal: open the ALB to everyone (behind GitHub OAuth) |
| 6 | Trivy found CVEs in the API image's Debian 11; the Debian 11 repositories moved to the archive | Package updates in the runtime image, with `archive.debian.org` over HTTPS as the source | Done (PRs #18, #19) |
| 7 | The AWS CLI container in Jenkins could not read the bundle (SELinux), then S3 rejected the ACL check | The temp folder is mounted with `:z` (SELinux enforcing on Oracle Linux). EB reads the bundle with the caller's rights, so the role got `s3:GetObjectAcl`, `GetBucketPolicy`, `DeleteObject` on its own buckets only | Done (PRs #21–#23) |
| 8 | SonarCloud red on team PR #37 because of the VM's public IP | The finding is explained and waits for a Sonar admin to mark it Accepted | PR merged 16.12; the finding is still open |

## Next Steps

- Verify a rolling deploy from Jenkins to two instances on the next merge into `develop`, with `curl` running in the background to catch 5xx.
- Write the first deploy to a new environment into the runbook, or give Jenkins the minimal right found in CloudTrail.
- One place for secrets: Ansible reads from SSM (`amazon.aws.aws_ssm`), and the local `.secrets` goes away. A separate database user instead of `sa`, and a rotation procedure.
- An S3 backend with locking for both tfstates.
- Turn on the nightly schedule for EB (≈ $75 → ≈ $45 a month).
- Agree the move to the new stand with the team and open it to everyone, then switch off the old VM.
- Port EB to the team repo's `dev` one PR at a time (EB → ALB → domain), now that #35 and #37 are merged.

## Tools and Technologies Used

- **AWS Elastic Beanstalk (Docker, AL2023), ALB, ASG:** a multi-instance staging with rolling deploys.
- **Route 53, ACM, Cloudflare:** the domain, subdomain delegation, the TLS certificate.
- **SSM Parameter Store / Session Manager:** EB secrets, VM access without SSH.
- **EFS, ECR, S3, EventBridge Scheduler, CloudTrail:** files, images, EB versions, the schedule, diagnosing AccessDenied.
- **Terraform 1.7:** two stacks (VMs and EB), checkov, tflint, trivy config.
- **Ansible:** roles `provision`, `deploy`, `jenkins`, `client`, `eb_sql_proxy`, `edge`; inventory over SSM.
- **Jenkins + Trivy:** build, tests, image scanning, deploys to EB.
- **oauth2-proxy + GitHub OAuth:** sign-in for the team only.
- **SonarCloud, gitleaks, actionlint, zizmor, pre-commit:** code and workflow quality and security.

## Comments and Conclusions

- The costliest mistakes of the week were EB limits that only show up on `apply`: the load balancer type, and rolling updates with zero instances. `terraform plan` does not catch them, so for changes like these I rely on a plan plus a test copy, not a plan against the live stand.
- CloudTrail finds the cause of an AccessDenied faster than guessing at permissions. Both the IAM narrowing and the diagnosis of #14 were built on it.
- Restricting access by IP does not mix well with a dynamic address. Protection belongs at the sign-in level (GitHub OAuth), not the network.
- A separate test copy with its own tfstate let me break and recreate EB while the team kept working on the old stand.

## Appendix and Resources

- Previous report: [REPORT_10.12.2026.md](REPORT_10.12.2026.md)
- New stand: https://streetcodelab.brewly.online
- Server fork: https://github.com/mainocean/Streetcode-Server-December2026
- EB runbook: https://github.com/mainocean/Streetcode-Server-December2026/blob/develop/deploy/eb/README.md
- Trello: https://trello.com/b/h3k7BiZk/historycode-streetcode-devsecops
