# Streetcode Server: Architecture Decision Records

**Status:** draft for review.

These records were reverse-engineered from the code, the README and the DevOps
reports in `REPORTS/`. The original discussions are not recorded there, so the
reasons for ADR-001 to ADR-005 are inferred and need confirmation.

Project issue #77 plans one file per decision in `docs/adr/`. These records can
be split that way after review.

## ADR-001: Layered solution on ASP.NET Core 6

- **Status:** in use, reason inferred.
- **Context:** the backend serves a separate web client over HTTP.
- **Decision:** an ASP.NET Core 6 Web API split into `WebApi` (HTTP), `BLL`
  (application logic) and `DAL` (data access).
- **Consequences:** clear dependency direction. .NET 6 is out of support, so
  an upgrade is needed.

## ADR-002: Commands and queries with MediatR

- **Status:** in use, reason inferred.
- **Context:** there are many small operations over many entities.
- **Decision:** controllers send a MediatR request; a handler does the work and
  returns a FluentResults `Result`. AutoMapper maps entities to DTOs.
- **Consequences:** thin controllers and handlers that are easy to unit test,
  at the cost of many small files.

## ADR-003: EF Core with repositories over MS SQL Server

- **Status:** in use, reason inferred.
- **Context:** the content is strongly relational.
- **Decision:** Entity Framework Core, accessed through repositories behind
  `IRepositoryWrapper`. The API applies migrations when it starts.
- **Consequences:** no separate migration step. The database login needs rights
  to change the schema, and a failed migration is only logged.

## ADR-004: Media as encrypted files

- **Status:** in use, reason inferred.
- **Context:** images and audio are uploaded as Base64.
- **Decision:** files are encrypted with AES and stored in a directory; the
  database keeps their names.
- **Consequences:** every instance needs the same directory and the same key.
  Files cannot be read with another key.

## ADR-005: Scheduled jobs with Hangfire in MS SQL

- **Status:** in use, reason inferred.
- **Context:** address data and unused files need periodic processing.
- **Decision:** Hangfire runs inside the API and keeps its queue in MS SQL.
- **Consequences:** no separate scheduler. Distributed locks stop two instances
  from running the same job.

## ADR-006: Secrets only in environment variables

- **Status:** accepted.
- **Context:** passwords were committed to the repository.
- **Decision:** `appsettings*.json` hold no secrets. Values come from
  `STREETCODE_` environment variables; on staging, from SSM Parameter Store.
  gitleaks checks pull requests.
- **Consequences:** a new secret needs an entry in each environment. Passwords
  that were already published are treated as compromised.

## ADR-007: Staging on Elastic Beanstalk behind a load balancer

- **Status:** accepted.
- **Context:** a single VM with Docker Compose could not be updated without
  downtime.
- **Decision:** Elastic Beanstalk with two to four instances behind an
  Application Load Balancer, Amazon RDS for SQL Server Express for the
  database and EFS for uploaded files. See `deploy/eb/README.md`.
- **Consequences:** rolling deploys. Files and the database are shared by all
  instances. The load balancer costs money also with no instances running.

## ADR-008: CloudFormation and Ansible for infrastructure

- **Status:** accepted.
- **Context:** the environment has to be reproducible from the repository.
- **Decision:** CloudFormation describes AWS resources, Ansible configures the
  Jenkins VM, and Pulumi holds a separate stack of CloudWatch alarms.
- **Consequences:** infrastructure changes are reviewed as code. Three tools
  have to be known.

## ADR-009: Jenkins deploys, GitHub Actions checks

- **Status:** accepted.
- **Context:** the course uses Jenkins; pull request checks already run on
  GitHub.
- **Decision:** GitHub Actions runs the build, unit tests, SonarQube and secret
  scanning. Jenkins builds and scans the images from `dev` and deploys them to
  staging.
- **Consequences:** two CI systems to maintain.
