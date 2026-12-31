# syntax=docker/dockerfile:1
# Streetcode API — multi-stage build, non-root runtime.
ARG DOTNET_VERSION=10.0

# ---- build: restore (cached layer) -> publish Release ----
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src

# Only the project files first, so `dotnet restore` is cached
# until a dependency changes.
COPY Directory.Build.props Streetcode/settings.ruleset ./
COPY Streetcode/Streetcode.WebApi/Streetcode.WebApi.csproj Streetcode.WebApi/
COPY Streetcode/Streetcode.BLL/Streetcode.BLL.csproj Streetcode.BLL/
COPY Streetcode/Streetcode.DAL/Streetcode.DAL.csproj Streetcode.DAL/
RUN dotnet restore Streetcode.WebApi/Streetcode.WebApi.csproj

COPY Streetcode/ ./
RUN dotnet publish Streetcode.WebApi/Streetcode.WebApi.csproj \
      --configuration Release --no-restore \
      --output /app/publish /p:UseAppHost=false

# ---- runtime: ASP.NET only, no SDK, no curl/gpg ----
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS runtime

# The image has its own non-root user (app, 1654), but the blobs already
# stored on EFS belong to 10001 (deploy/eb), so keep that id.
RUN mkdir -p /app/data/blobs \
 && chown -R 10001:10001 /app/data

WORKDIR /app
# App files stay owned by root: the process can read them, not modify them.
COPY --from=build /app/publish ./

# Non-root cannot bind :80, so listen on 8080.
# Blob storage moves from ../../BlobStorageFolder/ (= /) to a writable dir.
ENV ASPNETCORE_URLS=http://+:8080 \
    STREETCODE_Blob__BlobStorePath=/app/data/blobs/

# The nuke Clean* targets find Streetcode images by this label.
LABEL atom="Streetcode"

USER 10001:10001
EXPOSE 8080
ENTRYPOINT ["dotnet", "Streetcode.WebApi.dll"]
