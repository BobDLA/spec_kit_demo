# Research Document: Taskify Kanban Management System

**Date**: 2025-10-24
**Purpose**: Technology research and architectural decisions for .NET Aspire + Blazor Server + PostgreSQL implementation

## Technology Decisions

### .NET Aspire Orchestration (Updated for 8.0/8.1)

**Decision**: Use .NET Aspire 8.0 as the primary orchestration framework
**Specific Version**: .NET Aspire 8.0.0 (October 2024 release)
**Rationale**:
- Provides built-in service discovery, configuration management, and health monitoring
- Simplifies microservices development with automatic service composition
- Includes comprehensive observability with OpenTelemetry integration
- Excellent local development experience with automatic resource provisioning
- Seamless integration with Azure/AWS/GCP deployment targets

**Key Features in Aspire 8.0**:
- **Enhanced service orchestration** with simplified dependency management
- **Improved health checks** and dashboard experience
- **Better integration testing support** with XUnit template
- **Simplified container orchestration** with Docker Compose integration
- **OpenTelemetry improvements** for distributed tracing

**Latest Breaking Changes (Aspire 8.0)**:
- App Host configuration model simplified
- Resource references now use fluent API
- Dashboard URL format changed to `http://localhost:7321`
- Health check endpoints standardized

**Alternatives Considered**:
- Docker Compose: More manual configuration, less integrated monitoring
- Kubernetes: Overkill for this scale, higher complexity
- Manual service composition: More code to maintain, no built-in observability

### Blazor Server for Real-Time Collaboration (Updated for .NET 8)

**Decision**: Use Blazor Server 8.0 for real-time collaborative Kanban boards
**Specific Version**: ASP.NET Core 8.0 with Blazor Server
**Rationale**:
- **Real-time SignalR integration** perfect for collaborative Kanban updates
- **WebSockets as primary transport** for lowest latency and reliability
- **Smaller download size** and faster initial load compared to WebAssembly
- **Full .NET runtime access** for complex business logic on server
- **Easier debugging and development experience** with server-side debugging
- **Built-in state management** for real-time collaboration scenarios

**Best Practices for Real-Time Applications**:
- **WebSockets transport preferred** over Long Polling for better performance
- **Connection resiliency** implemented with automatic reconnection
- **State management** centralized on server for consistency
- **Message throttling** to prevent server overload with rapid updates
- **Circuit isolation** for security and resource management

**Performance Optimizations**:
- **Component pre-rendering** for faster initial page loads
- **ShouldRender() override** to prevent unnecessary re-renders
- **JS isolation** for heavy JavaScript operations
- **Connection pooling** for SignalR hub connections
- **Memory management** for large collaborative sessions

**Trade-offs**:
- Requires persistent SignalR connection (not suitable for offline scenarios)
- Higher server memory usage per user (~50-100MB per circuit)
- Not ideal for high-latency networks (>200ms)
- Scaling limitations require careful architecture planning

### PostgreSQL with Entity Framework Core 8.0 (Updated)

**Decision**: PostgreSQL 15+ with Entity Framework Core 8.0 and Npgsql 8.0
**Specific Versions**:
- PostgreSQL 15.4+ (latest stable)
- Entity Framework Core 8.0.11 (November 2024)
- Npgsql.EntityFrameworkCore.PostgreSQL 8.0.5

**Rationale**:
- **Robust ACID compliance** and transaction support for collaborative operations
- **Excellent JSONB support** for flexible task metadata storage
- **Strong .NET ecosystem support** with Npgsql provider
- **Open-source with no licensing costs**
- **Proven scalability** and performance characteristics

**Key Features to Leverage**:
- **JSONB columns** for task metadata storage with native EF Core support
- **Full-text search** for task and comment content with PostgreSQL tsvector
- **Row-level security** for multi-tenancy (future enhancement)
- **Generated columns** for computed task status and counts

**EF Core 8.0 JSONB Optimizations**:
- **Native JSONB mapping** without custom converters
- **Complex type tracking** for JSON properties
- **Efficient querying** with JSONB operators
- **Performance improvements** for JSON column updates
- **Lazy loading support** for JSON properties

**Breaking Changes in EF Core 8.0**:
- JSON column mapping simplified (no more ValueConverter needed)
- Complex type tracking behavior changed
- Npgsql provider requires minimum .NET 8.0
- Connection string validation improved

**Performance Patterns**:
- **Index on JSONB properties** using GIN indexes
- **Efficient queries** with native JSONB operators
- **Batch operations** for multiple updates
- **Connection pooling** optimized for PostgreSQL
- **Query splitting** for complex JSON operations

### SignalR for Real-time Updates (Updated for Aspire Integration)

**Decision**: SignalR hubs integrated with .NET Aspire for real-time collaboration
**Specific Version**: ASP.NET Core SignalR 8.0 with Aspire orchestration
**Rationale**:
- **Native integration with Blazor Server** for seamless real-time updates
- **Automatic connection management** and reconnection handling
- **Scalable with Azure SignalR Service** for production deployment
- **Multiple transport protocols** (WebSockets, Long Polling, Server-Sent Events)
- **Built-in authentication and authorization** with .NET Identity
- **Aspire integration** for service discovery and health monitoring

**Scaling Strategies in Aspire Context**:
- **Server farm scaling** with sticky sessions for connection affinity
- **Azure SignalR Service** for horizontal scaling beyond single server
- **Connection management** with Aspire health checks and monitoring
- **Message throttling** to prevent server overload during collaboration
- **Load balancing** with proper SignalR configuration

**Performance Considerations**:
- **Message payload optimization** for rapid drag-and-drop updates
- **Connection pooling** for multiple concurrent collaborations
- **Intelligent update batching** to reduce network overhead
- **Memory management** for large collaborative sessions
- **Monitoring integration** with Aspire OpenTelemetry

**Best Practices for Collaborative Apps**:
- **Group-based broadcasting** for project-specific updates
- **Connection resiliency** with automatic reconnection logic
- **Message ordering** for consistent state across clients
- **Conflict resolution** for concurrent updates
- **Audit logging** for compliance and debugging

**Integration with Aspire**:
- **Service registration** through Aspire dependency injection
- **Health checks** for SignalR hub availability
- **Configuration management** through Aspire app host
- **Monitoring integration** with built-in OpenTelemetry
- **Dashboard visibility** for connection metrics

### UI Framework: Radzen Blazor Components (Updated)

**Decision**: Use Radzen.Blazor v4.15+ for UI components with accessibility focus
**Specific Version**: Radzen.Blazor 4.15.6 (November 2024)
**Rationale**:
- **Comprehensive component library** with drag-and-drop support for Kanban boards
- **Built-in accessibility features** with WCAG 2.1 AA compliance
- **Professional styling** with consistent design language
- **Active development** and community support (latest release November 2024)
- **MIT license** with no commercial restrictions

**Accessibility Features (Latest Updates)**:
- **Screen reader support** with proper ARIA labels and live regions
- **Keyboard navigation** fully implemented across all components
- **High contrast mode** support for visual accessibility
- **Focus management** for logical tabbing order
- **Semantic HTML5** structure for better assistive technology

**Kanban-Specific Components**:
- **Drag-and-drop DataGrid** for task cards with custom drag templates
- **Splitter component** for resizable Kanban columns
- **Scheduler integration** for task deadlines and assignments
- **Notification components** for real-time updates
- **Dialog components** for task details and comments

**Recent Updates (2024)**:
- **Improved drag-and-drop** performance with HTML5 native APIs
- **Enhanced accessibility** with better ARIA support
- **New theme system** with Material Design 3 support
- **Better mobile responsiveness** for touch interactions
- **Improved performance** with virtualization for large datasets

**Alternatives Considered**:
- MudBlazor: Good alternative but Radzen has superior drag-and-drop
- Telerik UI: Commercial license required ($1,499+ per developer)
- Custom CSS/JS: Higher development effort and maintenance burden

### Testing Strategies for Aspire Applications (New)

**Decision**: Comprehensive testing approach with Aspire-specific patterns
**Framework Versions**: xUnit 2.6.5, ASP.NET Core testing framework, Playwright 1.45+

**Aspire Integration Testing**:
- **Aspire XUnit template** provides specialized testing infrastructure
- **Distributed application testing** across multiple services
- **Service orchestration testing** with real dependencies
- **Health check validation** for all orchestrated services
- **Configuration testing** with environment-specific settings

**Testing Architecture**:
```
tests/
├── Taskify.UnitTests/           # xUnit for pure logic
├── Taskify.IntegrationTests/    # API + Database tests
├── Taskify.AspireTests/         # Aspire orchestration tests
└── Taskify.EndToEndTests/       # Playwright browser automation
```

**Aspire-Specific Testing Patterns**:
- **DistributedApplicationFactory** for end-to-end service testing
- **Service endpoint discovery** testing with Aspire service registry
- **Resource dependency validation** for proper service orchestration
- **Configuration injection testing** with Aspire app settings
- **Health check integration** with custom Aspire health endpoints

**Testing Best Practices**:
- **Unit tests**: 80% coverage target for business logic
- **Integration tests**: 70% coverage for API endpoints and database operations
- **Contract tests**: All external interfaces and API contracts
- **Performance tests**: SignalR real-time performance benchmarks
- **E2E tests**: Critical user journeys with Playwright

**Aspire Testing Tools**:
- **Aspire.Testing SDK** for distributed application testing
- **Microsoft.Extensions.Hosting.Testing** for host testing
- **WebApplicationFactory** for API endpoint testing
- **InMemory database** for isolated database testing
- **Mock SignalR hubs** for real-time feature testing

### Additional Research Areas Identified

#### Performance Monitoring with OpenTelemetry
- **Aspire built-in monitoring** with automatic instrumentation
- **Custom metrics** for business KPIs (task completion rates, user engagement)
- **Distributed tracing** across microservices boundaries
- **Performance alerts** for SLA monitoring
- **Dashboard integration** with Aspire dashboard and external tools

#### Security Considerations for Collaborative Apps
- **SignalR authentication** with JWT tokens and role-based access
- **Real-time data validation** for concurrent user operations
- **Cross-site WebSocket hijacking (CSWSH)** prevention
- **Rate limiting** for real-time message flooding
- **Audit logging** for compliance and security monitoring

#### Deployment Strategies for Aspire Applications
- **Container orchestration** with Docker and Kubernetes
- **Azure deployment** with App Service and Azure Container Apps
- **CI/CD integration** with GitHub Actions and Azure DevOps
- **Environment-specific configurations** with Aspire configuration system
- **Blue-green deployment** strategies for zero downtime

## Architecture Patterns

### Repository Pattern with Unit of Work

**Decision**: Implement repository pattern with EF Core DbContext as Unit of Work
**Rationale**:
- Clean separation between business logic and data access
- Easier unit testing with mockable repositories
- Consistent transaction management across multiple operations
- Follows Domain-Driven Design principles

### CQRS with MediatR

**Decision**: Use Command Query Responsibility Segregation for API operations
**Rationale**:
- Clear separation between read and write operations
- Better scalability with optimized queries
- Easier to implement validation and authorization
- Supports eventual consistency for distributed scenarios

### Domain Events Pattern

**Decision**: Implement domain events for cross-cutting concerns
**Rationale**:
- Loose coupling between domain logic and side effects
- Better testability by isolating business rules
- Supports audit logging and notifications
- Enables future microservice decomposition

## Performance Considerations

### Database Optimization

- Use connection pooling with optimal pool size
- Implement proper indexing on frequently queried columns
- Consider database views for complex reporting queries
- Use read replicas for reporting if needed (future)

### SignalR Scaling

- Implement sticky sessions for web farm deployment
- Consider Azure SignalR Service for horizontal scaling
- Optimize message payload size
- Implement intelligent update throttling

### Blazor Server Optimization

- Implement component pre-rendering where possible
- Use JS isolation for heavy JavaScript operations
- Optimize component rendering with ShouldRender()
- Implement proper disposal for IDisposable components

## Security Considerations

### Authentication & Authorization

- Use ASP.NET Core Identity for user management (future)
- Implement role-based authorization (Product Manager vs Engineer)
- Use Anti-Forgery tokens for state-changing operations
- Validate all input models and API requests

### Data Protection

- Use parameterized queries to prevent SQL injection
- Sanitize user-generated content in comments
- Implement proper CORS policies
- Use HTTPS in production with proper certificates

## Testing Strategy

### Unit Testing (xUnit)

- Target 80% code coverage
- Focus on business logic and service classes
- Use Moq for mocking dependencies
- Test data validation and edge cases

### Integration Testing

- Test API endpoints with in-memory database
- Verify SignalR hub functionality
- Test database migrations and seed data
- Validate authentication and authorization

### End-to-End Testing (Playwright)

- Test critical user journeys from spec
- Verify drag-and-drop functionality
- Test real-time collaboration scenarios
- Cross-browser compatibility testing

## Development Workflow

### Local Development Setup

1. Docker Desktop for PostgreSQL container
2. .NET Aspire orchestration for local services
3. Hot reload enabled for rapid development
4. Integrated testing with coverage reporting

### CI/CD Pipeline

1. Automated builds on code changes
2. Unit and integration test execution
3. Code quality analysis (SonarQube)
4. Container image building and pushing
5. Automated deployment to staging/production

## Monitoring and Observability

### Application Monitoring

- Use .NET Aspire's built-in OpenTelemetry integration
- Implement custom metrics for business KPIs
- Set up structured logging with Serilog
- Configure health checks for all services

### Database Monitoring

- Track query performance and slow queries
- Monitor connection pool utilization
- Set up alerting for database errors
- Regular backup and restore testing

## Research Summary and Updated Recommendations (November 2024)

### Critical Version-Specific Findings

**.NET Aspire 8.0 (October 2024 Release)**
- **Dashboard URL**: Changed to `http://localhost:7321`
- **API Changes**: Simplified resource configuration with fluent API
- **Testing Integration**: Built-in XUnit template for distributed application testing
- **Health Checks**: Standardized health check endpoints across all services
- **OpenTelemetry**: Improved automatic instrumentation and dashboard integration

**Entity Framework Core 8.0 Breaking Changes**
- **JSONB Support**: Native mapping without ValueConverter required
- **Complex Types**: New tracking behavior for complex properties
- **Performance**: Significant improvements for JSON column operations
- **Npgsql 8.0**: Minimum .NET 8.0 requirement, improved connection handling

**Blazor Server 8.0 Optimizations**
- **SignalR Integration**: Enhanced WebSockets transport as default
- **Performance**: Improved circuit handling and memory management
- **Accessibility**: Better screen reader support and keyboard navigation
- **State Management**: Optimized for real-time collaboration scenarios

### Immediate Implementation Considerations

**High Priority (Must Address in Implementation)**
1. **Aspire Testing Strategy**: Utilize new XUnit template for distributed testing
2. **EF Core 8.0 JSONB**: Leverage native JSONB support for task metadata
3. **SignalR Scaling**: Plan for Azure SignalR Service integration
4. **Blazor Performance**: Implement proper circuit disposal and memory management

**Medium Priority (Consider During Development)**
1. **Accessibility Testing**: Validate WCAG 2.1 AA compliance with Radzen components
2. **Performance Monitoring**: Set up OpenTelemetry custom metrics for business KPIs
3. **Security Planning**: Implement proper SignalR authentication and rate limiting

**Low Priority (Future Enhancements)**
1. **Multi-tenancy**: Design for future row-level security implementation
2. **Advanced Features**: Plan for file attachments and external integrations
3. **Production Deployment**: Container orchestration and CI/CD pipeline setup

### Updated Technology Stack Summary

| Component | Version | Key Features | Breaking Changes |
|-----------|---------|---------------|------------------|
| .NET Aspire | 8.0.0 | Enhanced orchestration, XUnit testing, dashboard | API changes, new dashboard URL |
| ASP.NET Core | 8.0.11 | Improved performance, SignalR enhancements | Minimal breaking changes |
| EF Core | 8.0.11 | Native JSONB, complex type tracking | JSON mapping simplified |
| Npgsql | 8.0.5 | Optimized connections, .NET 8.0 requirement | .NET 8.0 minimum |
| Radzen.Blazor | 4.15.6 | Enhanced accessibility, drag-and-drop | No breaking changes |
| xUnit | 2.6.5 | Aspire testing template support | No breaking changes |

### Risks and Mitigations

**Technology Risks**
- **Aspire Rapid Evolution**: API changes in future releases
  - *Mitigation*: Pin to specific versions, monitor release notes
- **Blazor Server Scaling**: Memory usage per concurrent user
  - *Mitigation*: Implement proper circuit disposal, monitor memory usage
- **SignalR Performance**: Message flooding in collaborative scenarios
  - *Mitigation*: Implement message throttling and rate limiting

**Implementation Risks**
- **Learning Curve**: Aspire orchestration complexity
  - *Mitigation*: Start simple, leverage official templates and examples
- **Testing Complexity**: Distributed application testing challenges
  - *Mitigation*: Use Aspire XUnit template, focus on integration testing
- **Performance Requirements**: Meeting <100ms real-time update targets
  - *Mitigation*: Early performance testing, optimize SignalR message payloads

### Next Steps for Implementation

1. **Setup Development Environment**: Install .NET 8.0 SDK, Docker Desktop
2. **Create Aspire Solution**: Use Aspire AppHost template with proper version pinning
3. **Implement Core Entities**: Start with EF Core 8.0 and PostgreSQL JSONB features
4. **Build Real-Time Features**: Implement SignalR hubs with proper scaling considerations
5. **Add Blazor UI**: Use Radzen components with accessibility testing
6. **Implement Testing Strategy**: Use Aspire XUnit template for comprehensive testing

## Future Considerations

### Scalability

- **Microservice Decomposition**: Plan for future service splitting (authentication, notifications)
- **Read Replicas**: Consider PostgreSQL read replicas for reporting queries
- **Caching Strategy**: Implement Redis caching for frequently accessed data
- **Multi-tenant Architecture**: Design for future SaaS deployment scenarios

### Features

- **File Attachments**: Azure Blob Storage integration for task attachments
- **Advanced Search**: Elasticsearch integration for full-text search capabilities
- **Project Templates**: Configurable workflow templates for different project types
- **External Integrations**: GitHub, Slack, and Microsoft Teams integration

### Deployment

- **Container Orchestration**: Kubernetes deployment with Helm charts
- **Multi-region Deployment**: Azure multi-region setup for high availability
- **CI/CD Integration**: GitHub Actions with automated testing and deployment
- **Infrastructure as Code**: Bicep templates for Azure resource deployment
- **Monitoring Integration**: Azure Monitor and Application Insights integration