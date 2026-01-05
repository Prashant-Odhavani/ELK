# Advanced ELK Stack POC with .NET 9.0

This is a **production-ready** ELK Stack proof of concept with a .NET 9.0 Web API, implementing enterprise-grade logging, monitoring, and observability patterns.

## 🏗️ Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   .NET 9 API    │───▶│    Logstash     │───▶│ Elasticsearch   │◀───│     Kibana      │
│                 │    │                 │    │                 │    │                 │
│ • Structured    │    │ • ECS Transform │    │ • Security      │    │ • Dashboards    │
│   Logging       │    │ • Validation    │    │ • Index Mgmt    │    │ • Analytics     │
│ • Correlation   │    │ • Enrichment    │    │ • Performance   │    │ • Visualization │
│ • Tracing       │    │ • Error Handling│    │ • Monitoring    │    │                 │
└─────────────────┘    └─────────────────┘    └─────────────────┘    └─────────────────┘
```

## 🎯 Key Features

### .NET Application
- ✅ **.NET 9.0** - Latest framework
- ✅ **Clean Architecture** - Layered design
- ✅ **Structured Logging** - JSON with Serilog
- ✅ **ECS Compliance** - Elastic Common Schema
- ✅ **Correlation IDs** - Request tracking
- ✅ **OpenTelemetry** - Distributed tracing
- ✅ **Performance Monitoring** - Request metrics
- ✅ **Global Exception Handling** - Centralized error processing
- ✅ **Health Checks** - Application monitoring
- ✅ **Configuration Management** - Environment-based settings

### ELK Stack
- ✅ **Elasticsearch 8.11.4** - Security enabled
- ✅ **Logstash Pipeline** - Advanced log processing
- ✅ **Kibana** - Visualization and dashboards
- ✅ **ECS-Compliant Indexing** - Standardized data structure
- ✅ **Index Templates** - Automated mapping
- ✅ **Performance Tuning** - Production optimized
- ✅ **Error Handling** - Robust log processing

## 🚀 Quick Start

### Prerequisites
- **Docker & Docker Compose**
- **.NET 9.0 SDK** (for local development)
- **PowerShell** (for setup scripts)
- **8GB+ RAM** recommended

### 1. Clone and Setup
```powershell
git clone <repository-url>
cd ELK
```

### 2. Start ELK Stack
```powershell
# Start all services
docker compose up -d

# Start with log generator for testing
docker compose --profile testing up -d

# Check service health
docker compose ps
```

### 3. Verify Services
```powershell
# Elasticsearch
curl http://localhost:9200/_cluster/health

# Kibana
curl http://localhost:5601/api/status

# Logstash
curl http://localhost:9600/_node/stats

# API Health
curl http://localhost:8081/health
```

### 4. Generate Test Logs
```powershell
# Success endpoint
curl http://localhost:8081/api/sample/success

# Performance endpoint
curl http://localhost:8081/api/sample/performance

# Validation endpoint
curl -X POST http://localhost:8081/api/sample/validate `
  -H "Content-Type: application/json" `
  -d '{"name":"TestUser","age":25}'

# Error simulation
curl http://localhost:8081/api/sample/error
```

## 📊 Monitoring & Observability

### Service URLs
- **API**: http://localhost:8081
- **API Health**: http://localhost:8081/health
- **API Swagger**: http://localhost:8081/swagger (dev only)
- **Elasticsearch**: http://localhost:9200
- **Kibana**: http://localhost:5601
- **Logstash Monitoring**: http://localhost:9600

### Default Credentials
- **Elasticsearch**: `elastic` / `elastic123!`
- **Kibana**: `elastic` / `elastic123!`

## 🔍 Log Structure (ECS Compliant)

### Example Log Entry
```json
{
  "@timestamp": "2026-01-02T10:30:00.123Z",
  "log.level": "information",
  "message": "HTTP request completed in 150ms",
  "service": {
    "name": "elk-poc-api",
    "version": "1.0.0",
    "environment": "Production"
  },
  "trace": {
    "id": "a1b2c3d4-e5f6-7g8h-9i0j-k1l2m3n4o5p6"
  },
  "http": {
    "request": {
      "method": "GET"
    },
    "response": {
      "status_code": 200
    }
  },
  "url": {
    "path": "/api/sample/success",
    "full": "http://localhost:8081/api/sample/success"
  },
  "event": {
    "duration": 150000000,
    "kind": "event",
    "category": ["web"],
    "type": ["info"]
  },
  "client": {
    "ip": "172.20.0.1"
  },
  "ecs": {
    "version": "8.11"
  }
}
```

## 🛡️ Security Features

### Elasticsearch Security
- **Authentication**: Username/password
- **RBAC**: Role-based access control ready
- **Network Security**: Internal Docker network
- **Index Security**: Template-based permissions

### Application Security
- **Correlation IDs**: Request tracking
- **Input Validation**: Request sanitization
- **Error Handling**: Safe error responses
- **Configuration**: Environment-based secrets

## ⚡ Performance Features

### Application
- **Async/Await**: Non-blocking operations
- **Connection Pooling**: HTTP client reuse
- **Memory Management**: Proper disposal patterns
- **Request Buffering**: Efficient I/O

### ELK Stack
- **Bulk Processing**: Batch log ingestion
- **Index Optimization**: Daily rotation
- **Memory Tuning**: JVM optimization
- **Pipeline Workers**: Parallel processing

## 📁 Project Structure

```
ELK/
├── ElkPoc.Api/                   # .NET 9.0 Web API
│   ├── Configuration/            # Configuration models
│   ├── Controllers/              # API controllers
│   ├── Logging/                  # Custom enrichers
│   ├── Middleware/               # Request pipeline
│   ├── Dockerfile               # Container build
│   └── Program.cs               # Application entry
├── logstash/
│   ├── pipeline/
│   │   └── logstash.conf        # Log processing pipeline
│   └── config/
│       ├── logstash.yml         # Logstash settings
│       └── jvm.options          # JVM configuration
├── docker-compose.yml           # Service orchestration
└── README.md                    # This file
```

## 🔧 Configuration

### Environment Variables

#### .NET API
- `ASPNETCORE_ENVIRONMENT`: Development/Production
- `ServiceMetadata__Environment`: Service environment
- `Logging__LogstashUrl`: Logstash HTTP endpoint
- `Logging__MinimumLevel`: Log level threshold

#### Elasticsearch
- `ELASTIC_PASSWORD`: Authentication password
- `ES_JAVA_OPTS`: JVM memory settings

#### Logstash
- `LS_JAVA_OPTS`: JVM memory settings
- `PIPELINE_WORKERS`: Processing threads

## 🔍 Troubleshooting

### Common Issues

#### Services Not Starting
```powershell
# Check service logs
docker compose logs elasticsearch
docker compose logs logstash
docker compose logs kibana

# Check resource usage
docker stats
```

#### No Logs in Elasticsearch
```powershell
# Check Logstash pipeline
curl http://localhost:9600/_node/stats/pipelines

# Test direct log submission
curl -X POST http://localhost:8080 `
  -H "Content-Type: application/json" `
  -d '{"message":"test","@timestamp":"2026-01-02T10:30:00.000Z"}'

# Check Elasticsearch indices
curl http://localhost:9200/_cat/indices
```

#### Performance Issues
```powershell
# Monitor container resources
docker stats

# Check Elasticsearch health
curl http://localhost:9200/_cluster/health?pretty

# Check JVM heap usage
curl http://localhost:9200/_nodes/stats/jvm?pretty
```

### Health Check Commands
```powershell
# Full health check
./scripts/health-check.ps1

# Individual service checks
curl http://localhost:8081/health
curl http://localhost:9200/_cluster/health
curl http://localhost:5601/api/status
curl http://localhost:9600/_node/stats
```

## 📈 Production Considerations

### Scaling
- **Multiple Logstash instances** with load balancer
- **Elasticsearch cluster** with multiple nodes
- **Index management** with ILM policies
- **API horizontally scaled** with container orchestration

### Monitoring
- **Elasticsearch monitoring** with X-Pack
- **Application metrics** with OpenTelemetry
- **Infrastructure monitoring** with Prometheus
- **Alert management** with Elasticsearch Watcher

### Security Hardening
- **TLS encryption** for all communications
- **Service accounts** instead of superuser
- **Network policies** for container isolation
- **Secret management** with external systems

### Backup & Recovery
- **Elasticsearch snapshots** to S3/Azure Blob
- **Index lifecycle management** for retention
- **Application configuration** backup
- **Disaster recovery** procedures

## 🤝 Contributing

1. **Fork** the repository
2. **Create** a feature branch
3. **Follow** the logging patterns
4. **Add** comprehensive tests
5. **Submit** a pull request

## 📚 References

- [Elastic Common Schema (ECS)](https://www.elastic.co/guide/en/ecs/current/)
- [Serilog Best Practices](https://github.com/serilog/serilog/wiki)
- [.NET Logging Guidelines](https://docs.microsoft.com/en-us/dotnet/core/extensions/logging)
- [Docker Compose Documentation](https://docs.docker.com/compose/)
- [Elasticsearch Reference](https://www.elastic.co/guide/en/elasticsearch/reference/current/)

---

**Note**: This POC is designed for **enterprise adoption**. All patterns and configurations are production-ready and follow industry best practices.