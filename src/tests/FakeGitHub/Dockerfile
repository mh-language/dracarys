# Fake GitHub of the Dracarys tests (F03-E01, F03-E08), for the E2E stack.
#   docker build -f src/tests/FakeGitHub/Dockerfile -t dracarys/fake-github src/tests
# The bare repositories go in the volume /srv/git, laid out as <owner>/<repo>.git (the builder
# test-monorepo/build.mh writes them). It runs as root so that it can push into a volume written by
# another user; git http-backend runs with safe.directory=*.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY FakeGitHub/FakeGitHub.csproj FakeGitHub/
RUN dotnet restore FakeGitHub/FakeGitHub.csproj
COPY FakeGitHub/ FakeGitHub/
RUN dotnet publish FakeGitHub/FakeGitHub.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
# git with git-http-backend, which serves clone, fetch and push over HTTP (F03-T07), and with
# git merge-tree --write-tree (git 2.38 or later), which merges a pull request without a working
# tree (F09-T01).
RUN apt-get update \
 && apt-get install -y --no-install-recommends git \
 && rm -rf /var/lib/apt/lists/* \
 && test -x "$(git --exec-path)/git-http-backend" \
 && git merge-tree -h 2>&1 | grep -q -- --write-tree
WORKDIR /app
COPY --from=build /app ./
ENV FAKE_GITHUB_REPOS_DIR=/srv/git
VOLUME /srv/git
EXPOSE 8080
ENTRYPOINT ["dotnet", "FakeGitHub.dll"]
