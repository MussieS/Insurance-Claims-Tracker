# Insurance Claims Tracker

A small ASP.NET Core microservices project for registering customers, issuing insurance policies, and processing claims. Each service owns its SQLite database; Policy Service calls Customer Service to verify customers, and Claims Service calls Policy Service to verify coverage.

## Architecture

```mermaid
flowchart LR
    Client --> CustomerService[Customer Service]
    Client --> PolicyService[Policy Service]
    Client --> ClaimsService[Claims Service]
    PolicyService -->|verify customer over HTTP| CustomerService
    ClaimsService -->|retrieve policy over HTTP| PolicyService
    CustomerService --> CustomerDb[(customer.db)]
    PolicyService --> PolicyDb[(policy.db)]
    ClaimsService --> ClaimsDb[(claims.db)]
```

In Docker Compose, each database is stored in its own named volume. Local runs use the database files beside their respective services.

## Technologies

- C# and .NET 10 / ASP.NET Core Web API
- Entity Framework Core with SQLite
- `HttpClient` for service-to-service requests
- Swagger / OpenAPI with Swashbuckle
- Docker and Docker Compose

## Services

| Service | Responsibility | Default local port | Database |
| --- | --- | ---: | --- |
| Customer Service | Create, retrieve, update, and delete customers | 8081 | `CustomerService/customer.db` |
| Policy Service | Manage policies and verify customers with Customer Service | 8082 | `PolicyService/policy.db` |
| Claims Service | Submit, retrieve, approve, and reject claims; verify policies and calculate payments | 8083 | `ClaimsService/claims.db` |

## Project structure

```text
.
├── CustomerService/
│   ├── Controllers/CustomersController.cs
│   ├── Data/CustomerDbContext.cs
│   ├── Models/Customer.cs
│   ├── Properties/launchSettings.json
│   ├── Program.cs
│   ├── appsettings.Development.json
│   ├── appsettings.json
│   ├── Dockerfile
│   └── CustomerService.csproj
├── PolicyService/
│   ├── Controllers/PoliciesController.cs
│   ├── Data/PolicyDbContext.cs
│   ├── Models/Policy.cs
│   ├── Properties/launchSettings.json
│   ├── PolicyService.http
│   ├── Program.cs
│   ├── appsettings.Development.json
│   ├── appsettings.json
│   ├── Dockerfile
│   └── PolicyService.csproj
├── ClaimsService/
│   ├── Controllers/ClaimsController.cs
│   ├── Data/ClaimsDbContext.cs
│   ├── Models/
│   ├── Properties/launchSettings.json
│   ├── ClaimsService.http
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Dockerfile
│   └── ClaimsService.csproj
├── docker-compose.yml
├── .dockerignore
├── .gitignore
├── InsuranceClaimsTracker.sln
└── README.md
```

SQLite files and generated `bin/` and `obj/` outputs are local runtime/build files and are excluded by `.gitignore` and `.dockerignore`.

## API endpoints

All routes are prefixed with `/api`.

| Service | Method | Route | Description |
| --- | --- | --- | --- |
| Customers | GET | `/customers` | List customers |
| Customers | GET | `/customers/{id}` | Retrieve a customer |
| Customers | POST | `/customers` | Register a customer |
| Customers | PUT | `/customers/{id}` | Update a customer |
| Customers | DELETE | `/customers/{id}` | Delete a customer |
| Policies | GET | `/policies` | List policies |
| Policies | GET | `/policies/{id}` | Retrieve a policy |
| Policies | POST | `/policies` | Create a policy after verifying its customer |
| Policies | PUT | `/policies/{id}` | Update a policy after verifying its customer |
| Policies | DELETE | `/policies/{id}` | Delete a policy |
| Claims | GET | `/claims` | List claims |
| Claims | GET | `/claims/{id}` | Retrieve a claim |
| Claims | POST | `/claims` | Submit a claim |
| Claims | POST | `/claims/{id}/approve` | Approve a pending claim |
| Claims | POST | `/claims/{id}/reject` | Reject a pending claim |

Customer fields are `firstName`, `lastName`, `email`, and `phoneNumber`. Policy fields include `customerId`, `policyType`, `premium`, `deductible`, `coverageLimit`, `startDate`, and `endDate`. Dates use `YYYY-MM-DD`.

Claim submission accepts only `policyId`, `lossDate`, and `lossAmount`. The service verifies the policy and coverage period, then sets the claim status to `Pending` and calculates the payment. Clients cannot set the payment or initial status.

Common error responses include `400 Bad Request` for invalid input or unknown related customer/policy IDs, `404 Not Found` for missing resources, `409 Conflict` for processing a claim more than once, and `503 Service Unavailable` when a required service cannot be reached.

## Claim payment

The server calculates the payment using:

```text
min(max(LossAmount - Deductible, 0), CoverageLimit)
```

For a deductible of 100 and a coverage limit of 500:

| Loss amount | Payment |
| ---: | ---: |
| 50 | 0 |
| 400 | 300 |
| 1,200 | 500 |

All monetary values use `decimal`.

## Run locally

Install the .NET 10 SDK. From the solution directory, run each command in a separate terminal:

```bash
dotnet run --project CustomerService/CustomerService.csproj
dotnet run --project PolicyService/PolicyService.csproj
dotnet run --project ClaimsService/ClaimsService.csproj
```

The launch profiles use ports 8081, 8082, and 8083. The Policy and Claims local settings use `localhost` service URLs. Each service creates its SQLite database in its own directory.

## Run with Docker Compose

Install and start Docker Desktop, then run from the solution directory:

```bash
docker compose up --build -d
docker compose ps
```

Compose exposes the services on host ports 8081, 8082, and 8083. It overrides the service URLs with Docker DNS names and stores the databases in separate `customer-data`, `policy-data`, and `claims-data` named volumes.

Stop the containers while keeping the databases:

```bash
docker compose down
```

Avoid `docker compose down -v` if you want to keep the named-volume data.

## Test through Swagger

In Development mode, open:

- Customer Service: <http://localhost:8081/swagger>
- Policy Service: <http://localhost:8082/swagger>
- Claims Service: <http://localhost:8083/swagger>

Use the APIs in order: register a customer, create a policy with its returned customer ID, submit a claim with the returned policy ID, then retrieve and approve or reject the claim. Check the returned `claimPayment` and `status`.

## Known limitations

- The project is intended for learning and local demonstration; it has no authentication or authorization.
- Databases are initialized with EF Core `EnsureCreated` rather than migrations.
- Services validate related records through HTTP calls, but there is no distributed transaction, retry policy, or circuit breaker.
- Compose starts dependencies in order but does not wait for API readiness; allow the services a few seconds to start before sending requests.
- The repository has no automated test project; the workflow and error-path checks are currently performed through HTTP/Swagger.
- SQLite and the simple claim status workflow are not designed for high-concurrency production workloads.
