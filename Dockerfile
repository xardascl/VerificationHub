FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/VerificationHub.Host/VerificationHub.Host.csproj src/VerificationHub.Host/
COPY src/VerificationHub.Common.Abstractions/VerificationHub.Common.Abstractions.csproj src/VerificationHub.Common.Abstractions/
COPY src/VerificationHub.Api/VerificationHub.Api.csproj src/VerificationHub.Api/
COPY src/VerificationHub.BusinessLogic/VerificationHub.BusinessLogic.csproj src/VerificationHub.BusinessLogic/
COPY src/VerificationHub.BusinessLogic.Abstractions/VerificationHub.BusinessLogic.Abstractions.csproj src/VerificationHub.BusinessLogic.Abstractions/
COPY src/VerificationHub.Persistence.Abstractions/VerificationHub.Persistence.Abstractions.csproj src/VerificationHub.Persistence.Abstractions/
COPY src/VerificationHub.Persistence/VerificationHub.Persistence.csproj src/VerificationHub.Persistence/
COPY src/VerificationHub.Persistence.Migrations/VerificationHub.Persistence.Migrations.csproj src/VerificationHub.Persistence.Migrations/
RUN dotnet restore src/VerificationHub.Host/VerificationHub.Host.csproj

COPY src/ src/
RUN dotnet publish src/VerificationHub.Host/VerificationHub.Host.csproj -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends tesseract-ocr tesseract-ocr-rus tesseract-ocr-eng \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "VerificationHub.Host.dll"]
