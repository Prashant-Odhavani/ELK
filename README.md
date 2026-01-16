# ELK Stack Centralized Logging - Microservices Architecture

This project demonstrates **centralized logging with ELK Stack** across multiple .NET 9.0 microservices, showcasing different log shipping methods: **direct Elasticsearch**, **Logstash HTTP**, and **Filebeat** file collection.

## 🏗️ Architecture

```
┌──────────────────┐    ┌──────────────────┐    ┌──────────────────┐
│  EmailService    │───▶│  Elasticsearch   │◀───│     Kibana       │
│  (Port 8082)     │    │  (Port 9200)     │    │  (Port 5601)     │
│                  │    │                  │    │                  │
│  Direct ES Sink  │    │  • Security      │    │  • Dashboards    │
└──────────────────┘    │  • Index Mgmt    │    │  • Analytics     │
                        │  • ECS Mapping   │    │  • Visualization │
┌──────────────────┐    └──────────────────┘    └──────────────────┘
│ PaymentService   │           ▲
│  (Port 8083)     │           │
└──────────────────┘           │
         │                     │
         ▼                     │
┌──────────────────┐           │
│    Logstash      │───────────┘
│  (Port 8080)     │
│                  │
│  HTTP Input      │
└──────────────────┘
         ▲
         │
┌──────────────────┐
│  OrderService    │
│  (Port 8084)     │
└──────────────────┘

┌──────────────────┐    ┌──────────────────┐
│ UserDataService  │───▶│    Filebeat      │───┐
│  (Port 8085)     │    │                  │   │
│                  │    │  File Collector  │   │
│  File Sink       │    └──────────────────┘   │
│  (/logs/*.log)   │                           │
└──────────────────┘                           │
                                               ▼
                                    ┌──────────────────┐
                                    │  Elasticsearch   │
                                    └──────────────────┘
```

## 🎯 Microservices Overview

| Service | Port | Logging Method | Description |
|---------|------|----------------|-------------|
| **EmailService** | 8082 | Direct Elasticsearch | Sends logs directly to Elasticsearch using Serilog.Sinks.Elasticsearch |
| **PaymentService** | 8083 | Logstash HTTP | Sends logs to Logstash via HTTP sink for processing |
| **OrderService** | 8084 | Logstash HTTP | Sends logs to Logstash via HTTP sink for processing |
| **UserDataService** | 8085 | Filebeat | Writes JSON logs to files, collected by Filebeat |

### Shared Components
- **ElkPoc.Shared** - Common library containing:
  - Middleware (CorrelationId, GlobalException, RequestResponseLogging)
  - Enrichers (ServiceMetadata, TraceContext)
  - Configuration (LoggingConfiguration, ServiceMetadata)

## 🚀 Quick Start

### Prerequisites
### 1. Start All Services with Docker Compose
```powershell
# Build and start all services
docker-compose up -d --build

# Check service health
docker-compose ps

# View logs
docker-compose logs -f
```

### 2. Verify Services
```powershell
# Elasticsearch
curl http://localhost:9200/_cluster/health -u elastic:elastic123!

# Kibana
Start-Process "http://localhost:5601"

# Logstash
curl http://localhost:9600/_node/stats

# Microservices Health Checks
curl http://localhost:8082/health  # EmailService
curl http://localhost:8083/health  # PaymentService
curl http://localhost:8084/health  # OrderService
curl http://localhost:8085/health  # UserDataService
```

### 3. Generate Test Logs

Use the `API-Tests.http` file with VS Code REST Client extension, or use curl:

#### EmailService
```powershell
curl -X POST http://localhost:8082/api/email/send `
  -H "Content-Type: application/json" `
  -d '{"to":"customer@example.com","subject":"Test","body":"Hello"}'
```

#### PaymentService
```powershell
curl -X POST http://localhost:8083/api/payment/process `
  -H "Content-Type: application/json" `
  -d '{"amount":99.99,"currency":"USD","method":"credit_card"}'
```

#### OrderService
```powershell
curl -X POST http://localhost:8084/api/order `
  -H "Content-Type: application/json" `
  -d '{\"customerId\":\"cust-123\",\"items\":[{\"productId\":\"prod-1\",\"quantity\":2,\"price\":29.99}],\"totalAmount\":59.98}'
```

#### UserDataService
```powershell
curl -X POST http://localhost:8085/api/user `
  -H "Content-Type: application/json" `
  -d '{\"username\":\"johndoe\",\"email\":\"john@example.com\",\"firstName\":\"John\",\"lastName\":\"Doe\"}'
```

### 4. Access Kibana and View Logs

1. Open http://localhost:5601
2. Login with `elastic` / `elastic123!`
3. Navigate to **Discover** → Create index pattern `dotnet-logs-*`
4. View logs from all services with different logging methods
5. Filter by `service.name` to see individual service logs

## 📊 Monitoring & Observability

### Service URLs
| Service | URL | Description |
|---------|-----|-------------|
| **EmailService** | http://localhost:8082 | Email operations (Direct ES) |
| **PaymentService** | http://localhost:8083 | Payment processing (Logstash) |
| **OrderService** | http://localhost:8084 | Order management (Logstash) |
| **UserDataService** | http://localhost:8085 | User CRUD (Filebeat) |
| **Elasticsearch** | http://localhost:9200 | Search & Analytics |
| **Kibana** | http://localhost:5601 | Visualization Dashboard |
| **Logstash** | http://localhost:9600 | Pipeline Monitoring |

### Default Credentials
- **Elasticsearch**: `elastic` / `elastic123!`
- **Kibana**: `elastic` / `elastic123!`

## 🎓 Learning Objectives Demonstrated

### 1. **Multiple Log Shipping Methods**
- ✅ Direct Elasticsearch sink (EmailService)
- ✅ Logstash HTTP sink (PaymentService, OrderService)
- ✅ Filebeat file collection (UserDataService)

### 2. **Centralized Logging Best Practices**
- ✅ Structured JSON logging
- ✅ ECS (Elastic Common Schema) compliance
- ✅ Correlation ID tracking across services
- ✅ Service metadata enrichment
- ✅ Performance metrics logging

### 3. **Microservices Patterns**
- ✅ Shared library for common components
- ✅ Service-specific configuration
- ✅ Containerized deployment
- ✅ Health checks and monitoring
- ✅ Independent scaling

## 🔍 Log Examples from Each Service

### EmailService (Direct ES)
```json
{
  "@timestamp": "2026-01-09T10:30:00.123Z",
  "log.level": "information",
  "message": "Email sent successfully",
  "service.name": "email-service",
  "service.version": "1.0.0",
  "business.operation": "send_email",
  "business.outcome": "success",
  "email.id": "abc-123",
  "email.recipient": "customer@example.com"
}
```

### PaymentService (via Logstash)
```json
{
  "@timestamp": "2026-01-09T10:31:00.456Z",
  "log.level": "information",
  "message": "Payment processed successfully",
  "service.name": "payment-service",
  "business.operation": "process_payment",
  "payment.id": "pay-456",
  "payment.amount": 99.99,
  "payment.currency": "USD"
}
```

### UserDataService (via Filebeat)
```json
{
  "@timestamp": "2026-01-09T10:32:00.789Z",
  "log.level": "information",
  "message": "User created successfully",
  "service.name": "userdata-service",
  "business.operation": "create_user",
  "user.id": "usr-789",
  "user.email": "john@example.com",
  "log.source": "filebeat"
}
```

## 📁 Project Structure

```
ELK/
├── ElkPoc.Shared/               # Shared logging library
│   ├── Configuration/           # Shared configuration models
│   ├── Logging/                 # Custom enrichers
│   └── Middleware/              # Common middleware
├── EmailService/                # Email microservice (Direct ES)
│   ├── Controllers/             # Email API endpoints
│   ├── Dockerfile              # Container build
│   └── appsettings.json        # Service configuration
├── PaymentService/              # Payment microservice (Logstash)
│   ├── Controllers/             # Payment API endpoints
│   ├── Dockerfile              
│   └── appsettings.json        
├── OrderService/                # Order microservice (Logstash)
│   ├── Controllers/             # Order API endpoints
│   ├── Dockerfile              
│   └── appsettings.json        
├── UserDataService/             # User data microservice (Filebeat)
│   ├── Controllers/             # User CRUD endpoints
│   ├── Dockerfile              
│   └── appsettings.json        
├── logstash/
│   ├── pipeline/
│   │   └── logstash.conf        # ECS transformation pipeline
│   └── config/
│       ├── logstash.yml         # Logstash settings
│       └── jvm.options          # JVM configuration
├── filebeat/
│   └── filebeat.yml             # Filebeat configuration
├── docker-compose.yml           # All services orchestration
├── API-Tests.http               # API test examples
└── README.md                    # This file
```

## 🔧 Configuration Details

### EmailService - Direct Elasticsearch Sink
```json
{
  "Logging": {
    "ElasticsearchUrl": "http://elasticsearch:9200",
    "ElasticsearchUsername": "elastic",
    "ElasticsearchPassword": "elastic123!"
  },
  "ServiceMetadata": {
    "Name": "email-service"
  }
}
```

### PaymentService/OrderService - Logstash HTTP Sink
```json
{
  "Logging": {
    "LogstashUrl": "http://logstash:8080"
  },
  "ServiceMetadata": {
    "Name": "payment-service"
  }
}
```

### UserDataService - File Sink for Filebeat
```json
{
  "Logging": {
    "LogFilePath": "/logs"
  },
  "ServiceMetadata": {
    "Name": "userdata-service"
  }
}
```

## 🔍 Troubleshooting

### View Service Logs
```powershell
docker-compose logs -f email-service
docker-compose logs -f payment-service
docker-compose logs -f order-service
docker-compose logs -f userdata-service
docker-compose logs -f filebeat
```

### Check Elasticsearch Indices
```powershell
curl http://localhost:9200/_cat/indices?v -u elastic:elastic123!
```

### Verify Filebeat Collection
```powershell
# Check if logs are being written
docker exec userdata-service ls -la /logs

# Check Filebeat status
docker-compose logs filebeat
```

### Test Direct Logstash Connection
```powershell
curl -X POST http://localhost:8080 `
  -H "Content-Type: application/json" `
  -d '{"@timestamp":"2026-01-09T10:00:00.000Z","message":"test log"}'
```

## 🚀 Next Steps

1. **Create Kibana Dashboards**: Visualize logs from all services
2. **Set up Alerts**: Configure alerts for errors and performance issues
3. **Add More Services**: Extend the microservices architecture
4. **Implement Service-to-Service Calls**: Demonstrate correlation ID propagation
5. **Add Metrics**: Integrate Prometheus/Grafana for metrics

## 📚 Key Concepts Demonstrated

### Centralized Logging
- All services send logs to a central ELK stack
- Unified search and analysis across services
- Different log shipping methods for different requirements

### ECS (Elastic Common Schema)
- Standardized field naming across all services
- Consistent log structure for better querying
- Logstash pipeline transforms logs to ECS format

### Correlation IDs
- Track requests across service boundaries
- Implemented in shared middleware
- Propagated through all log entries

### Service Metadata
- Each service identified by unique `service.name`
- Version tracking for all services
- Environment-based configuration

---

**Built with ❤️ for demonstrating enterprise-grade centralized logging in microservices architecture**