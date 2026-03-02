# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Copy solution and project files for layer caching
COPY src/AntigravityOnionNet.slnx .
COPY src/AntigravityOnionNet.Domain/AntigravityOnionNet.Domain.csproj AntigravityOnionNet.Domain/
COPY src/AntigravityOnionNet.Application/AntigravityOnionNet.Application.csproj AntigravityOnionNet.Application/
COPY src/AntigravityOnionNet.Infrastructure/AntigravityOnionNet.Infrastructure.csproj AntigravityOnionNet.Infrastructure/
COPY src/AntigravityOnionNet.API/AntigravityOnionNet.API.csproj AntigravityOnionNet.API/
COPY src/AntigravityOnionNet.Tests/AntigravityOnionNet.Tests.csproj AntigravityOnionNet.Tests/

RUN dotnet restore AntigravityOnionNet.slnx

# Copy source code
COPY src/ .

# Build
RUN dotnet publish AntigravityOnionNet.API/AntigravityOnionNet.API.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Create data directory for SQLite
RUN mkdir -p /app/data

COPY --from=build /app/publish .

# Set environment variables
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/antigravity.db"
ENV DatabaseSettings__ConnectionString="Data Source=/app/data/antigravity.db"

EXPOSE 8080

ENTRYPOINT ["dotnet", "AntigravityOnionNet.API.dll"]
