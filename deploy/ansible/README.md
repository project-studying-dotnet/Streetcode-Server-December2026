# Staging configuration (Ansible)

Configures the VM of the `streetcode-vm` stack (`deploy/vm`): the host and Jenkins.
The application runs on Elastic Beanstalk (`deploy/eb`) with RDS. Everything runs from your machine over SSM; the VM has no inbound SSH
port.

| Role | What it does |
|---|---|
| `provision` | Package updates, Docker CE + Compose with a hardened `daemon.json`, SELinux enforcing, firewalld with `ssh` and `http` only, fail2ban, SSH without root or passwords, a `deploy` user |
| `jenkins` | Jenkins controller in Docker on `127.0.0.1:8081`, configured by JCasC, and a build agent on the host (`jenkins-agent` user, Trivy). Off the default run with `--skip-tags jenkins` |

## Before the first run

- The VM `streetcode-dev` is running.
- AWS CLI v2 with the
  [Session Manager plugin](https://docs.aws.amazon.com/systems-manager/latest/userguide/session-manager-working-with-install-plugin.html)
  and a profile named `streetcode`.
- Ansible core 2.15+.
- The SSH key pair `~/.ssh/streetcode_aws` whose public half is on the VM.

Add this entry to `~/.ssh/config`, with `HostName` set to the instance ID:

```bash
aws cloudformation describe-stack-resource --stack-name streetcode-vm --logical-resource-id AppInstance --query StackResourceDetail.PhysicalResourceId --output text --profile streetcode --region eu-north-1
```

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

## Secrets

Generated on the first run and kept on the control machine in
`deploy/ansible/.secrets/` (git-ignored), never in git or on the CI:
`jenkins_admin_password`, the Jenkins `admin` login. The application's secrets
are in SSM Parameter Store (`deploy/eb/README.md`).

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
