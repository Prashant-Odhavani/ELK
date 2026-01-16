# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy shared library
COPY ["ElkPoc.Shared/ElkPoc.Shared.csproj", "ElkPoc.Shared/"]

# Copy service project
COPY ["UserDataService/UserDataService.csproj", "UserDataService/"]
RUN dotnet restore "UserDataService/UserDataService.csproj"

# Copy source code
COPY ElkPoc.Shared/ ElkPoc.Shared/
COPY UserDataService/ UserDataService/

# Build the application
WORKDIR /src/UserDataService
RUN dotnet build "UserDataService.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "UserDataService.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Create directory for log files
RUN mkdir -p /logs

# Create non-root user
RUN groupadd -r userdataservice && useradd -r -g userdataservice userdataservice

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published application
COPY --from=publish /app/publish .

# Set ownership
RUN chown -R userdataservice:userdataservice /app /logs
USER userdataservice

# Expose port
EXPOSE 8085

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
    CMD curl -f http://localhost:8085/health || exit 1

ENTRYPOINT ["dotnet", "UserDataService.dll"]
