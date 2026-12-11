# DevOps Report

## General Information

- **Period:** 07.12.2026 – 10.12.2026
- **Report date:** 10.12.2026
- **Author:** Oleksandr Korchenko
- **Project:** HistoryCode (StreetCode)
- **Goal:** Join the StreetCode project and its team, review the backend repository before changing anything, close the most urgent security gaps, and deploy the application to an Oracle Linux VM on AWS with an Ansible `provision` role (the week-1 course requirement).

## Summary

This was the first week of the course. The week-1 requirement is met a day early: StreetCode (API + MS SQL) runs on an Oracle Linux 9 EC2 instance. Terraform creates the instance and Ansible provisions and deploys it. A second playbook run gives `changed=0`, the only open port is 80 from the admin IP, and SSH goes through AWS SSM. Before the deployment, the repository got a security baseline: the committed `.env` was removed, secrets are scanned on every PR, the Dockerfile was hardened, and a one-command local stack was added. All work went through 7 merged PRs in the forks (9 commits, +1344/−475 lines). At the first team meeting (09.12), DevOps got Write access to the course server repository and issue #7 was assigned to DevOps.

## Goals

**Main goal:** Have a running StreetCode deployment on an AWS EC2 instance with Oracle Linux, provisioned by an Ansible `provision` role, by Thursday 10.12.2026.

**Other goals:**
- Confirm the project and scope with the PM, Iryna Zavushchak, and join the developers' team meetings.
- Review the repository before changing it: secrets, Dockerfile, CI, runtime versions.
- Keep the security baseline from the previous GreenCity demo project: no secrets in Git, non-root containers, closed ports, IMDSv2.
- Make the local and staging setups reproducible from the README, so developers do not depend on me to run them.
- Prepare a staging proposal the team can always use, within a zero or near-zero budget.

## Tasks Completed

| # | Task | Status | Owner | Finished | Notes |
|---|------|--------|-------|----------|-------|
| 1 | Chose StreetCode as the course project and forked the server and client repositories, with `upstream` pointing to the course repositories | Done | Oleksandr | 07.12.2026 | HC-01. Live project, PM Iryna Zavushchak |
| 2 | Reviewed the backend repository (read-only) before changing anything: Dockerfile, CI workflows, configs, target framework, database schema | Done | Oleksandr | 07.12.2026 | Findings are in "Problems and Solutions" and "Next Steps" below |
| 3 | Scanned the full Git history with gitleaks, stopped tracking `.env`, added `.env.example` | Done | Oleksandr | 07.12.2026 | HC-02, [PR #1](https://github.com/mainocean/Streetcode-Server-December2026/pull/1). Default rules found 0 leaks; two custom rules found 4 real ones. Same scope as course issues #6 and #7 |
| 4 | Ported the repository security baseline from GreenCity: gitleaks gate on every PR plus a weekly history scan, actionlint + zizmor for workflows, pre-commit hooks, Dependabot (NuGet, Actions, Docker). Removed two stale workflows | Done | Oleksandr | 07.12.2026 | HC-05 phase A, [PR #2](https://github.com/mainocean/Streetcode-Server-December2026/pull/2). The first working checks in the repo. All actions pinned to commit SHAs |
| 5 | Hardened the API Dockerfile: Release build, multi-stage, non-root user (uid 10001), port 8080, no `curl`/`gpg` in the runtime image; `.dockerignore` turned into an allow-list | Done | Oleksandr | 08.12.2026 | HC-03, [PR #3](https://github.com/mainocean/Streetcode-Server-December2026/pull/3). `.git`, `.env`, `houses.zip` and 70 MB of seed files no longer reach the build context |
| 6 | Local stack with one command: `docker compose up -d --build` starts MS SQL and the API, migrations apply on startup, Swagger on `localhost:5000` | Done | Oleksandr | 08.12.2026 | HC-04, [PR #4](https://github.com/mainocean/Streetcode-Server-December2026/pull/4). Same scope as course issue #23. Read-only root FS, `cap_drop: ALL`, ports on `127.0.0.1` only |
| 7 | Terraform for the EC2 instance: Oracle Linux 9, `m7i-flex.large`, encrypted 40 GB gp3, IMDSv2 with hop limit 1, a security group with one inbound rule (tcp/80 from the admin IP) | Done | Oleksandr | 09.12.2026 | HC-17, [PR #5](https://github.com/mainocean/Streetcode-Server-December2026/pull/5). No port 22: admin access through SSM Session Manager |
| 8 | Ansible roles `provision` (Docker CE, SELinux enforcing, firewalld, fail2ban, key-only SSH, `deploy` user) and `deploy` (checkout of `develop`, generated SA password, compose, wait for Swagger 200) | Done | Oleksandr | 09.12.2026 | HC-17, [PR #5](https://github.com/mainocean/Streetcode-Server-December2026/pull/5). Second run: `changed=0`. **Week-1 requirement met** |
| 9 | READMEs for both forks: how to run Local and Staging, architecture and delivery-flow diagrams, known client issues | Done | Oleksandr | 09.12.2026 | HC-22, [server PR #6](https://github.com/mainocean/Streetcode-Server-December2026/pull/6), [client PR #1](https://github.com/mainocean/Streetcode-Client-December2026/pull/1) |
| 10 | Prepared and attended the first StreetCode team meeting: done work, 14 improvement proposals, 9 questions to the team | Done | Oleksandr | 09.12.2026 | Outcome: Write access to the course server repo; course issue [#7](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/issues/7) assigned to DevOps |
| 11 | Found the monobank donation token in plain text in the project specification (a Google Doc shared in Discord) and reported it to the PM | Done | Oleksandr | 08.12.2026 | HC-20. The token value is not copied anywhere. Validity check and reissue are up to the PM and the token owner |
| 12 | Planned a staging the developers can always use: K3s on EC2, Elastic IP + sslip.io, Let's Encrypt, GitHub login via oauth2-proxy, nightly stop; estimated the cost | Done | Oleksandr | 09.12.2026 | HC-23. About $126 for 2 months on the AWS Free plan credits ($163 if it runs 24/7). Waiting for the team's decision on the AWS account |

## Results

**What I did:**
- Reviewed the repository before changing it, so the first fixes went to the riskiest places: the committed password, missing CI checks, and a root container.
- Built the security baseline first and the deployment second, so every later PR already runs through the secret scan and the workflow linters.
- Hardened the Dockerfile and added a local compose stack. The same image now runs locally and on the server.
- Wrote Terraform for the instance and two Ansible roles, then deployed to AWS and checked idempotence with a second run.
- Adapted the setup to the AWS Free plan limits (region, instance type, imported image) without weakening security.
- Documented Local and Staging in the README of both forks, with diagrams.
- Joined the team meeting with a written list of done work, proposals and questions.

**What I achieved:**
- StreetCode API + MS SQL run on Oracle Linux 9 on AWS. Swagger answers 200, `terraform plan` shows no changes, and a second playbook run gives `changed=0`.
- The server has one open port (80, admin IP only). SSH is closed and goes through SSM, MS SQL listens on `127.0.0.1` only, and SELinux is enforcing.
- The repository has working checks for the first time: secret scan, workflow lint, pre-commit, Dependabot.
- Any developer can start the backend locally with one command and no Visual Studio or SSMS.
- DevOps now has Write access to the course server repository. From now on, changes go as branches and PRs into `dev`, and the Sonar analysis runs on them.

## Problems and Solutions

| # | Problem | Solution | Status |
|---|---------|----------|--------|
| 1 | `.env` with the MS SQL `sa` password was committed in the initial commit and is public in the course repo and all forks | Removed from tracking, added to `.gitignore`, added `.env.example`. History is not rewritten, because the password is already public: it is treated as compromised and never reused. Servers get a newly generated password | Done |
| 2 | gitleaks with default rules reported **0 leaks**, although the repo has plain passwords. Default rules look for high-entropy tokens and known key formats | Added two custom rules (password variables in dotenv files, `Password=` in MS SQL connection strings). They found 4 real secrets: `.env` and three `appsettings*.json`. One false positive in an EF Core migration is allowlisted | Done |
| 3 | `terraform apply` failed on the AWS Free plan: the account allows only one region and free-tier-eligible instance types, and MS SQL + API need 8 GB of RAM | Moved to `eu-north-1` and `m7i-flex.large` (8 GB, free-tier-eligible) | Done |
| 4 | Oracle publishes no Oracle Linux AMIs in `eu-north-1` | Imported the image from Oracle's official AWS build and looked it up by its `Name` tag. The root disk grew to 40 GB because the image itself is 37 GB | Done |
| 5 | The playbook was never idempotent: every run reported `submodules_changed` | `.gitmodules` declares the old client repo, but the tree has no gitlink for it. The deploy role now checks out without submodules (the client is a separate repo) | Done |
| 6 | After provisioning, firewalld still allowed `cockpit` and `dhcpv6-client` | The image enables them, and the task "allow only the needed services" only added `ssh` and `http` without removing anything. The role now removes both | Done |
| 7 | The default blob storage path (`../../BlobStorageFolder/`) resolves to `/` in the container, which a non-root user cannot write to | Set `STREETCODE_Blob__BlobStorePath=/app/data/blobs`, owned by the `app` user | Done |
| 8 | In `Local`, Hangfire jobs download `houses.zip` from ukrposhta.ua and extract it to a hard-coded `/root/...` path | The local stack runs with `ASPNETCORE_ENVIRONMENT=Local`, which skips these jobs. The real fix is a backend change | Workaround |

## Next Steps

- Bring the fork's work into the course repository as branches and PRs into `dev`, starting with course issue #7 (secrets), then #6 and #23 if the PM assigns them to DevOps.
- Help finish the SonarQube PR in the course repo (#4): remove the stale `build.yml` and `blank.yml` in the same PR, and set up `SONAR_TOKEN`.
- Protect the `dev` branch: 2 approvals and required checks (build, Sonar, secret scan).
- Get the team's answers on the open questions: where the cart disappears, which environments and which AWS account, who owns CI, branch naming.
- Build the K3s staging (HC-23) once the account is agreed, with Redis for user sessions (HC-19).
- Hide the Hangfire dashboard `/dash`, which is open without login (HC-24).
- Raise with the backend developers: secrets in `appsettings*.json`, `Users.Password` as `nvarchar(20)`, the .NET 6 → .NET 10 LTS upgrade (.NET 8 and 9 are out of support since 10.11.2026; see #2), and a `/health` endpoint.

## Tools and Technologies Used

- **AWS:** EC2 (Oracle Linux 9, `m7i-flex.large`), imported AMI, Security Groups, IMDSv2, SSM Session Manager instead of SSH, the Free plan limits.
- **Terraform:** the instance, security group and outputs; state and `tfvars` kept out of Git.
- **Ansible:** `provision` and `deploy` roles, idempotence check with a second run, `no_log` for secrets.
- **Oracle Linux 9:** SELinux enforcing, firewalld, fail2ban, sshd hardening.
- **Docker / Docker Compose:** multi-stage non-root image, local stack with healthchecks, read-only root FS, `cap_drop: ALL`.
- **gitleaks:** full-history scan, PR gate, custom rules for low-entropy passwords.
- **GitHub Actions:** secret scan, actionlint, zizmor; all actions pinned to commit SHAs.
- **pre-commit, hadolint, Dependabot:** local checks and dependency updates.
- **Git / GitHub:** forks with `upstream`, one PR per change.
- **Trello:** personal board with HC-NN cards; GitHub Projects: the team board.

## Comments and Conclusions

The main lesson of the week is that the default settings are not enough. gitleaks with default rules found none of the 4 real passwords. The Oracle Linux image opened two firewall services that my role did not remove, because it only added what was needed. The empty client submodule made the playbook look like it changed something on every run. All three problems showed up only in real runs, not when I read the code. So I now check the result itself: a second run with `changed=0`, `firewall-cmd --list-services`, a scan with custom rules.

The second lesson is about limits. The AWS Free plan changed the region, the instance type and the source of the image. None of these changes weakened security: SSH is closed completely, and admin access goes through SSM.

Finally, I reviewed the repository before changing it and wrote the findings down for the team meeting. Because of this, the first meeting ended with real decisions (Write access, issue #7 for DevOps) instead of only introductions.

## Pull Requests

All work of this period, one PR per change. The PRs are in the forks for now; from the next period on, changes go as branches and PRs into `dev` of the course repository.

| PR | Repository | Card | What | Merged |
|---|---|---|---|---|
| [#1](https://github.com/mainocean/Streetcode-Server-December2026/pull/1) | server fork | HC-02 | Stop tracking `.env`, add `.env.example` | 07.12.2026 |
| [#2](https://github.com/mainocean/Streetcode-Server-December2026/pull/2) | server fork | HC-05 | Security baseline: secret scan, workflow lint, pre-commit, Dependabot | 07.12.2026 |
| [#3](https://github.com/mainocean/Streetcode-Server-December2026/pull/3) | server fork | HC-03 | Harden the API Dockerfile | 08.12.2026 |
| [#4](https://github.com/mainocean/Streetcode-Server-December2026/pull/4) | server fork | HC-04 | Local compose stack: API + MS SQL | 08.12.2026 |
| [#5](https://github.com/mainocean/Streetcode-Server-December2026/pull/5) | server fork | HC-17 | Terraform for EC2 + Ansible `provision`/`deploy` roles | 09.12.2026 |
| [#6](https://github.com/mainocean/Streetcode-Server-December2026/pull/6) | server fork | HC-22 | README: Local and Staging environments | 09.12.2026 |
| [#1](https://github.com/mainocean/Streetcode-Client-December2026/pull/1) | client fork | HC-22 | README: Local and Staging environments | 09.12.2026 |

## Appendix and Resources

- Previous report: —
- Server fork: https://github.com/mainocean/Streetcode-Server-December2026
- Client fork: https://github.com/mainocean/Streetcode-Client-December2026
- Course server repository: https://github.com/project-studying-dotnet/Streetcode-Server-December2026
- Course client repository: https://github.com/project-studying-dotnet/Streetcode-Client-December2026
- Team board: https://github.com/orgs/project-studying-dotnet/projects/31/views/1
- Personal board: https://trello.com/b/h3k7BiZk/historycode-streetcode-devsecops
- gitleaks configuration: https://github.com/gitleaks/gitleaks#configuration
- AWS SSM Session Manager: https://docs.aws.amazon.com/systems-manager/latest/userguide/session-manager.html
