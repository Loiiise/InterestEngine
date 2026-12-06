# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# InterestEngine.Web is published ahead of time (AOT) to WebAssembly, which needs the native toolchain. Installed
# before the restore so it stays in an early, cacheable layer.
RUN dotnet workload install wasm-tools

# The AOT compilation links its output through emscripten's emcc, which is a Python program, and the SDK image ships
# no Python. It looks for "python" rather than "python3", which Debian's package does not provide, so the symlink is
# load-bearing and not tidiness.
RUN apt-get update \
    && apt-get install -y --no-install-recommends python3 \
    && ln -sf /usr/bin/python3 /usr/bin/python \
    && rm -rf /var/lib/apt/lists/*

# Every project takes its target framework and its package versions from these two files, so the restore needs them
# as much as it needs the project files. global.json pins the SDK band the workload above belongs to.
COPY global.json Directory.Build.props Directory.Packages.props ./

# The project files on their own first, so a change to the code doesn't throw the restore away. The website
# references the Runner, which references everything else, so all ten are needed.
COPY src/InterestEngine.Core/InterestEngine.Core.csproj src/InterestEngine.Core/
COPY src/InterestEngine.Tax/InterestEngine.Tax.csproj src/InterestEngine.Tax/
COPY src/InterestEngine.CompoundInterest/InterestEngine.CompoundInterest.csproj src/InterestEngine.CompoundInterest/
COPY src/InterestEngine.Loan/InterestEngine.Loan.csproj src/InterestEngine.Loan/
COPY src/InterestEngine.Mortgage/InterestEngine.Mortgage.csproj src/InterestEngine.Mortgage/
COPY src/InterestEngine.Pension/InterestEngine.Pension.csproj src/InterestEngine.Pension/
COPY src/InterestEngine.Plan/InterestEngine.Plan.csproj src/InterestEngine.Plan/
COPY src/InterestEngine.Data/InterestEngine.Data.csproj src/InterestEngine.Data/
COPY src/InterestEngine.Runner/InterestEngine.Runner.csproj src/InterestEngine.Runner/
COPY src/InterestEngine.Web/InterestEngine.Web.csproj src/InterestEngine.Web/
RUN dotnet restore src/InterestEngine.Web/InterestEngine.Web.csproj

COPY src/ src/
RUN dotnet publish src/InterestEngine.Web/InterestEngine.Web.csproj -c Release -o /app/publish --no-restore

# ---- Runtime stage ----
# A standalone WebAssembly application publishes static files and no server, so there is nothing to "dotnet run"
# here. The runtime image is a file server, and the aspnet base image would be dead weight carrying a runtime that
# never executes. Nothing a visitor types ever reaches this container: every calculation runs in their own browser.
FROM caddy:2-alpine AS runtime

# Links the package on GHCR back to this repository, so the image people pull says where it came from. On this stage
# rather than the build one: the runtime stage is the image that gets pushed, and a label on a stage that is thrown
# away is a label on nothing.
LABEL org.opencontainers.image.source=https://github.com/Loiiise/InterestEngine

# Deliberately a plain COPY of a file in the repository rather than a heredoc: heredocs need BuildKit, and an image
# that only builds on some installations of Docker is not worth the tidiness.
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=build /app/publish/wwwroot /srv

# The port the server's stack and its route forward to. Those live in another repository, so changing this number
# means changing the Caddyfile here and both of those in the same breath.
EXPOSE 8080

# Asserted from inside the container: the start page has to come back with a 200. That shows both that Caddy took
# the Caddyfile and that the published site landed in /srv; without index.html every address ends in a 404. The
# deploy brings the container up with `docker compose up -d --wait`, which turns a container that never reports
# healthy into a deploy that fails rather than a site that answers with errors. busybox's wget, which the image
# already carries, is enough here: it fails on any status that isn't a success.
HEALTHCHECK --interval=15s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -q -O /dev/null http://127.0.0.1:8080/ || exit 1
