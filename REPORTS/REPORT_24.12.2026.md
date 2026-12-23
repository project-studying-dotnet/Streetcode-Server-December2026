# DevOps Report

## General Information

- **Period:** 18.12.2026 – 23.12.2026
- **Report date:** 24.12.2026
- **Author:** Oleksandr Korchenko
- **Project:** HistoryCode (StreetCode)
- **Audience:** DevOps mentor
- **Goal:** Move the staging built in the test fork into the team repository, so that every green `dev` build deploys itself, then move the database to Amazon RDS and shrink the VM.

## Summary

The team staging **https://streetcodelab.brewly.online** now runs from the team repository: Ansible, Jenkinsfile and CloudFormation are in `dev`, and every green `dev` build goes to Elastic Beanstalk. The database moved from a container on the VM to **Amazon RDS for SQL Server Express**, and the VM was downsized from `m7i-flex.large` to `t3.small`. Secrets are out of `appsettings*.json`. Two things are open: the staging catalog is empty, and the SonarCloud Quality Gate on `dev` turned red on 23.12. Volume for the period: **16 PRs merged into the team repo** (+27 410/−544, of which 24 203 lines are one client lock file), **7 approvals** on developer PRs.

## Goals

**Main goal:** A team staging on AWS that is described as code in the team repository and updates itself from `dev`.

**Other goals:**
- Take secrets out of `appsettings*.json` (issue #7).
- Move MS SQL to RDS and remove it from the VM (issues #51, #86).
- Follow the mentor's recommendations: finish the Ansible stage, replace `shell`/`command` with standard modules.
- Stay within the AWS Free plan.
- Review developer code.

## Tasks Completed

| # | Task | Status | Owner | Finished | Notes |
|---|------|--------|-------|----------|-------|
| 1 | Ansible for the VM, MS SQL, Jenkins and the SQL bridge for EB | Done | Oleksandr | 18.12.2026 | #36, [PR #79](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/79) |
| 2 | Jenkins pipeline: build, test, image, Trivy | Done | Oleksandr | 18.12.2026 | #36, [PR #82](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/82) |
| 3 | Elastic Beanstalk behind an ALB in CloudFormation | Done | Oleksandr | 18.12.2026 | #36, [PR #83](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/83) |
| 4 | Automatic deploy of every green `dev` build | Done | Oleksandr | 18.12.2026 | [PR #84](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/84), closed #36 |
| 5 | Staging client renders and calls its own `/api`, package versions pinned | Done | Oleksandr | 18.12.2026 | [PR #85](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/85) |
| 6 | Previous weekly report | Done | Oleksandr | 18.12.2026 | [PR #47](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/47) |
| 7 | Secrets moved from `appsettings*.json` to environment variables; staging reads them from SSM | Done | Oleksandr | 19.12.2026 | #7, [PR #91](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/91) |
| 8 | Unused edge VM removed from Terraform | Done | Oleksandr | 19.12.2026 | [PR #92](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/92) |
| 9 | RDS for SQL Server Express in the staging stack, fitted into the Free plan | Done | Oleksandr | 22.12.2026 | #51, [PR #95](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/95), [#107](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/107) |
| 10 | `shell`/`command` in Ansible replaced with standard modules | Done | Oleksandr | 20.12.2026 | #96, [PR #97](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/97), [#98](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/98) |
| 11 | SonarCloud: EF migrations out of coverage, `DDL.sql` out of analysis | Done | Oleksandr | 22.12.2026 | #116, [PR #117](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/117) |
| 12 | Docs: redeploy after a secret change | Done | Oleksandr | 22.12.2026 | [PR #118](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/118) |
| 13 | Staging switched to RDS with a dedicated SQL login instead of `sa` | Done | Oleksandr | 22.12.2026 | #51, closed 23.12 |
| 14 | MS SQL and `socat` removed; final backup to a private S3 bucket; old containers and volumes deleted | Done | Oleksandr | 23.12.2026 | #86, [PR #119](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/119) |
| 15 | VM downsized from `m7i-flex.large` (8 GB) to `t3.small` (2 GB + swap) | Done | Oleksandr | 23.12.2026 | #86, [PR #120](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pull/120) |
| 16 | Reviews of developer PRs | Done | Oleksandr | 23.12.2026 | 7 approvals: server #90, #104, #105, #114, #115; client #3, #4 |
| 17 | API and Jenkins VM described in CloudFormation instead of Terraform | In progress | Oleksandr | — | [#87](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/issues/87) |

## Results

**What I did:**
- Moved the staging from the fork into the team repository one PR at a time.
- Switched the database to RDS first, and removed the old one only after staging ran on the new one.
- Before deleting the old database, took a final backup: `RESTORE VERIFYONLY` passed and the SHA256 matches. No trial restore was done.
- Applied the CloudFormation change through a change set, and the VM resize with `-target`, so nothing else in the state was touched.

**What I achieved:**
- One path from code to staging: merge into `dev` → Jenkins → ECR → Elastic Beanstalk.
- The database is a managed service, and the VM runs only Jenkins and image builds.
- Jenkins build #35 on the small VM: all stages passed, 147 of 147 tests, deploy in 6 min 15 s.
- The staging environment is `Ready` / `Green` (checked on 23.12).
- A SonarCloud Blocker finding (public IP of the VM) was reviewed and accepted with a reason on 19.12.

## Problems and Solutions

| # | Problem | Solution | Status |
|---|---------|----------|--------|
| 1 | The staging client was a blank page: a production build called an Azure backend | The Dockerfile rewrites the API address to `/api` at build time; issue [Client#2](https://github.com/project-studying-dotnet/Streetcode-Client-December2026/issues/2) for the developers | Workaround in place |
| 2 | The client has no `package-lock.json`: the 18.12 build mounted nothing, with no error | Package versions pinned to a known good date | Workaround in place |
| 3 | RDS did not fit the AWS Free plan limits as first written | The stack was adjusted (PR #107) | Done |
| 4 | Jenkins build #34 failed: the VM was restarted for the resize during its deploy | Elastic Beanstalk finished the deploy on its own, staging was not affected. Build #35 is the check | Done. A resize needs an idle Jenkins |
| 5 | Jenkins builds are `UNSTABLE`: Trivy finds 2 fixable CRITICAL issues in the API image (`net6.0` on Debian 11) | The developers plan the move to .NET 10; after it the SDK version changes in the Dockerfile, Jenkinsfile and two workflows | Open |
| 6 | The staging catalog is empty: the API only applies migrations, `SeedDataAsync()` is commented out | Question to the team: seed from code or fill through the admin panel | Open |
| 7 | `terraform apply` from `dev` would destroy the nightly stop and start of the VM: they are in the state but not in the team repo | Only `apply -target` until the schedule is ported; to be solved together with #87 | Open, **risk** |
| 8 | The SonarCloud Quality Gate on `dev` is red after the merge of #105: 56.5% coverage on new code (80% required). It passed on the previous commit (81.2%) | To be raised with the author of the change and the team | Open |

## Next Steps

- Finish #87: import the VM into CloudFormation, including the nightly schedule, then remove `deploy/terraform`.
- Get the `dev` Quality Gate green together with the developers.
- Agree with the team how to fill the staging database with test data.
- Move the pre-commit baseline and the staging section of the README from the fork.
- Clean up the staging OAuth Apps (#89); rename `build.yml` and remove `blank.yml` (#88).
- Research tasks from the mentor's recommendations: OWASP Top 10 for LLM, ISO 27001 and NIST (#93), outbound traffic of an AI IDE (#94).
- Delete the manually created backup bucket after the course (22.01.2027).

## Tools and Technologies Used

- **AWS CloudFormation:** the Elastic Beanstalk staging, ALB, DNS, RDS; change sets before updates.
- **Amazon RDS for SQL Server Express:** the staging database.
- **SSM Parameter Store / Session Manager:** secrets and VM access without SSH.
- **Jenkins + Trivy:** build, tests, image scanning, deploy.
- **Ansible:** `provision`, `jenkins` roles with standard modules.
- **Terraform:** the VM, until #87 is done.
- **SonarCloud, gitleaks:** code quality and secret scanning.

## Comments and Conclusions

- A green pull request does not guarantee a green `dev`: the gate has to be checked after the merge too.
- When a state file holds more than the repository, a plain `apply` is destructive. The code and the state have to move together.
- Without a lock file the same source code gives a different application on another day.
- Removing the old database was a separate step after switching to the new one, which kept a way back.

**Question to the mentor:** is a table "requirement → what covers it" (SELinux, firewalld, fail2ban, gitleaks, SonarCloud, Trivy, SSM) enough for the security review you recommended, and which controls do you still expect?

## Appendix and Resources

- Previous report: [REPORT_17.12.2026.md](REPORT_17.12.2026.md)
- Staging: https://streetcodelab.brewly.online
- Team repository: https://github.com/project-studying-dotnet/Streetcode-Server-December2026
- EB runbook: https://github.com/project-studying-dotnet/Streetcode-Server-December2026/blob/dev/deploy/eb/README.md
- Team board: https://github.com/orgs/project-studying-dotnet/projects/31/views/4
- Trello: https://trello.com/b/h3k7BiZk/historycode-streetcode-devsecops
