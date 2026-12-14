# Staging infrastructure (AWS, Terraform)

The shared staging environment for the team (#36): two EC2 VMs in
`eu-north-1`. Ansible installs the software on them; this folder only creates
the machines and the network rules.

```text
internet ──80──> edge VM (nginx, client, GitHub sign-in) ──80──> API VM (API + MS SQL in Docker)
                 Elastic IP                                       no public port
```

| Resource | What it is |
|---|---|
| `aws_instance.app` | API VM `streetcode-dev`, `m7i-flex.large` (8 GB): the API, MS SQL and image builds |
| `aws_instance.edge` | Edge VM `streetcode-edge`, `t3.small`: host nginx serves the client and proxies `/api` and `/swagger` |
| `aws_eip.site` | The site's stable public address, attached to the edge VM |
| `aws_security_group.app` | API VM: port 80 from the edge VM only (by security group), nothing else inbound |
| `aws_security_group.edge` | Edge VM: port 80 from `http_cidr` (default: the admin IP only) |
| `aws_key_pair.admin` | SSH key for the admin user |

No VM has an inbound SSH port: admins connect through AWS SSM Session Manager.

## Before the first run

- AWS CLI profile `streetcode` (variable `aws_profile`) for an IAM user that
  may manage EC2 in `eu-north-1`.
- The Oracle Linux 9 image imported into the account, tagged
  `ol9u8-x86_64-aws-b294` (variable `ami_name_tag`): Oracle publishes no AMIs
  in `eu-north-1`.
- SSM Default Host Management Configuration turned on in the account, so the
  VMs show up in Session Manager without an instance profile.
- An SSH key pair at `~/.ssh/streetcode_aws` / `.pub`.

## Usage

```bash
cd deploy/terraform
cp terraform.tfvars.example terraform.tfvars   # set admin_cidr to your IP
terraform init
terraform plan
terraform apply
```

`terraform output` prints the site address and the instance IDs for
`~/.ssh/config` (SSH through SSM).

- **`http_cidr`** opens the site beyond the admin IP. Set it to `0.0.0.0/0`
  only together with the GitHub sign-in on the edge VM (Ansible, next PR):
  Swagger is on in this environment.
- **State is local** (`terraform.tfstate`, git-ignored) and lives with the
  person who runs Terraform for staging. Moving it to an S3 backend is a
  follow-up.
- **Run `plan` while the VMs are running.** A stopped VM reports no public
  IP, and Terraform then proposes changes that are not real.
- **`associate_public_ip_address` on the edge VM is ignored after creation**
  (see the `lifecycle` block): the AWS provider reads it back as `true` once
  the Elastic IP is attached and would otherwise replace the VM on every
  plan.

## Cost

About $0.12/h for both VMs while they run, plus about $3.65 a month for the
Elastic IP. Stop the VMs when nobody needs staging:

```bash
aws ec2 stop-instances --instance-ids <app_id> <edge_id>
```
