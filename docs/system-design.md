# System Design

This document explains the architecture of the B2B SaaS MVP and the reasoning behind each core implementation choice.  It is intended for developers who want to understand how and why the system is structured the way it is.

---

## Architectural Overview

The platform consists of three independently deployable services plus a shared PostgreSQL database:

1. **API Service** (.NET 10 minimal API) – primary backend responsible for tenant management, authentication, user/role handling, and orchestrating other components.
2. **ChatService** (Go) – a dedicated real‑time messaging microservice handling WebSocket connections and simple per‑tenant chat rooms.
3. **Frontend** (React/Vite SPA) – lightweight UI that authenticates users and brokers communication between the browser and backend services.
4. **PostgreSQL** – single instance used by both services.  Multi‑tenant isolation is enforced at the application layer; the database contains a unified schema.

Containers are orchestrated via `docker-compose` for development, enabling consistent environment configuration and easy local startup.

### Why this split?

* **Separation of concerns:** real‑time chat traffic is kept out of the REST API to avoid blocking threads, enable different scaling strategies, and allow the chat service to be rewritten independently.
* **Technology variance:** Go is well‑suited for lightweight, concurrent network programming, while .NET and EF Core expedite building business logic.
* **Developer velocity:** a minimal front end keeps the focus on backend design while still demonstrating end‑to‑end functionality.

---

## API Service Design

### Minimal APIs

The decision to use .NET's minimal API style (no controllers or MVC) was driven by the desire to keep the codebase small and readable.  Endpoints are grouped with extension methods (`Map*Endpoints`) which makes related routes easy to locate and test without excessive boilerplate.

### Multi‑tenancy model

* **Tenant key:** each company is a tenant. Every relevant table includes a `CompanyId` column.
* **Single database:** using one schema simplifies setup and backup compared to per‑tenant databases.  The trade‑off is that the application must ensure proper scoping.
* **Query filters:** the `ITenantProvider` reads the `companyId` from JWT claims.  EF Core global query filters automatically append `WHERE` clauses based on the current tenant, preventing accidental cross‑tenant data access and reducing repetitive filtering logic in code.

This approach centralizes multi‑tenant logic and reduces the chance of developer error.

### Authentication & Authorization

* **JWTs:** stateless tokens store user ID, company ID, and role.  They allow horizontal scaling since no server‑side session store is needed.
* **Shared secret:** the chat service and API use the same key so clients authenticate to both systems using a single token.
* **Policies:** `OwnerOnly` and `AdminOrOwner` policies are defined centrally.  They enforce authorization cleanly at the route level and can be extended later.
* **Password hashing:** `BCrypt` is used for secure password storage, protecting against brute force and rainbow‑table attacks.

### Data Model & Persistence

The domain model mirrors business concepts:

* **Company:** tenant root entity with unique name.
* **BusinessUnit:** a logical subdivision that also corresponds to a chat workspace.
* **Staff:** employees that may be linked to accounts.
* **UserAccount:** credentials with role; linked one‑to‑one to staff.
* **StaffBusinessUnit:** associative entity capturing staff‑unit relationships, email, and chat enablement.

EF Core configurations specify required fields, lengths, indexes (including composite unique constraints), and cascade delete semantics.  This ensures data integrity and enforces business rules at the schema level.

### Transactions and External Calls

Operations that span multiple tables use explicit transactions.  For example, onboarding a company must insert several related records atomically; creating a business unit also calls the chat service to provision a workspace.  If the external call fails, the database transaction is rolled back to avoid orphaned state.

### HTTP Client Integration

`ChatServiceClient` is a thin wrapper over `HttpClient` registered via `IHttpClientFactory`.  This decouples business logic from HTTP details and enables future enhancements such as retries or circuit breakers with minimal code changes.

### CORS and Security

During development, CORS is wide open to avoid friction.  In production, a stricter policy should limit origins and headers.  All sensitive configuration (connection strings, JWT keys) are injected via environment variables to avoid hard‑coding secrets.

---

## ChatService Design

The chat service handles WebSocket connections independently:

* Listens for `/ws` upgrades and requires a `token` query parameter.
* Validates JWTs with a shared secret; uses the standard `sub` (subject) claim for user ID and a custom `companyId` claim for tenant scoping.
* Maintains an in‑memory `rooms` map keyed by company ID.  Each room holds connections for that tenant only, ensuring isolation.  This simple approach works for the MVP; a distributed publish/subscribe system could replace it later.
* Persists every message to a `chat_messages` table via `pgx` so conversation history survives restarts.
* Provides an HTTP endpoint (`/api/workspaces`) that the API calls when a new business unit is created.  Workspace creation is synchronous in the MVP; real implementations might be asynchronous or idempotent.

Separating chat into Go allows using a language optimized for concurrency and keeps the main API free of real‑time code.

---

## Frontend Considerations

The React frontend is intentionally minimal:

* Uses `axios` for REST calls and native `WebSocket` for real‑time messaging.
* Stores the JWT only in memory (component state) to keep focus on backend interactions.
* On login, the token is included in the WebSocket query string and stored in `state` so subsequent requests can authenticate.

This simplicity demonstrates end‑to‑end flow without introducing state management libraries or routing.

---

## Deployment & Development

* **Docker Compose** – all services and the database can be started with `docker-compose up --build`.  Environment variables configure connections and secrets.
* **Ports:** API on `5000`, chat on `8081`, frontend on `5173`.
* **Database:** a single PostgreSQL instance with volume `postgres_data` preserves data between runs.

This setup mirrors a typical cloud‑deployed environment while remaining easy to bootstrap locally.

---

## Core Implementation Rationale Summary

* **Minimal, modular backend** – reduces code surface area and makes the project approachable for new developers.
* **Application‑layer tenant filtering** – centralizes tenancy logic and avoids database complexity.
* **JWT-based auth for all services** – enables stateless scalability and simplifies the client experience.
* **Decoupled chat microservice** – demonstrates architectural flexibility and prepares the system for future scaling or replacement.
* **Environment‑driven configuration** – enables secure secrets management and consistent containerized deployments.

Each design choice reflects a balance between simplicity required for an MVP and the structural soundness needed for growth.

---

For implementation details refer to the source files under `src/Api`, `src/ChatService` and `src/Frontend`.  This document is intended to explain *why* the system works the way it does rather than *what* the code contains.
