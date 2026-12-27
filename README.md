[BACKEND_REPOSITORY]: https://github.com/project-studying-dotnet/Streetcode-Server-December2026
[FRONTEND_REPOSITORY]: https://github.com/project-studying-dotnet/Streetcode-Client-December2026
[BACKEND_PULL_REQUESTS]: https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pulls

<p align="center">
  <a href="https://softserve.academy/">
    <img src="./StreetCodeLogo.jpg" alt="Streetcode logo" width="360">
  </a>
</p>

# Streetcode Server

The backend for Streetcode.

[🖥️ Backend repository][BACKEND_REPOSITORY] · [🎨 Frontend repository][FRONTEND_REPOSITORY] · [🚀 Installation](#installation) · [🧪 Usage](#usage) · [🤝 Contributing](#contributing)

[![Build and Tests](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/actions/workflows/build.yml/badge.svg?branch=dev&event=push)](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/actions/workflows/build.yml)
[![Quality Gate](https://sonarcloud.io/api/project_badges/measure?project=project-studying-dotnet_Streetcode-Server-December2026&metric=alert_status)](https://sonarcloud.io/dashboard?id=project-studying-dotnet_Streetcode-Server-December2026)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=project-studying-dotnet_Streetcode-Server-December2026&metric=coverage)](https://sonarcloud.io/dashboard?id=project-studying-dotnet_Streetcode-Server-December2026)
[![Open Issues](https://img.shields.io/github/issues/project-studying-dotnet/Streetcode-Server-December2026?style=flat-square)](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/issues)
[![Open Pull Requests](https://img.shields.io/github/issues-pr/project-studying-dotnet/Streetcode-Server-December2026?style=flat-square)](https://github.com/project-studying-dotnet/Streetcode-Server-December2026/pulls)

## Vision and mission

**Vision.** The largest platform about the history of Ukraine, built in the space of cities.

**Mission.** To fill the gaps in the historical memory of Ukrainians.

## Table of contents

- [🚀 Installation](#installation)
  - [Prerequisites](#prerequisites)
  - [Environment](#environment)
  - [Clone](#clone)
  - [Set up the database](#set-up-the-database)
  - [Run locally](#run-locally)
  - [Connect to the local database](#connect-to-the-local-database)
  - [Run with Docker Compose](#run-with-docker-compose)
  - [Run with Docker](#run-with-docker)
- [🧪 Usage](#usage)
  - [Swagger UI](#swagger-ui)
  - [Use the API without Swagger UI](#use-the-api-without-swagger-ui)
  - [Run tests](#run-tests)
  - [Check code style](#check-code-style)
- [📚 Documentation](#documentation)
- [🤝 Contributing](#contributing)
  - [Gitflow](#gitflow)
  - [Hotfixes](#hotfixes)
  - [Issue flow](#issue-flow)
- [👥 Team and acknowledgments](#team-and-acknowledgments)
- [FAQ](#faq)
- [Support](#support)
- [License](#license)

## Installation

### Prerequisites

- [ASP.NET Core Runtime 6.0.12](https://dotnet.microsoft.com/en-us/download/dotnet/6.0)
- [Microsoft SQL Server 2017 or later](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)
- [NUKE Build 6.2.1 or later](https://nuke.build/)

Install the NUKE global tool. Replace `<VERSION_NUMBER>` with the version you want to install.

```bash
dotnet tool install Nuke.GlobalTool --global --version <VERSION_NUMBER>
```

### Environment

`appsettings*.json` hold no secrets. Set them as environment variables with
the `STREETCODE_` prefix; `__` (two underscores) separates nested keys.

| Variable | Setting | Required |
|---|---|---|
| `STREETCODE_ConnectionStrings__DefaultConnection` | MS SQL connection string | yes |
| `STREETCODE_Blob__BlobStoreKey` | AES key for stored files, exactly 32 characters | yes |
| `STREETCODE_Payment__Token` | monobank token | no, payments are off without it |
| `STREETCODE_Instagram__InstagramToken` | Instagram token | no, the Instagram feed is off without it |
| `STREETCODE_EmailConfiguration__Password` | SMTP password | no, email is off without it |

Example for a local SQL Server, in bash:

```bash
export STREETCODE_ConnectionStrings__DefaultConnection="Server=127.0.0.1;Database=StreetcodeDb;User Id=sa;Password=<your-password>;TrustServerCertificate=True;MultipleActiveResultSets=true"
export STREETCODE_Blob__BlobStoreKey="$(openssl rand -hex 16)"
```

In PowerShell:

```powershell
$env:STREETCODE_ConnectionStrings__DefaultConnection = "Server=127.0.0.1;Database=StreetcodeDb;User Id=sa;Password=<your-password>;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

In Visual Studio or Rider, set them in the run configuration. Do not add
them to `Properties/launchSettings.json`: that file is committed.

Keep the `BlobStoreKey` value: files stored with one key cannot be read with
another.

### Clone

Clone the [backend repository][BACKEND_REPOSITORY] over HTTPS.

```bash
git clone https://github.com/project-studying-dotnet/Streetcode-Server-December2026.git
```

If you have a GitHub SSH key configured, you can clone over SSH.

```bash
git clone git@github.com:project-studying-dotnet/Streetcode-Server-December2026.git
```

### Set up the database

1. **Set the connection string.** Set `STREETCODE_ConnectionStrings__DefaultConnection` (see [Environment](#environment)). Do not put it in `appsettings.json`.
2. **Create the local database.** Run the project and check that the database was created and populated with data.

### Run locally

1. Run the Streetcode project.
2. In your browser, open [Swagger UI](https://localhost:5001/swagger/index.html).
3. If Swagger UI is already open, reload the page.

### Connect to the local database

1. Launch **SQL Server Management Studio (SSMS)**.
2. In the connection dialog, enter `localhost` as **Server name** and select **Windows Authentication**.
3. After connecting, right-click the server node at the top of **Object Explorer**.
4. Select **Properties**.
5. In **Properties**, open the **Security** page.
6. Under **Server authentication**, make sure **SQL Server and Windows Authentication mode** is selected.
7. Select **OK**.
8. In **Object Explorer**, expand the server's **Security** folder.
9. Expand **Logins**.
10. Find the `sa` login. It may appear last. If you cannot find it, see [Why login without rights cannot see sa login](https://stackoverflow.com/questions/35753254/why-login-without-rights-can-see-sa-login).
11. Right-click `sa` and select **Properties**.
12. Set and confirm the default password from the original local setup, `Admin@1234`.
13. Open the **Status** page. Under **Login**, select **Enabled**.
14. Select **OK**.

Connect to the local instance with username `sa` and password `Admin@1234`. These credentials are for the localhost exercise.

### Run with Docker Compose

Starts MS SQL and the API locally. Needs Docker with the Compose plugin.

1. Create your `.env` from the template:

   ```bash
   cp .env.example .env
   ```

2. In `.env`, set `SA_PASSWORD` (8+ characters with upper case, lower case,
   digits and symbols) and `BLOB_STORE_KEY` (exactly 32 characters, for
   example from `openssl rand -hex 16`). Keep the key: files stored with one
   key cannot be read with another.

3. Build and start the stack:

   ```bash
   docker compose up -d --build
   ```

4. Open Swagger UI at <http://localhost:5000/swagger>. The API runs with the
   `Local` environment. Change the ports with `API_PORT` and
   `MS_SQL_DB_PORT` in `.env`.

Both ports listen on `127.0.0.1` only. The API container runs as a non-root
user with a read-only file system.

Stop the stack with `docker compose down`. Add `-v` to delete the database
and stored files as well.

### Run with Docker

1. In the **build** project, find the **Targets** folder.
2. Open `SetupPublicBuild.cs` to locate the `SetupDocker` target.
3. Open Command Prompt, PowerShell, or a Linux terminal. From the repository root, enter the `Streetcode` directory and run the target.

   ```bash
   cd ./Streetcode
   nuke SetupDocker
   ```

When the target completes, check that the Docker images have been created and that the backend, frontend, database, and Redis containers are running.

> 🧹 **Docker cleanup.** To delete the images, containers, and volumes created by the setup, run the following from the repository root. Removing a volume also removes its stored data.

```bash
cd ./Streetcode
nuke CleanDocker
```

## Usage

### Swagger UI

Run the Streetcode project and open [https://localhost:5001/swagger/index.html](https://localhost:5001/swagger/index.html). If the page is already open, reload it.

### Use the API without Swagger UI

Run the Streetcode project with any profile other than `Local` and use `http://localhost:5000` as the base URL. Test the API endpoints with [Postman](https://www.postman.com/) or your preferred API client.

### Run tests

From the repository root, run the xUnit project.

```bash
dotnet test Streetcode/Streetcode.XUnitTest/Streetcode.XUnitTest.csproj
```

To run all test projects included in the solution, run `dotnet test Streetcode/Streetcode.sln`. Configure any services required by the test projects before running the full suite locally.

### Check code style

<!-- The original README has no code-style steps in this section. -->

## Documentation

<!-- Add the documentation link for your group when available. -->

## Contributing

### Gitflow

Gitflow is a lightweight, branch-based workflow that uses feature branches and multiple primary branches. This group uses `dev` as its development branch.

1. **Update the development branch.** Check out `dev` and pull the latest changes.
2. **Fork the backend repository and name your branch.** Start your branch from `dev`. Use a short, descriptive name such as `increase-test-timeout` or `add-code-of-conduct`.
3. **Make your changes.** Implement the changes on your branch.
4. **Commit and push.** Give each commit a descriptive message, such as `fix typo` or `increase rate limit`. Group related changes in one commit.
5. **Sync before opening a PR.** Check the state of `dev`, switch to your working branch, and run `git merge dev`. Resolve local conflicts.
6. **Open a pull request.** Go to [backend pull requests][BACKEND_PULL_REQUESTS] and select `dev` as the target branch.
7. **Assign reviewers.** Reviewers leave questions, comments, and suggestions. Address feedback and obtain approval.
8. **Merge after approval.** Resolve any remaining conflicts and meet the required reviews and status checks shown in GitHub before merging into `dev`.
9. **Delete the merged branch.** Remove the branch once the pull request has been merged.

### Hotfixes

1. For an urgent change, branch from `dev` to implement and test the fix.
2. Once the hotfix is ready, merge it into `dev`.

### Pre-commit hooks (optional)

The hooks catch secrets (gitleaks) and workflow mistakes (actionlint, zizmor) before the commit. Install [pre-commit](https://pre-commit.com/#install), then run `pre-commit install` once in your clone.

### Issue flow

<!-- The original README has no issue-flow steps in this section. -->

## Team and acknowledgments

| Role | GitHub |
| --- | --- |
| Project manager | [@IrynaZavushchak](https://github.com/IrynaZavushchak) |
| Tech expert | [@LanchevychMaxym](https://github.com/LanchevychMaxym) |
| Business analyst | [@vladnvp](https://github.com/vladnvp) |

### Original development team

These contributors started the Streetcode project.

[@Kotusyk](https://github.com/Kotusyk), [@Kasterov](https://github.com/Kasterov), [@Katerix](https://github.com/Katerix), [@Tysyatsky](https://github.com/Tysyatsky), [@MementoMorj](https://github.com/MementoMorj), [@Chynchenko](https://github.com/Chynchenko), [@NadiaKishchuk](https://github.com/NadiaKishchuk), [@Dobriyr](https://github.com/Dobriyr), [@DanyilTerentiev](https://github.com/DanyilTerentiev), [@ValDekh](https://github.com/ValDekh), [@ormykhalyshyn](https://github.com/ormykhalyshyn), [@MaksBrat](https://github.com/MaksBrat), [@Lolimkeri](https://github.com/Lolimkeri).

## FAQ

**Can't install .NET Core 6.0.0 or later in Visual Studio?** Try [Visual Studio 2022](https://visualstudio.microsoft.com/ru/free-developer-offers/).

## Support

Contact @ira_zavushchak on Discord.

## License

[MIT License](http://opensource.org/licenses/mit-license.php)

Copyright © 2026 [SoftServe IT Academy](https://softserve.academy/).
