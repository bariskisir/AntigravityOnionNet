# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Copy solution and project files for layer caching
COPY src/OnionNet.slnx .
COPY src/OnionNet.Domain/OnionNet.Domain.csproj OnionNet.Domain/
COPY src/OnionNet.Application/OnionNet.Application.csproj OnionNet.Application/
COPY src/OnionNet.Infrastructure/OnionNet.Infrastructure.csproj OnionNet.Infrastructure/
COPY src/OnionNet.API/OnionNet.API.csproj OnionNet.API/
COPY src/OnionNet.Tests/OnionNet.Tests.csproj OnionNet.Tests/

RUN dotnet restore OnionNet.slnx

# Copy source code
COPY src/ .

# Build
RUN dotnet publish OnionNet.API/OnionNet.API.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Create data directory for SQLite
RUN mkdir -p /app/data

COPY --from=build /app/publish .

# Set environment variables
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/onionnet.db"
ENV DatabaseSettings__ConnectionString="Data Source=/app/data/onionnet.db"

EXPOSE 8080

ENTRYPOINT ["dotnet", "OnionNet.API.dll"]
