# B2B SaaS MVP

This repository contains a minimum‑viable implementation of a multi‑tenant B2B SaaS platform.  It consists of three cooperating components:

* **API** – a .NET 10 minimal API implementing business logic, authentication/authorization and persistence.
* **ChatService** – a standalone Go microservice exposing a WebSocket‑based chat system.
* **Frontend** – a React (Vite) single‑page application that authenticates users and connects to the chat service.
* **PostgreSQL** – a relational database used by both the API and the chat service.

Everything is wired together by a `docker-compose.yml` file so the stack can be run locally for development.

---

## System architecture 📦

```
[ Browser ]  <--HTTP-->  [ Frontend (React) ]  <--HTTP-->  [ API (.NET) ]
                                                 \           /
                                                  \         /
                                                   > [ Postgres ]
                                                 /
                                                /
[ Browser ] <--WebSocket--> [ ChatService (Go) ]
                                                   \
                                                    > [ Postgres ]
```

* The **API** is the authoritative backend.  It exposes endpoints for onboarding new companies, authenticating users, managing staff and business units, and provisioning chat workspaces.
* The **ChatService** is a separate microservice written in Go.  It authenticates WebSocket connections with the same JWT issued by the API, enforces simple per‑tenant rooms and persists messages to the database.  Separating chat from the main API simplifies scaling and lets different technology choices be made for real‑time traffic.
* The **Frontend** is a lightweight React app that handles login and provides a simple chat interface.  It is deliberately minimalised – the focus of this MVP is on the backend design.
* A single **PostgreSQL** instance backs both services; multi‑tenant isolation is implemented in the application layer rather than as separate databases.

All services are containerised and started using `docker-compose up`.  Configuration values are injected via environment variables – e.g. database connection strings and JWT secrets – and defaults are provided for development.

---

## API design and decisions 🔧

### Minimal API & .NET 10

The backend uses the **minimal API** style introduced in .NET 6.  This keeps the project small and avoids ceremony; there is no MVC or controllers.  Extension methods (`MapCompanyEndpoints`, `MapAuthEndpoints`, etc.) group related routes.

### Multi‑tenancy

Tenants are companies.  Every record that belongs to a company (business units, staff, user accounts) includes a `CompanyId` foreign key.  A single database schema is used for all tenants.

A custom `ITenantProvider` implementation reads the `companyId` claim from the authenticated JWT.  Entity Framework Core query filters (`HasQueryFilter`) automatically add `WHERE` clauses so that all queries are scoped to the current tenant when a request is authenticated.  This avoids sprinkling `companyId == ...` predicates throughout the code.

### Authentication & Authorization

* **JWT tokens** are issued by `JwtTokenService` when a user successfully logs in.  Tokens carry the user ID, company ID and role.
* Tokens are validated with standard ASP.NET Core middleware (`JwtBearer`).  The same secret is shared with the chat service so WebSocket clients can authenticate too.
* Two policy-based roles are defined in `Program.cs`: `OwnerOnly` and `AdminOrOwner`.  Endpoints that mutate tenant data (creating staff or business units) require the caller to be the company owner.
* Passwords are hashed using `BCrypt` before being stored.

### Persistence & Domain

The domain model lives under `Domain/Entities` and mirrors the tables defined by the EF Core configuration in `AppDbContext`:

* `Company` – tenant root.
* `BusinessUnit` – subdivisions inside a company; each one corresponds to a chat workspace.
* `Staff` – employees (may or may not have a login).
* `UserAccount` – credentials and role linked one‑to‑one with a `Staff` record.
* `StaffBusinessUnit` – many‑to‑many link between staff and business units with per‑link metadata (email, chat enabled).

Configuration methods in `AppDbContext` define required fields, max lengths, indexes (unique and composite) and cascade delete behaviour.

Transactions are used where multiple tables need atomic updates (company onboarding and business unit creation).  The latter also calls out to the chat service; failure to provision a workspace rolls back the database change.

### Business workflows

* **Company onboarding** (`POST /api/company/onboard`) creates a company, a default business unit, an owner staff record and a user account with a default password.  A transaction ensures either everything is saved or nothing.
* **Login** (`POST /api/auth/login`) looks up the user by username, verifies the password, and returns a JWT on success.
* **Create staff** (`POST /api/staff`) is restricted to owners.  It optionally creates a login account with a default password.  Staff are linked to a business unit via `StaffBusinessUnit`.
* **Create business unit** (`POST /api/business-units`) is similarly owner‑only and provisions a chat workspace by POSTing to the ChatService.  The chat workspace ID is simply the business unit GUID.

### External integration

The `ChatServiceClient` is a thin HTTP client registered with `IHttpClientFactory`.  Its base address is configured to point at `http://chatservice:8080` when running in Docker.  This decouples the API from the chat implementation and allows retries or circuit‑breaking to be added later.

### Security & CORS

The API enables a very permissive CORS policy during development (`AllowAnyHeader`, `AllowAnyMethod`, `AllowAnyOrigin`).  In production this should be tightened to the known frontend origin(s).

The `TenantProvider` uses `IHttpContextAccessor` to read claims; this class is injected as a scoped dependency so it can be used from within services and the `DbContext`.

---

## ChatService design 🗨️

* Written in Go for a lightweight, compiled real‑time server.
* Accepts WebSocket upgrade requests on `/ws`.  A `token` query parameter carries the same JWT issued by the API.
* JWTs are validated using `github.com/golang-jwt/jwt/v5` with the shared secret (`DEV_SECRET_KEY` by default).
* Connections are grouped in an in‑memory `rooms` map keyed by company ID, enforcing tenant isolation.
* Incoming text messages are persisted to a `chat_messages` table via `pgx` and broadcast only to other connections in the same room.
* A simple `/api/workspaces` HTTP POST endpoint is used by the API to provision new chat workspaces when business units are created.  In this MVP the endpoint always succeeds; real‑world logic could create database rows, allocate resources, etc.

This separation allows the chat service to scale independently, be rewritten, or replaced without affecting the core API.

---

## Frontend design 🖥️

* Built with **React 19** and **Vite** for fast development iteration.
* Uses `axios` for HTTP requests to the API and the browser `WebSocket` API for real‑time chat.
* Stores the JWT in component state; on login the socket is opened with the token embedded in the query string.
* Displays a simple login form and, after authentication, a scrollable chat window.

Extensibility notes: the front end is intentionally minimal; a real application would manage token storage (e.g. in `localStorage` or cookies), handle refresh tokens, implement routing, proper form validation, etc.

---

## Running the system 🚀

1. Install Docker Desktop (Windows).
2. From the repository root run:
   ```sh
   docker-compose up --build
   ```
3. The API will be available at `http://localhost:5000`.
4. The frontend is served at `http://localhost:5173` (it proxies API requests).
5. Chat service listens on `ws://localhost:8081/ws`.

Create a company via the onboarding endpoint (e.g. using curl/Postman).  Use the returned default password to log in and interact with the chat.

---

## Design rationale highlights 💡

* **Minimal, modular backend** – keeps the MVP easy to understand and modify while still using proven technologies like EF Core and ASP.NET Core middleware.
* **Tenant filters at the data layer** – reduces boilerplate and risk of data leakage between tenants.
* **JWT token sharing** – both API and chat service use the same JWT, avoiding a second authentication system for the real‑time part.
* **Dedicated chat microservice** – demonstrates how a non‑blocking, WebSocket‑based component can coexist with the REST API and scale independently.
* **Containerized development** – ensures that contributors can start the full stack with a single command and mirrors how the system may be deployed to a cloud platform.

These decisions were made to keep the MVP focused on core domain concepts (companies, users, business units, chat) while providing a foundation that could evolve into a production system.

---

For detailed design or to extend functionality, refer to the source files in `src/Api`, `src/ChatService` and `src/Frontend`.
