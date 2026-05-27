FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY *.slnx .
COPY src/WalletApp.API/*.csproj ./src/WalletApp.API/
COPY tests/WalletApp.Tests/*.csproj ./tests/WalletApp.Tests/
RUN dotnet restore

COPY src/WalletApp.API/ ./src/WalletApp.API/
RUN dotnet publish src/WalletApp.API -c Release -o /publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/* \
    && adduser --disabled-password --gecos "" appuser && chown -R appuser /app
COPY --from=build /publish .
USER appuser

EXPOSE 8080
ENTRYPOINT ["dotnet", "WalletApp.API.dll"]
