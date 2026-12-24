variable "region" {
  description = "AWS region for all resources: the account allows only this region"
  type        = string
  default     = "eu-north-1"
}

variable "aws_profile" {
  description = "AWS CLI profile of the IAM user that runs Terraform"
  type        = string
  default     = "streetcode"
}

variable "ssh_public_key_path" {
  description = "Public half of the key used for SSH"
  type        = string
  default     = "~/.ssh/streetcode_aws.pub"
}

variable "instance_type" {
  description = "Jenkins and image builds: 2 GB plus swap, a full build peaks at about 3 GB. The account runs only free-tier-eligible types"
  type        = string
  default     = "t3.small"
}

variable "root_volume_gb" {
  description = "Root disk size, GB: the Oracle AWS image itself is 37 GB"
  type        = number
  default     = 40
}

variable "ami_name_tag" {
  description = "Name tag of the AMI imported from Oracle's official AWS image"
  type        = string
  default     = "ol9u8-x86_64-aws-b294"
}

variable "schedule_enabled" {
  description = "Start and stop the API VM on schedule. false keeps the schedules but pauses them"
  type        = bool
  default     = true
}

variable "schedule_timezone" {
  description = "Time zone of the schedule: Kyiv time, summer time included"
  type        = string
  default     = "Europe/Kyiv"
}

variable "schedule_start_cron" {
  description = "When the VM starts: every day at 09:00"
  type        = string
  default     = "cron(0 9 * * ? *)"
}

variable "schedule_stop_cron" {
  description = "When the VM stops: every day at 02:00, no days off"
  type        = string
  default     = "cron(0 2 * * ? *)"
}
