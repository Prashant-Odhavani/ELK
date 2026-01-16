# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy shared library
COPY ["ElkPoc.Shared/ElkPoc.Shared.csproj", "ElkPoc.Shared/"]

# Copy service project
COPY ["PaymentService/PaymentService.csproj", "PaymentService/"]
RUN dotnet restore "PaymentService/PaymentService.csproj"

# Copy source code
COPY ElkPoc.Shared/ ElkPoc.Shared/
COPY PaymentService/ PaymentService/

# Build the application
WORKDIR /src/PaymentService
RUN dotnet build "PaymentService.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "PaymentService.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Create non-root user
RUN groupadd -r paymentservice && useradd -r -g paymentservice paymentservice

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published application
COPY --from=publish /app/publish .

# Set ownership
RUN chown -R paymentservice:paymentservice /app
USER paymentservice

# Expose port
EXPOSE 8083

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
    CMD curl -f http://localhost:8083/health || exit 1

ENTRYPOINT ["dotnet", "PaymentService.dll"]
