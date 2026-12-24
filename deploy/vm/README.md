# API VM (Jenkins) in CloudFormation (#87)

`vm.yaml` describes resources that already exist and are still managed by
`deploy/terraform`: the SSH key pair, the security group, the VM and the night
stop/start schedule. The IAM role and instance profile `streetcode-jenkins`
belong to the `streetcode-staging` stack.

**Not imported yet.** Do not create a stack from this template: it must take
over the running resources through a CloudFormation import change set
(`CAPABILITY_NAMED_IAM`), after a snapshot of the VM disk.

| Parameter | Value to use |
|---|---|
| `VpcId`, `SubnetId`, `AmiId` | those of the running VM (`aws ec2 describe-instances`) |
| `AdminPublicKey` | content of `~/.ssh/streetcode_aws.pub` |

Every resource has `DeletionPolicy: Retain`, so deleting the stack leaves it in
AWS. Remove `deploy/terraform` only after the import is checked for drift and a
Jenkins build passes.
