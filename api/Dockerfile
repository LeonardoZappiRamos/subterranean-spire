# Build context = repo root (the API links game/Assets/Scripts/Shared/ScoreContracts.cs).
#   docker build -f api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY api/nuget.config api/
COPY api/SubterraneanSpire.Api/ api/SubterraneanSpire.Api/
COPY game/Assets/Scripts/Shared/ game/Assets/Scripts/Shared/
RUN dotnet publish api/SubterraneanSpire.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "SubterraneanSpire.Api.dll"]
