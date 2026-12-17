# Staging configuration (Ansible)

Configures the API VM that `deploy/terraform` creates (#36): the server stack
from `dev`, MS SQL, Jenkins, and the MS SQL proxy for the Elastic Beanstalk
stage. Everything runs from your machine over SSM; the VM has no inbound SSH
port.

| Role | What it does |
|---|---|
| `provision` | Package updates, Docker CE + Compose with a hardened `daemon.json`, SELinux enforcing, firewalld with `ssh` and `http` only, fail2ban, SSH without root or passwords, a `deploy` user |
| `deploy` | Checks out `dev` into `/opt/streetcode`, writes `.env` with a generated SA password and file encryption key, runs the root `docker-compose.yml` with the API on port 80 and waits for Swagger to answer 200 |
| `jenkins` | Jenkins controller in Docker on `127.0.0.1:8081`, configured by JCasC, and a build agent on the host (`jenkins-agent` user, Trivy). Off the default run with `--skip-tags jenkins` |
| `eb_sql_proxy` | A `socat` container that forwards the VM's private address `:1433` to MS SQL on loopback, so the Elastic Beanstalk API can reach the database. Runs only with `--tags eb_sql` |

## Before the first run

- The VM from `deploy/terraform` is running.
- AWS CLI v2 with the
  [Session Manager plugin](https://docs.aws.amazon.com/systems-manager/latest/userguide/session-manager-working-with-install-plugin.html)
  and a profile named `streetcode`.
- Ansible core 2.15+.
- The SSH key pair `~/.ssh/streetcode_aws` that Terraform put on the VM.

Add this entry to `~/.ssh/config`, with `HostName` set to
`terraform output instance_id`:

```text
Host streetcode-dev
  HostName i-0123456789abcdef0
  User opc
  IdentityFile ~/.ssh/streetcode_aws
  IdentitiesOnly yes
  ProxyCommand aws ssm start-session --target %h --document-name AWS-StartSSHSession --parameters portNumber=%p --profile streetcode --region eu-north-1
```

Connect once by hand to accept the host key (`host_key_checking` is on):

```bash
ssh streetcode-dev
```

## Usage

```bash
cd deploy/ansible
cp inventory.ini.example inventory.ini
ansible-galaxy collection install -r requirements.yml
ansible-playbook site.yml
```

Run the playbook a second time: it must finish with `changed=0`. The roles are
idempotent, so a repeated run only confirms the state.

Check that the API answers and the containers run as the `deploy` user:

```bash
ssh streetcode-dev 'curl -s -o /dev/null -w "%{http_code}\n" http://127.0.0.1/swagger/index.html'
ssh streetcode-dev 'sudo docker ps'
```

**Redeploy** the latest `dev` by running `ansible-playbook site.yml` again.

## Secrets

Generated on the first run and kept on the control machine in
`deploy/ansible/.secrets/` (git-ignored), never in git or on the CI:

| File | Used for |
|---|---|
| `sa_password` | MS SQL `sa` password (the role adds the `Sc1-` prefix for the MS SQL policy) |
| `blob_store_key` | `STREETCODE_Blob__BlobStoreKey`, the 32-character key for stored files |
| `jenkins_admin_password` | Jenkins `admin` login |
| `monobank_token`, `instagram_token`, `smtp_password` | Optional: create the file to switch the integration on; a missing file means an empty value |

The values reach the API as environment variables through `/opt/streetcode/.env`
(mode `0600`, owner `deploy`). Keep a copy of `.secrets/` outside the repo:
losing `blob_store_key` makes the stored files unreadable.

## Jenkins

```bash
ansible-playbook site.yml --tags jenkins
```

- **Controller**: `/opt/jenkins` on the VM, configured entirely by JCasC
  (`roles/jenkins/templates/casc.yaml.j2`): changes made in the UI are
  overwritten on the next restart. It runs no builds.
- **Agent**: the host itself, user `jenkins-agent`, reached from the
  controller over SSH with a generated key and a pinned host key. Only the
  host can use the instance role (IMDS hop limit 1), which the deploy to
  Elastic Beanstalk needs.
- **Job** `streetcode-server`: polls `dev` every 5 minutes and runs the
  `Jenkinsfile` from the repository root (next PR of #36; until then the job
  finds no `Jenkinsfile` and fails).
- **No inbound port**: open the UI through the SSM tunnel, then
  <http://localhost:8081>, login `admin`:

```bash
ssh -N -L 8081:127.0.0.1:8081 streetcode-dev
```

## MS SQL for Elastic Beanstalk

```bash
ansible-playbook site.yml --tags eb_sql
```

MS SQL keeps listening on `127.0.0.1:1433`. The `socat` container listens on
the VM's private address and passes TCP through unchanged (the SQL client's
TLS included); firewalld lets the VPC (`172.31.0.0/16`) in, and the security
group of the Elastic Beanstalk stage (a later step of #36) narrows it to
its instances. The running API and MS SQL containers are not restarted. Set
`eb_sql_proxy_enabled: false` and run the tag again to remove the proxy.
