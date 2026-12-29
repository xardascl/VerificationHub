FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/VerificationHub.Api/VerificationHub.Api.csproj src/VerificationHub.Api/
COPY src/VerificationHub.BusinessLogic/VerificationHub.BusinessLogic.csproj src/VerificationHub.BusinessLogic/
COPY src/VerificationHub.Kyc/VerificationHub.Kyc.csproj src/VerificationHub.Kyc/
COPY src/VerificationHub.Persistence/VerificationHub.Persistence.csproj src/VerificationHub.Persistence/
COPY src/VerificationHub.Migrations/VerificationHub.Migrations.csproj src/VerificationHub.Migrations/
RUN dotnet restore src/VerificationHub.Api/VerificationHub.Api.csproj

COPY src/ src/
RUN dotnet publish src/VerificationHub.Api/VerificationHub.Api.csproj -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "VerificationHub.Api.dll"]
