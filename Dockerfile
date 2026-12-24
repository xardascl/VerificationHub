FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/VerificationHub.Api/VerificationHub.Api.csproj src/VerificationHub.Api/
RUN dotnet restore src/VerificationHub.Api/VerificationHub.Api.csproj

COPY src/VerificationHub.Api/ src/VerificationHub.Api/
RUN dotnet publish src/VerificationHub.Api/VerificationHub.Api.csproj -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "VerificationHub.Api.dll"]
