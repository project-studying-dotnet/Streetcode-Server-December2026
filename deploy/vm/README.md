# API VM (Jenkins) in CloudFormation (#87)

The stack `streetcode-vm` owns the SSH key pair, the security group, the VM, the
schedule group, the scheduler role (imported) and the schedules
`streetcode-vm-start` / `streetcode-vm-stop` (created). The IAM role and instance
profile `streetcode-jenkins` belong to the `streetcode-staging` stack.

`deploy/terraform` still holds the same resources and the old schedules
`streetcode-start` / `streetcode-stop`. Never run `terraform destroy`.

Update with a change set (`CAPABILITY_NAMED_IAM`), keeping previous parameter
values: another `AdminPublicKey` string would replace the key pair.

| Parameter | Value to use |
|---|---|
| `VpcId`, `SubnetId`, `AmiId` | those of the running VM (`aws ec2 describe-instances`) |
| `AdminPublicKey` | content of `~/.ssh/streetcode_aws.pub` |

Every resource has `DeletionPolicy: Retain`, so deleting the stack leaves it in
AWS. Remove `deploy/terraform` only after the import is checked for drift and a
Jenkins build passes.

Known drift after the import: tags and the role description keep their old
values until those properties change in the template. Drift detection reports
both schedules as `DELETED`: it looks them up outside their group.
