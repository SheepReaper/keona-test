# ParkingShenanigans API

A parking pricing calculation API built with .NET Aspire and MongoDB. This project demonstrates advanced pricing models with time-based windows, grace periods, and robust validation.

## Prerequisites

- **.NET 10.0 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Docker Desktop** - [Download here](https://www.docker.com/products/docker-desktop)
  - **Required**: Docker must be running for MongoDB and Aspire orchestration
- **.NET Aspire CLI** (optional) - Install with `dotnet workload install aspire`

## Running the Application

### Option 1: Aspire CLI (if installed)
```bash
aspire run
```

### Option 2: Dotnet CLI
```bash
dotnet run --project src/ParkingShenanigans.AppHost
```
- Opens Aspire Dashboard at `https://parkingshenanigans.dev.localhost:17217/`
- Provides monitoring, logs, and service management
- Automatically starts MongoDB container and API service

## Testing

Run the comprehensive test suite to validate all requirements:

```bash
dotnet test
```

The test suite includes:
- ✅ Single-day pricing calculations
- ✅ Multi-day complex scenarios
- ✅ Grace period validation
- ✅ Overlapping window detection
- ✅ Integration testing with MongoDB

## API Documentation

When running in development mode, the API documentation is available at:
- **Scalar UI**: `https://apiservice-parkingshenanigans.dev.localhost:7377/scalar/`

## Application Capabilities

### 🎯 Core Features

#### Parking Price Calculation
- **Complex Time-Based Pricing**: Support for multiple pricing windows per parking lot
- **Multi-Day Sessions**: Handle parking sessions spanning several days
- **Grace Period Support**: Configurable free parking periods (e.g., first 30 minutes free)
- **Default Rate Fallback**: Pricing outside special windows uses default hourly rate

#### Pricing Models
- **All-or-Nothing Grace**: If parking duration ≤ grace period → FREE, if > grace period → pay for entire duration
- **Non-Overlapping Windows**: Pricing windows can be adjacent but cannot overlap
- **UTC Date Handling**: All timestamps stored and calculated in UTC
- **Precise Calculations**: Hour-based pricing with proper fractional time handling

### 🛠️ Technical Capabilities

#### REST API Endpoints
- `GET /` - Health check endpoint
- `POST /pricing` - Calculate parking price from request parameters
- `GET /parking-info/{id}` - Retrieve parking lot configuration
- `POST /parking-info` - Create new parking lot configuration
- `PUT /parking-info` - Update existing parking lot configuration

#### Data Validation
- **Request Validation**: `PricingRequest` validates StartTime < EndTime
- **Parking Info Validation**: Automatic detection and rejection of overlapping pricing windows
- **Comprehensive Error Messages**: Detailed validation feedback for API consumers
- **Model-Level Validation**: Uses `IValidatableObject` for business rule enforcement

#### Database Operations
- **MongoDB Integration**: Document-based storage with .NET driver
- **Upsert Operations**: Create or update parking configurations seamlessly
- **Connection Pooling**: Optimized database connections via Aspire

### 🏗️ Architecture & Infrastructure

#### .NET Aspire Integration
- **Service Discovery**: Automatic service registration and discovery
- **Distributed Tracing**: Built-in telemetry and diagnostics
- **Health Checks**: Comprehensive application health monitoring
- **Configuration Management**: Environment-aware settings

#### Testing Framework
- **xUnit Integration**: Modern testing framework with Aspire test host
- **Fixture Pattern**: Hierarchical test fixtures (Assembly → Collection → Test)
- **Automatic Cleanup**: Interface-based cleanup with `ICleanupCollection`
- **Integration Testing**: Full end-to-end API testing with real MongoDB

#### Development Features
- **OpenAPI Documentation**: Auto-generated API documentation
- **Scalar API Explorer**: Interactive API testing interface
- **Structured Logging**: Comprehensive application logging

### 📊 Example Pricing Scenarios

#### Simple Scenario
```json
{
  "PricingInfoId": "LOT001",
  "StartTime": "2026-01-05T07:00:00Z",
  "EndTime": "2026-01-05T20:00:00Z"
}
```

#### Complex Multi-Day Scenario
- **Day 1**: Morning rush (8-10 AM @ $20/hr) + Evening rush (5-7 PM @ $15/hr)
- **Day 2**: Standard pricing ($10/hr)
- **Day 3**: Event pricing (9 AM-6 PM @ $25/hr)
- **Day 4**: Weekend discount (12-8 PM @ $8/hr)

#### Grace Period Examples
- **20 minutes**: FREE (within 30-minute grace)
- **45 minutes**: $7.50 (exceeds grace → full duration charged)

## MongoDB Setup (Manual)

If not using Aspire orchestration:

```bash
docker run --name parking-mongo -p 27017:27017 -d mongo:latest
```

## Project Structure

```
├── src/
│   ├── ParkingShenanigans.AppHost/          # Aspire orchestration
│   ├── ParkingShenanigans.ApiService/       # Main API service
│   └── ParkingShenanigans.ServiceDefaults/  # Shared configuration
├── test/
│   └── ParkingShenanigans.Tests/            # Integration tests
└── ParkingShenanigans.sln                   # Solution file
```

## Technology Stack

- **.NET 10.0**: Latest framework with C# 12 features
- **.NET Aspire**: Cloud-native application platform
- **MongoDB**: Document database with .NET driver
- **xUnit**: Testing framework with Aspire integration
- **OpenAPI**: API documentation and specification
- **Docker**: Containerization and development dependencies

---

*This project demonstrates .NET development patterns, comprehensive testing strategies, and production-ready API design principles.*
