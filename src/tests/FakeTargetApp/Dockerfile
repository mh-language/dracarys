# Fake target application of the Dracarys tests (F03-E02, F03-E08), for the E2E stack.
#   docker build -f src/tests/FakeTargetApp/Dockerfile -t dracarys/fake-target-app src/tests
# FAKE_TARGET_APP_HOLD_MS sets the hold of persistent-timeout (default 60000).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY FakeTargetApp/FakeTargetApp.csproj FakeTargetApp/
RUN dotnet restore FakeTargetApp/FakeTargetApp.csproj
COPY FakeTargetApp/ FakeTargetApp/
RUN dotnet publish FakeTargetApp/FakeTargetApp.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "FakeTargetApp.dll"]
