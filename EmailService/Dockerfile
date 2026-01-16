# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy shared library
COPY ["ElkPoc.Shared/ElkPoc.Shared.csproj", "ElkPoc.Shared/"]

# Copy service project
COPY ["EmailService/EmailService.csproj", "EmailService/"]
RUN dotnet restore "EmailService/EmailService.csproj"

# Copy source code
COPY ElkPoc.Shared/ ElkPoc.Shared/
COPY EmailService/ EmailService/

# Build the application
WORKDIR /src/EmailService
RUN dotnet build "EmailService.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "EmailService.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Create non-root user
RUN groupadd -r emailservice && useradd -r -g emailservice emailservice

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published application
COPY --from=publish /app/publish .

# Set ownership
RUN chown -R emailservice:emailservice /app
USER emailservice

# Expose port
EXPOSE 8082

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
    CMD curl -f http://localhost:8082/health || exit 1

ENTRYPOINT ["dotnet", "EmailService.dll"]
