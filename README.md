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

Create a PostgreSQL database and application user. Configure these environment variables in the backend terminal:

    export ConnectionStrings__DefaultConnection="Host=localhost;Database=candidate_search_db;Username=YOUR_DB_USER;Password=YOUR_DB_PASSWORD"
    export JWT_SECRET="YOUR_RANDOM_SECRET_AT_LEAST_32_BYTES_LONG"

Never commit real credentials or secrets.

Apply migrations:

    cd backend/CandidateSearch.Api
    dotnet ef database update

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
