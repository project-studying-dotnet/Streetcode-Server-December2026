# API VM (Jenkins) in CloudFormation (#87)

The stack `streetcode-vm` in `eu-north-1` describes the VM `streetcode-dev`
(`t3.small`, 2 GB + swap), which runs Jenkins and builds the images. Ansible
installs the software on it (`deploy/ansible`). The site itself runs on Elastic
Beanstalk (`deploy/eb`).

| Resource | What it is |
|---|---|
| `AppInstance` | the VM; Jenkins history is on its root disk |
| `AppSecurityGroup` | outbound only |
| `AdminKeyPair` | SSH key of the admin user |
| `ScheduleGroup`, `SchedulerRole` | group and role of the schedules |
| `StartSchedule`, `StopSchedule` | the VM runs 09:00-02:00 Kyiv time |

The IAM role and instance profile `streetcode-jenkins` belong to the
`streetcode-staging` stack.

No port is open to the internet: admins connect through AWS SSM Session
Manager. The public IP is outbound only: the default VPC has no NAT gateway,
so the VM needs it for packages, container images and git.

## What the template expects in the account

The resources were imported into the stack, not created by it. To create them
in another account or region, these must exist first:

- The Oracle Linux 9 image imported as an AMI (Oracle publishes none in
  `eu-north-1`).
- The `streetcode-staging` stack, for the instance profile.
- An SSH key pair at `~/.ssh/streetcode_aws` / `.pub`.

## Updating

Use a change set (`CAPABILITY_NAMED_IAM`) and keep the previous parameter
values: another `AdminPublicKey` string would replace the key pair.

| Parameter | Value to use |
|---|---|
| `VpcId`, `SubnetId`, `AmiId` | those of the running VM (`aws ec2 describe-instances`) |
| `AdminPublicKey` | content of `~/.ssh/streetcode_aws.pub` |

Every resource has `DeletionPolicy: Retain`, so deleting the stack leaves it in
AWS.

Known drift after the import: tags and the role description keep their old
values until those properties change in the template. Drift detection reports
both schedules as `DELETED`: it looks them up outside their group.

## Cost

About $0.10/h while the VM runs. Stop it when nobody needs staging:

```bash
aws ec2 stop-instances --instance-ids <instance_id>
```
