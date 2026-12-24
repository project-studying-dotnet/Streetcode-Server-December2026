# Staging infrastructure (AWS, Terraform)

The API VM of the team staging (#36) in `eu-north-1`. Ansible installs the
software on it (`deploy/ansible`); this folder only creates the machine and
its network rules. The site itself runs on Elastic Beanstalk behind an ALB,
described in CloudFormation (`deploy/eb`).

```text
browser ──443──> ALB ──> Elastic Beanstalk (client, API) ──1433──> RDS for SQL Server
                                                          API VM (Jenkins)
                                                                    no port open to the internet
```

| Resource | What it is |
|---|---|
| `aws_instance.app` | API VM `streetcode-dev`, `t3.small` (2 GB + swap): Jenkins and image builds |
| `aws_security_group.app` | API VM: outbound only |
| `aws_key_pair.admin` | SSH key for the admin user |

The VM has no inbound SSH port: admins connect through AWS SSM Session
Manager.

## Before the first run

- AWS CLI profile `streetcode` (variable `aws_profile`) for an IAM user that
  may manage EC2 in `eu-north-1`.
- The Oracle Linux 9 image imported into the account, tagged
  `ol9u8-x86_64-aws-b294` (variable `ami_name_tag`): Oracle publishes no AMIs
  in `eu-north-1`.
- SSM Default Host Management Configuration turned on in the account, so the
  VM shows up in Session Manager without an instance profile.
- An SSH key pair at `~/.ssh/streetcode_aws` / `.pub`.

## Usage

```bash
cd deploy/terraform
cp backend.hcl.example backend.hcl   # set the bucket name
terraform init -backend-config=backend.hcl
terraform plan
terraform apply
```

`terraform output` prints the instance ID for `~/.ssh/config` (SSH through
SSM).

- **State is in S3** with a DynamoDB lock. Both come from the
  `streetcode-tfstate` CloudFormation stack (`deploy/bootstrap/tfstate.yaml`).
- **The VM stops at 02:00 and starts at 09:00 Kyiv time** (`schedule.tf`).
  Set `schedule_enabled = false` to pause the schedules.
- **Run `plan` while the VM is running.** A stopped VM reports no public IP,
  and Terraform then proposes changes that are not real.
- **The public IP is outbound only.** The default VPC has no NAT gateway, so
  the VM needs it for packages, container images and git. Nothing listens on
  it from the internet.

## Cost

About $0.10/h while the VM runs. Stop it when nobody needs staging:

```bash
aws ec2 stop-instances --instance-ids <instance_id>
```
