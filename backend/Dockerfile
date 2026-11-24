# Stage 1: Build & Restore
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src

# Copia dei soli file di progetto per sfruttare la cache dei layer di Podman durante il restore
COPY ["src/BeautySalon.Api/BeautySalon.Api.csproj", "src/BeautySalon.Api/"]
COPY ["src/BeautySalon.Application/BeautySalon.Application.csproj", "src/BeautySalon.Application/"]
COPY ["src/BeautySalon.Domain/BeautySalon.Domain.csproj", "src/BeautySalon.Domain/"]
COPY ["src/BeautySalon.Infrastructure/BeautySalon.Infrastructure.csproj", "src/BeautySalon.Infrastructure/"]

RUN dotnet restore "src/BeautySalon.Api/BeautySalon.Api.csproj"

# Copia del codice sorgente completo e compilazione Release
COPY . .
WORKDIR "/src/src/BeautySalon.Api"
RUN dotnet publish "BeautySalon.Api.csproj" -c Release -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Stage 2: Runtime Rootless
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS final
WORKDIR /app

# Creazione utente non-root per sicurezza in ambiente container
RUN addgroup -S appgroup && adduser -S appuser -G appgroup
USER appuser

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_EnableDiagnostics=0

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BeautySalon.Api.dll"]