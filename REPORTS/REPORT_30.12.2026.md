# DevOps Report

## General Information

- **Period:** 24.12.2026 – 30.12.2026
- **Report date:** 30.12.2026
- **Author:** Oleksandr Korchenko
- **Projects:** StreetCode, GreenCity
- **Audience:** DevOps mentor
- **Goal:** StreetCode: finish moving the staging infrastructure to code in the team repository (CloudFormation, Pulumi) and add monitoring and alerts; prepare the .NET 10 move. GreenCity: keep the GitOps dev stand deployable and its CI green; deploy a Kubernetes cluster on GKE and set up Argo CD.

## Summary

**StreetCode.** The whole staging is now described in the team repository: the API VM moved from Terraform to the CloudFormation stack `streetcode-vm` (resources imported, nothing recreated) and Terraform was removed. Staging got monitoring: a CloudWatch dashboard ([link](https://ab6byt5wycd6yco2stu4f2ibly0emhqq.lambda-url.eu-north-1.on.aws/); it is an AWS dashboard, not live monitoring: the graphs refresh every 5 minutes), a public metrics page with recent alerts, and three Pulumi (C#) alarms with e-mail notifications: API 5xx above 5 in 5 minutes, an unhealthy instance for 10 minutes, less than 2 GB free in RDS (an e-mail also comes on recovery). Optional pre-commit hooks and draft PRD/ADR documents were added. The staging is `Ready` / `Green` (checked on 30.12). The .NET 10 move (PR #188) is approved by me and waits for a second reviewer; I checked the staging connection string for it and opened a follow-up issue for the TLS certificate. Volume for the period: **11 PRs merged into the team repo** (+1 600/−674), **13 developer PRs approved** (server 9, client 4).

**GreenCity.** Two PRs merged on 28.12: the rolling update budget became a chart value (the dev pod was stuck in `Pending`), and two libraries were bumped to unblock CI that was red on new CVEs. The promotion of `dev` to a new signed image (PR #62) is open with all checks green.

## Goals

**Main goal:** Staging infrastructure of StreetCode described as code in the team repository, with monitoring; GreenCity dev stand deployable by GitOps with a green CI.

**Other goals:**
- Remove the second infrastructure description (Terraform) after the CloudFormation move (#87).
- Make staging problems visible: dashboard, alarms, recent alerts (#124, #137, #144).
- Prepare the .NET 10 move and its infrastructure side (#188, #140).
- Review developer code.

## Tasks Completed

| # | Project | Task | Status | Owner | Finished | Notes |
|---|---------|------|--------|-------|----------|-------|
| 1 | StreetCode | CloudWatch dashboard and public metrics page for staging | Done | Oleksandr | 24.12.2026 | #124, [PR #127](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/127) |
| 2 | StreetCode | VM night schedule (02:00–09:00 Kyiv) and S3 state backend kept in the repository | Done | Oleksandr | 24.12.2026 | #126, [PR #128](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/128) |
| 3 | StreetCode | API VM described in CloudFormation (stack `streetcode-vm`, 5 resources imported, 2 schedules created) | Done | Oleksandr | 24.12.2026 | #87, [PR #134](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/134) |
| 4 | StreetCode | Terraform removed; old schedules deleted in AWS | Done | Oleksandr | 25.12.2026 | #87 closed, [PR #135](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/135) |
| 5 | StreetCode | Workflow `build.yml` renamed to `Build and test`, `blank.yml` removed | Done | Oleksandr | 25.12.2026 | #88, [PR #136](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/136) |
| 6 | StreetCode | Pulumi (C#): SNS e-mail topic and three alarms (API 5xx, unhealthy instance, low RDS storage) | Done | Oleksandr | 25.12.2026 | #137, [PR #138](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/138) |
| 7 | StreetCode | Pulumi project moved from .NET 8 to .NET 10 | Done | Oleksandr | 26.12.2026 | #140, [PR #141](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/141) |
| 8 | StreetCode | "Recent alerts (7 days)" on the public metrics page | Done | Oleksandr | 26.12.2026 | #144, [PR #145](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/145) |
| 9 | StreetCode | Chuck Norris step in the Jenkins post section | Done | Oleksandr | 26.12.2026 | [PR #143](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/143), no issue |
| 10 | StreetCode | Staging GitHub OAuth Apps cleaned up | Done | Oleksandr | 26.12.2026 | #89 closed |
| 11 | StreetCode | Optional pre-commit hooks (gitleaks, actionlint, zizmor); actions pinned to commit SHAs | Done | Oleksandr | 27.12.2026 | #154, [PR #155](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/155) |
| 12 | StreetCode | Draft PRD and ADR reverse-engineered from the code, for PM/BA review | Done | Oleksandr | 27.12.2026 | [PR #156](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/156) |
| 13 | StreetCode | Staging connection string checked for the .NET 10 move; follow-up issue opened | Done | Oleksandr | 30.12.2026 | [PR #188](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/188), [#196](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/issues/196) |
| 14 | StreetCode | Reviews of developer PRs | Done | Oleksandr | 30.12.2026 | 13 PRs approved: server #121, #125, #147, #157, #158, #182, #184, #187, #188; client #3, #5, #6, #11 |
| 15 | GreenCity | Rolling update budget is a chart value; no surge on dev | Done | Oleksandr | 28.12.2026 | GC-20, [PR #60](https://github.com/mainocean/GreenCity/pull/60) |
| 16 | GreenCity | `httpclient5` and Tomcat bumped for new critical CVEs; CI gate unblocked | Done | Oleksandr | 28.12.2026 | GC-16, [PR #61](https://github.com/mainocean/GreenCity/pull/61) |
| 17 | GreenCity | Promotion of `dev` to a new signed image | In progress | Oleksandr | — | GC-07, [PR #62](https://github.com/mainocean/GreenCity/pull/62), all checks green, waiting for merge |
| 18 | StreetCode | .NET 10 move (Dockerfile, Jenkinsfile, workflows) | In progress | Andrew | — | [PR #188](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/188), approved by me, needs a second reviewer, merged last |

## Results

**What I did:**
- StreetCode VM: imported the existing resources into CloudFormation with change sets that contained only `Import` and `Add` actions, then removed Terraform and its leftovers in a separate PR.
- Monitoring in two layers: a CloudFormation dashboard with a public page for everyone, and Pulumi alarms with e-mail for DevOps.
- For #188 checked the staging connection string in SSM (read only the `Encrypt` / `TrustServerCertificate` flags, not the password) before the merge.
- GreenCity: found the cause of the stuck dev pod and of the red CI from the logs, and fixed each with a small PR.

**What I achieved:**
- One description of the staging infrastructure: CloudFormation (`streetcode-vm`, `streetcode-staging`, `streetcode-monitoring`, `streetcode-dashboard-page`, `streetcode-dns`) plus the Pulumi alarms stack.
- Checked on 30.12: only the new schedules `streetcode-vm-start` / `streetcode-vm-stop` exist in AWS, the three alarms are `OK`, the environment `streetcode-staging` is `Ready` / `Green`.
- After the VM import, Jenkins build #41 passed all stages including the deploy (unstable only because of the Trivy scan, as before).
- The `dev` workflows (Build and test, SonarQube analysis, secret-scan) passed on 29.12 and 30.12.
- GreenCity dev stand resumed with `scripts/dev-resume.sh` (30.12): all pods are `Running` / `Completed`, Swagger UI and the management login answer `200`, Argo CD apps are `Synced` / `Healthy` (`greencity-prod` is `Unknown`: it is synced manually, as before).
- GreenCity PR #62: `maven / verify`, `docker / build`, `trivy / fs`, CodeQL, Helm lint and gitleaks are green, so the CVE gate is open again.

## Problems and Solutions

| # | Project | Problem | Solution | Status |
|---|---------|---------|----------|--------|
| 1 | StreetCode | Built-in dashboard sharing needs Cognito, which the organisation SCP denies | A Lambda function URL renders the graphs as images without sign-in; the page shows only time, count and known paths, no account ID, instance IDs or ARNs; teardown steps are in the README | Workaround in place |
| 2 | StreetCode | `terraform plan` against the real backend failed (DynamoDB digest older than the state object) | Did not repair it: the VM was imported into CloudFormation and Terraform removed (#134, #135) | Done |
| 3 | StreetCode | The new alerts page shows 11 failed requests on `/oauth2/callback` (seen on 26.12) | Visible on the page; the cause is not analysed in these PRs | Open |
| 4 | StreetCode | Jenkins builds are `UNSTABLE`: Trivy finds fixable CRITICAL issues in the API image (`net6.0`) | The .NET 10 move is PR #188: approved, waits for a second reviewer; the team agreed to merge it last | Open |
| 5 | StreetCode | The .NET 10 image encrypts SQL connections by default; staging could stop connecting after the merge | Checked: the staging connection string has `TrustServerCertificate=True`, so it keeps working | Done |
| 6 | StreetCode | `TrustServerCertificate=True` disables validation of the SQL Server certificate | Follow-up issue #196: RDS CA bundle in the image, `Encrypt=True`, `rds.force_ssl=1` | Open |
| 7 | StreetCode | Review of #184 and #187: a client abort is logged as an error and returns 500; creating a partner with a missing logo and updating a missing partner give 500 instead of 400 | Comments in the PRs; the developer opens issues for existence checks | Open |
| 8 | GreenCity | After waking the dev stand the new pod stayed `Pending` for over an hour (`2 Insufficient cpu`): `maxSurge: 1` needed room for an extra pod | `maxSurge` / `maxUnavailable` are chart values; dev uses `0` / `1`, prod keeps `1` / `0`. Trade-off: a few seconds of downtime per deploy on dev (a third node costs about $63/month) | Done |
| 9 | GreenCity | CI on `develop` was red since 12.12: 14 fixable CRITICAL findings from `httpclient5` 5.5.1 and Tomcat 11.0.25 | Both versions bumped (5.6.4 and 11.0.29) | Done |
| 10 | GreenCity | `spring-boot-autoconfigure` 3.5.16 (CVE-2026-59414, authorization bypass) has no fixed release, so the gate does not count it | Needs a separate check of whether the vulnerable path is used | Open |
| 11 | GreenCity | `/` redirects to `http://…/management/login` instead of `https` | App behaviour behind the load balancer; not changed | Open |

## Security Review (short)

**OWASP Top 10 for LLM** (how the team uses AI tools; the app has no LLM, so items 04, 07, 08 were not assessed):

- **Covered:** human review before merge (LLM01), secrets in SSM, gitleaks, pre-commit (LLM02), actions pinned to commits and nginx image by digest (LLM03), tests and SonarCloud (LLM05), push and merge done by a person (LLM06), tests and review (LLM09).
- **Left:** review is not always required (bypass exists); a team rule to never give AI `.env`, secrets or user data, and a traffic check (#94); Jenkins and plugins without pinned versions; checks are not required for merge; LLM10 not assessed.

**ISO 27001 (Annex A) and NIST CSF 2.0:**

- **Covered:** access control (IAM roles, SSM Session Manager, GitHub sign-in), SSH by key only, secrets in SSM Parameter Store, Trivy and Ansible updates, config as code (Ansible, CloudFormation, Pulumi), Jenkins VM hardening (SELinux, firewalld, fail2ban), security groups and private RDS, encryption (TLS on ALB, encrypted disks, RDS, EFS), SonarCloud and tests, PR with 2 approvals, CloudWatch logs and alerts, automatic RDS backups.
- **Left:** bypass of the 2 approvals; GitHub secret scanning is off; the Trivy gate does not block the API; no antivirus; plain HTTP from ALB to servers inside the VPC; Quality Gate is red; checks are not required; no trial restore (EFS not checked); no incident response plan.

## Next Steps

- Get a second review of PR #188, merge it last, and tell the team that everybody needs the .NET 10 SDK afterwards.
- #196: RDS CA bundle and `rds.force_ssl=1` instead of `TrustServerCertificate=True`.
- Find the cause of the failed `/oauth2/callback` requests (problem 3).
- GreenCity: merge PR #62; assess `spring-boot-autoconfigure` CVE-2026-59414.
- Research tasks from the mentor's recommendations: OWASP Top 10 for LLM, ISO 27001 and NIST (#93), outbound traffic of an AI IDE (#94).
- After the course (22.01.2027): delete the backup bucket and run the teardown steps of the monitoring stacks.

## Tools and Technologies Used

- **AWS CloudFormation:** staging, VM, DNS, monitoring; change sets and resource import.
- **Pulumi (C#, .NET 10):** CloudWatch alarms and the SNS e-mail topic.
- **CloudWatch, Lambda function URL:** dashboard and the public metrics page.
- **EventBridge Scheduler:** the VM night schedule.
- **SSM Parameter Store:** secrets and the alert e-mail address.
- **Jenkins + Trivy:** build, tests, image scanning, deploy.
- **pre-commit (gitleaks, actionlint, zizmor), SonarCloud:** secret scanning, workflow linting, code quality.
- **GreenCity:** Helm, Argo CD (auto-sync), Kyverno with cosign verification, Trivy, CodeQL.

## Comments and Conclusions

- Importing existing resources through a change set that has only `Import` and `Add` actions let the VM move to CloudFormation without a restart.
- A second infrastructure tool (Pulumi) was added on purpose as a separate learning stack; it is removed with `pulumi destroy`.
- Before merging a runtime upgrade it is worth reading the real production setting (the connection string), not only the PR description.

**Questions to the mentor:**

1. For #196, is the RDS CA bundle plus `rds.force_ssl=1` enough, or should we also set a minimum TLS version?

## Appendix and Resources

- Previous report: [REPORT_24.12.2026.md](REPORT_24.12.2026.md)
- Staging: https://streetcodelab.brewly.online
- Team repository: https://github.com/project-studying-dotnet/Streetcode-Server-December2026
- EB runbook: https://github.com/project-studying-dotnet/Streetcode-Server-December2026/blob/dev/deploy/eb/README.md
- Team board: https://github.com/orgs/project-studying-dotnet/projects/31/views/4
- Trello: https://trello.com/b/h3k7BiZk/historycode-streetcode-devsecops

**GreenCity resources:**

- Repository: https://github.com/mainocean/GreenCity
- Trello (GreenCity DevSecOps pre-course): https://trello.com/b/xj9F380d/greencity-devsecops-pre-course
- Management login: https://greencity-user.136-82-21-126.sslip.io/management/login
- Swagger UI: https://greencity.136-82-21-126.sslip.io/swagger-ui/index.html
- App root (redirects to the management login): https://greencity.136-82-21-126.sslip.io/

## Diagrams

### StreetCode: project infrastructure (28.12.2026)

### StreetCode: code delivery (17.12.2026)

### StreetCode: secrets, keys and variables (28.12.2026)

### GreenCity: infrastructure (29.12.2026, Ukrainian only)
