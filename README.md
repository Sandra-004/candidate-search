# Candidate Search Platform

A multi-tenant candidate search application built using ASP.NET Core Web API, React, TypeScript and PostgreSQL.

## Technology Stack

- Backend: ASP.NET Core Web API (.NET 10)
- Frontend: React, TypeScript and Vite
- Database: PostgreSQL
- ORM: Entity Framework Core with Npgsql
- Authentication: JWT
- Password hashing: BCrypt
- Testing: xUnit and EF Core InMemory

## Features

- User registration and login.
- BCrypt password hashing.
- JWT-based authentication and protected endpoints.
- Candidate search with tenant-based filtering.
- Excludes the currently authenticated user from search results.
- Filters for age, gender, location, education, creation date and last login date.
- Sorting and database-side pagination.
- PostgreSQL indexes for email uniqueness and tenant-based searches.
- React interface for authentication and candidate search.
- Backend unit tests.

## Project Structure

- backend/CandidateSearch.Api: ASP.NET Core API and database migrations.
- backend/CandidateSearch.Tests: Backend tests.
- frontend: React and TypeScript application.
- scripts: Database scalability benchmark.

## Prerequisites

- .NET 10 SDK
- Node.js and npm
- PostgreSQL
- Git

## Database Configuration

### 1. PostgreSQL Database Setup

Create a PostgreSQL application user and database.

Open the PostgreSQL shell:

```bash
sudo -u postgres psql
```

Execute these SQL commands inside PostgreSQL:

```sql
CREATE USER candidate_app WITH PASSWORD 'YOUR_DB_PASSWORD';
CREATE DATABASE candidate_search_db OWNER candidate_app;
\q
```

Replace `YOUR_DB_PASSWORD` with a secure password of your choice.

### 2. Configure Environment Variables

Before starting the backend, configure these environment variables in the backend terminal:

```bash
export ConnectionStrings__DefaultConnection="Host=localhost;Database=candidate_search_db;Username=candidate_app;Password=YOUR_DB_PASSWORD"
export JWT_SECRET="YOUR_RANDOM_SECRET_AT_LEAST_32_BYTES_LONG"
```

Use the same database password specified when creating the PostgreSQL user. Generate a secure random JWT secret of at least 32 bytes.

Never commit real credentials or secrets to GitHub.

### 3. Apply Database Migrations

From the repository root, run:

```bash
cd backend/CandidateSearch.Api
dotnet ef database update
```

This applies the existing Entity Framework Core migrations and creates the required database tables.

## Run the Backend

    cd backend/CandidateSearch.Api
    dotnet run --urls http://localhost:5263

The API runs at http://localhost:5263.

## Run the Frontend

Open another terminal:

    cd frontend
    npm install
    npm run dev

Open the Vite development URL, normally http://localhost:5173.

## Initial Data and Seed Users

The application does not currently include an automated database seeding mechanism.

Initial candidate records can be created through the user registration endpoint:

`POST /api/auth/register`

Register multiple users with the same organisation code to create candidates within the same tenant. These users can then see one another in candidate search results, excluding their own profiles.

To test tenant isolation, register users with different organisation codes. Users from one tenant cannot access candidates belonging to another tenant.

Initial users can be registered through the frontend registration screen or using the API through Swagger UI.

## Run Tests

From the repository root:

    dotnet test backend/CandidateSearch.Tests

## Scalability Benchmark

The scripts/benchmark.sh script generates synthetic PostgreSQL records and measures a representative filtered, sorted and paginated query using EXPLAIN ANALYZE.

Run it after configuring the database connection environment variable:

    ./scripts/benchmark.sh

The default dataset contains 10,000 records. A different size can be selected:

    ROWS=100000 ./scripts/benchmark.sh

Record actual dataset sizes and execution times observed. The presence of the script does not mean that a particular scale has already been tested.

## Multi-Tenancy

Candidate search uses the tenant identifier associated with the authenticated user's JWT claims.

The current registration flow accepts an organisation code from the registrant. This demonstrates tenant isolation but does not verify organisation membership. A production system should validate tenant membership through an authorised organisation administration process.

## Assumptions

The following assumptions were made while implementing the assessment:

1. The organisation code provided during registration is treated as the tenant identifier.
2. Users belonging to the same tenant can search for other candidates within that tenant.
3. The currently authenticated user is excluded from their own search results.
4. Candidate search filters can be combined to narrow down results.
5. Education values supplied as comma-separated selections are treated as multiple filter values.
6. Search results use database-side sorting and pagination to avoid loading the entire dataset into application memory.
7. Organisation membership is assumed based on the supplied organisation code and is not independently verified.
8. Initial candidate records are created through registration because automated database seeding is not implemented.
## Current Limitations

- Organisation codes are self-declared and are not verified against an organisation directory.
- Large-scale performance results depend on actual benchmark execution and the available hardware.
- Production deployment requires further load testing, monitoring and security review.

## AI Usage Disclosure

ChatGPT was used for technical guidance, explanations of unfamiliar technologies, troubleshooting, selected implementation assistance, test preparation and documentation.

The developer reviewed and executed implementation steps, tested the application locally, verified the main authentication and candidate search workflow, and ran the documented build and test commands. AI assistance was not treated as a substitute for verification.

## Security

- Passwords are stored as BCrypt hashes.
- JWT signing keys and database credentials are supplied through environment variables.
- Do not commit secrets, production credentials or real user data.
- Use HTTPS and managed secrets in production.

## Scalability Benchmark Results

A local PostgreSQL benchmark was conducted using synthetic candidate records.

| Synthetic dataset | Newly inserted in that run | Query execution time |
|---|---:|---:|
| 10,000 | 10,000 | 3.829 ms |
| 100,000 | 90,000 | 0.212 ms |
| 1,000,000 | 900,000 | 0.085 ms |
| 5,000,000 | 4,000,000 | 0.105 ms |
| 10,000,000 | 5,000,000 | 0.101 ms |

**Final 10-million-record query details:**
- Query planning time: 0.573 ms
- Query execution time: 0.101 ms
- Rows returned: 20
- Index used: `IX_Users_TenantId_CreatedAt`
- Query: tenant-filtered search with an age range, ordered by creation date, limited to 20 results.
- Database size after the benchmark: approximately 3.5 GB.

The benchmark used PostgreSQL `EXPLAIN (ANALYZE, BUFFERS)` on a local machine with synthetic data. These are individual local measurements, not a concurrent-user load test or a guarantee of production performance. Results depend on hardware, caching, database state and workload. The benchmark does not establish performance for every filter combination.

## Troubleshooting

| Issue | Possible cause | Resolution |
|---|---|---|
| Backend fails to start | Database connection environment variable is missing | Set `ConnectionStrings__DefaultConnection` in the backend terminal. |
| JWT configuration error | `JWT_SECRET` is missing or shorter than 32 bytes | Generate a sufficiently long random secret and export it before starting the API. |
| Database connection failure | PostgreSQL is stopped or credentials are incorrect | Check PostgreSQL service status and verify the connection string. |
| Database tables are missing | Migrations have not been applied | Run `dotnet ef database update` from the API project directory. |
| Frontend cannot access the API | Backend is not running or CORS origin is incorrect | Start the API on port 5263 and verify the frontend origin is `http://localhost:5173`. |
| Login returns 401 | Credentials are incorrect or the account does not exist | Verify the registered email and password. |
| Previously issued JWT stops working | The JWT signing secret was changed | Log in again to obtain a token signed with the current secret. |
| Candidate search returns no results | Filters are restrictive or the tenant has no other candidates | Reset the filters and verify the candidate records associated with the account's tenant. |

During local PostgreSQL administration using `sudo -u postgres`, a message stating that PostgreSQL could not change the current working directory may appear. This is a directory permission warning and does not necessarily indicate a database operation failure. Verify the SQL command result.

## Architectural Decisions and Trade-offs

### 1. ASP.NET Core Web API
ASP.NET Core was selected to provide a structured backend with separate authentication and candidate search endpoints.

**Trade-off:** It provides a clear API architecture but requires configuration of authentication, dependency injection, database access and middleware.

### 2. PostgreSQL with Entity Framework Core
PostgreSQL stores candidate and authentication data. Entity Framework Core is used for database access and migrations.

Search filters, counting, sorting and pagination are composed as database queries so that filtering and pagination are performed by PostgreSQL rather than loading the entire candidate dataset into application memory.

**Trade-off:** EF Core simplifies development and query composition, while complex performance-sensitive queries may require additional profiling and query optimisation.

### 3. JWT Authentication
JWT bearer authentication is used to protect candidate-facing endpoints. The authenticated user's identity and tenant identifier are obtained from token claims.

**Trade-off:** JWT authentication avoids maintaining server-side session state, but token revocation and refresh-token handling require additional mechanisms that are not currently implemented.

### 4. Password Security
Passwords are hashed using BCrypt rather than stored as plain text.

**Trade-off:** Password hashing improves credential security but adds computational overhead during registration and login.

### 5. Multi-Tenancy
Each user is associated with a tenant identifier. Candidate search applies the authenticated user's tenant identifier as a database filter and excludes the currently authenticated user.

**Trade-off:** This approach provides logical tenant separation within a shared database and simplifies infrastructure. However, tenant membership is currently based on a self-declared organisation code during registration. A production system should verify membership through an authorised organisation management process.

### 6. Database Indexing
Indexes are used to support frequently used tenant-based search operations. The scalability experiment demonstrated PostgreSQL using the `IX_Users_TenantId_CreatedAt` index for the final benchmark query.

**Trade-off:** Indexes can improve search performance but require additional storage and increase the cost of insert and update operations. Index selection should be revisited using representative production workloads.

## Incomplete Work and Future Improvements

The following items were not fully implemented or verified within the assessment timeline.

| Area | Current status | Future improvement |
|---|---|---|
| Concurrent scalability testing | The application was benchmarked with up to 10 million synthetic records, but concurrent inserts and searches were not tested together. | Run concurrent workloads and measure average latency, P95 latency, requests per second and insertion throughput. |
| Search scenarios | One representative indexed search query was benchmarked. | Benchmark different filter combinations, sorting options and pagination depths. |
| Hardware reporting | OS, memory, storage and software versions were recorded, but the exact CPU model and detailed hardware benchmark profile were not recorded. | Record complete hardware specifications and repeat tests under controlled conditions. |
| Tenant security | Two tenants were created and application-level isolation was verified using separate accounts. | Add automated tests for manipulated tenant identifiers, direct API access and concurrent tenant imports. |
| Tenant membership verification | Registration accepts a self-declared organisation code. | Introduce an organisation directory and authorised membership verification. |
| Automated test coverage | Two backend unit tests cover database operations and tenant filtering. | Add authentication, API integration, filter, sorting, pagination and security tests. |
| Frontend error handling | Main login and candidate search workflows were verified. | Add systematic tests for loading states, network failures, invalid tokens and automatic redirection after 401 responses. |
| Operational monitoring | No production monitoring or centralised logging system is configured. | Add structured logging, health checks, metrics and monitoring. |
| Token lifecycle | JWT access-token authentication is implemented. | Add refresh tokens, token revocation and configurable token lifetimes. |
| API documentation | Swagger UI is implemented and available in the Development environment. | Expand API documentation and add further endpoint examples. |

### Scalability Test Environment

The local scalability experiment used the following environment:

- Operating system: Ubuntu 22.04.5 LTS
- Processor: Dell Inspiron 15 3535; exact CPU model was not recorded
- Installed memory: 14 GiB
- Storage: NVMe SSD
- PostgreSQL: 14.25
- .NET SDK: 10.0.116
- Node.js: 20.20.0

The benchmark used synthetic candidate records and PostgreSQL `EXPLAIN (ANALYZE, BUFFERS)`. The reported execution times represent individual local query measurements, not concurrent workload averages or P95 latency.

### Future Scope

With additional development time, the project can be improved through:

1. Concurrent data-import and search benchmarking.
2. Expanded automated backend and frontend testing.
3. Stronger tenant membership verification and security testing.
4. Improved API documentation and operational monitoring.
5. Refresh-token support and more comprehensive authentication lifecycle management.

### Development Time and Additional Work

**Actual time spent:** Approximately 20–25 hours across multiple working sessions.

The development time included backend and frontend implementation, PostgreSQL integration, authentication, tenant isolation, testing, scalability benchmarking, troubleshooting and documentation.

With additional time, the next priorities would be concurrent scalability testing, expanded automated test coverage, stronger tenant membership verification, improved frontend error handling and production monitoring.

## API Documentation – Swagger

The Candidate Search API includes Swagger UI for interactive API documentation and testing.

### Accessing Swagger UI

Start the backend:

```bash
dotnet run --project backend/CandidateSearch.Api --urls http://localhost:5263
```

Open the following URL in your browser:

`http://localhost:5263/swagger`

### Available Endpoints

- `POST /api/auth/register` – Register a new user.
- `POST /api/auth/login` – Authenticate a user and generate a JWT.
- `GET /api/auth/me` – Retrieve the authenticated user's profile.
- `GET /api/candidates` – Search candidates within the authenticated user's organisation.

### JWT Authentication

1. Execute the login endpoint to obtain a JWT token.
2. Click the Authorize button in Swagger UI.
3. Paste the token without the `Bearer` prefix.
4. Execute protected endpoints using the authenticated token.

Swagger UI is enabled in the Development environment.