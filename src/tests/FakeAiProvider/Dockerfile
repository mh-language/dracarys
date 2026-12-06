# Fake AI provider of the Dracarys tests (F03-E03, F03-E08), for the E2E stack.
#   docker build -f src/tests/FakeAiProvider/Dockerfile -t dracarys/fake-ai-provider src/tests
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY FakeAiProvider/FakeAiProvider.csproj FakeAiProvider/
RUN dotnet restore FakeAiProvider/FakeAiProvider.csproj
COPY FakeAiProvider/ FakeAiProvider/
RUN dotnet publish FakeAiProvider/FakeAiProvider.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "FakeAiProvider.dll"]
