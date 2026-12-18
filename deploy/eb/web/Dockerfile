# syntax=docker/dockerfile:1
# The React client + nginx for Elastic Beanstalk. Built by Jenkins,
# pushed to ECR as <prefix>-web.
ARG NODE_IMAGE=docker.io/library/node:20-bookworm
# Mainline: stable 1.30.6 carries four fixable CRITICAL CVEs (fixed in
# 1.30.7, not published as an image yet). Pinned by digest.
ARG NGINX_IMAGE=docker.io/nginxinc/nginx-unprivileged:1.31.7-alpine@sha256:b5047b9b76845eac124358373c6852377c52e4b05834a47647e955dd91cb8f1e

# ---- build the client. Debian, not alpine: a dependency is fetched with git
FROM ${NODE_IMAGE} AS build
ARG CLIENT_REPO=https://github.com/project-studying-dotnet/Streetcode-Client-December2026.git
ARG CLIENT_REF=main
WORKDIR /src
RUN git clone --depth 1 --branch "${CLIENT_REF}" "${CLIENT_REPO}" . \
 && git rev-parse HEAD > /tmp/client-commit
# TEMPORARY, remove with Streetcode-Client-December2026#2: the client
# hard-codes an Azure backend for production builds. Point it at /api on the
# same host (nginx proxies it to the API). Fails if the line is not there, so
# the patch cannot outlive the fix unnoticed.
ARG CLIENT_API_FILE=src/app/api/agent.api.ts
RUN grep -q "azurewebsites\.net/api'" "${CLIENT_API_FILE}" \
 && sed -i "s#'https://[^']*azurewebsites\.net/api'#'/api'#" "${CLIENT_API_FILE}" \
 && ! grep -q azurewebsites "${CLIENT_API_FILE}"
# The client repo git-ignores package-lock.json, so without one every build
# resolved the newest versions, and a build from 18.12.2026 mounted nothing
# (empty #root, no error). client-package-lock.json pins the versions of the
# last build that rendered (npm install --package-lock-only
# --before=2026-12-15T00:00:00Z on the client's package.json). npm ci fails
# if package.json no longer matches it: regenerate the lock file then, and
# check that the page renders. Drop it once the client commits its own.
# --ignore-scripts: no dependency needs an install script (sass is pure JS)
COPY client-package-lock.json package-lock.json
RUN npm ci --ignore-scripts --no-audit --no-fund && npm run build

# ---- serve: unprivileged nginx (uid 101), no shell needed at runtime
FROM ${NGINX_IMAGE}
# Security fixes from Alpine that the base image does not have yet
# (e.g. brotli-libs CVE-2026-111497); the build fails if apk cannot fetch them
USER 0
RUN apk upgrade --no-cache
COPY --chown=root:root nginx-main.conf /etc/nginx/nginx.conf
COPY --chown=root:root default.conf /etc/nginx/conf.d/default.conf
COPY --from=build --chown=root:root /src/dist /usr/share/nginx/html
COPY --from=build --chown=root:root /tmp/client-commit /usr/share/nginx/client-commit
# nginx-unprivileged already runs as 101; say it so scanners and readers see it
USER 101
EXPOSE 8080
