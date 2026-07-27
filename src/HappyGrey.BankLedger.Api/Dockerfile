FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Build.props", "Directory.Packages.props", "HappyGrey.BankLedger.slnx", "./"]
COPY ["src/HappyGrey.BankLedger.Domain/HappyGrey.BankLedger.Domain.csproj", "src/HappyGrey.BankLedger.Domain/"]
COPY ["src/HappyGrey.BankLedger.Application/HappyGrey.BankLedger.Application.csproj", "src/HappyGrey.BankLedger.Application/"]
COPY ["src/HappyGrey.BankLedger.Infrastructure/HappyGrey.BankLedger.Infrastructure.csproj", "src/HappyGrey.BankLedger.Infrastructure/"]
COPY ["src/HappyGrey.BankLedger.Api/HappyGrey.BankLedger.Api.csproj", "src/HappyGrey.BankLedger.Api/"]
RUN dotnet restore "src/HappyGrey.BankLedger.Api/HappyGrey.BankLedger.Api.csproj"
COPY . .
WORKDIR "/src/src/HappyGrey.BankLedger.Api"
RUN dotnet build "./HappyGrey.BankLedger.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./HappyGrey.BankLedger.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HappyGrey.BankLedger.Api.dll"]
