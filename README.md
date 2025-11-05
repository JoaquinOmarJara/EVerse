# Backend Microservice in .NET 8 (Technical Test)

This solution is a backend microservice built in .NET 8. The API manages a "Projects" entity and is built following Clean Architecture principles.

The project includes JWT authentication, data persistence (with implementations for in-memory mock and DynamoDB), Docker support, global exception handling, and a suite of unit tests.

## 🚀 Features

* **RESTful API:** Full CRUD endpoints for Project management.
* **Clean Architecture:** Decoupled solution in layers: Domain, Application, Infrastructure, and Api (Presentation).
* **Authentication & Authorization:** Endpoints protected using JWT (JSON Web Tokens).
* **Flexible Persistence:** Repository implemented with `IProjectRepository`, allowing easy switching between the in-memory database (mock) and DynamoDB.
* **Containerization:** Full Dockerfile support to build and run the API in a container.
* **Infrastructure as Code (IaC):** A complementary `iac` project uses Pulumi to deploy the entire solution on AWS (Fargate, DynamoDB, ECR, etc.).
* **Global Error Handling:** Uses `IExceptionHandler` (.NET 8 feature) to centralize exception catching and return standardized `ProblemDetails` (JSON) responses.
* **Testing:** Unit tests for the Application layer (business logic) using xUnit and Moq.

## 🏗️ Design Decisions

The following architectural decisions were made to ensure the solution is scalable, maintainable, and robust.

### Clean Architecture

The central pillar of the solution. The code is separated into layers with a strict dependency rule: inner layers (Domain, Application) know nothing about outer layers (Infrastructure, Api). This is achieved through the Dependency Inversion Principle (DIP).

* **Domain:** Contains pure entities (e.g., `Project.cs`). It has no dependencies.
* **Application:** Contains business logic (services), interfaces (e.g., `IProjectRepository`), and DTOs. It only depends on Domain.
* **Infrastructure:** Contains implementations of Application interfaces (e.g., `DynamoDbProjectRepository`, `JwtAuthService`). It depends on Application.
* **Api:** This is the presentation layer (controllers). It depends on Application.

### Dependency Injection (DI)

We use .NET's native dependency injection. The API's `Program.cs` acts as the "Composition Root". To keep layers decoupled, `Api` does not reference `Infrastructure` directly. Instead, each layer exposes an extension method (`AddApplicationServices` and `AddInfrastructureServices`) that `Program.cs` uses to register the services.

### Global Exception Handling

Instead of using `try-catch` in every controller, a `GlobalExceptionHandler` (using `IExceptionHandler`) was implemented. This interceptor catches any unhandled exception, logs it (`ILogger`), and returns a standardized HTTP 500 response (`ProblemDetails`), avoiding the exposure of stack traces or internal errors to the client.

### Persistence Strategy (Repository Pattern)

The business logic (`ProjectService`) only interacts with the `IProjectRepository` interface. This allows us to have two implementations:

* **InMemoryProjectRepository:** For local testing and unit tests, without needing a database.
* **DynamoDbProjectRepository:** For production, communicates with AWS DynamoDB.

Switching between them is done in a single location (`InfrastructureServices.cs`), without affecting the rest of the application.

### Infrastructure as Code (Pulumi)

The infrastructure (VPC, database, Fargate cluster, ECR) is not created manually. It is defined in C# using Pulumi. This ensures repeatable, versioned, and easily destroyable/re-creatable deployments.

## 🛠️ Installation and Setup

### Prerequisites

* .NET 8 SDK
* Docker Desktop (Optional, to run in a container)
* A code editor (e.g., VS Code, Visual Studio)

### Steps to Run Locally

1.  **Clone the repository:**
    ```bash
    git clone https://github.com/JoaquinOmarJara/EVerse.git
    cd your-repo
    ```

2.  **Configure the JWT Key:**
    Open the `src/Presentation/TechnicalTest.Api/appsettings.Development.json` file. Ensure the `Jwt:Key` is a long, secret string (32 characters or more).
    ```json
    {
      "Jwt": {
        "Key": "Your Secret",
        "Issuer": "https://yourdomain.com",
        "Audience": "https://yourdomain.com"
      }
    }
    ```

3.  **Run the API:**
    Navigate to the Api project and run it:
    ```bash
    cd src/Presentation/TechnicalTest.Api
    dotnet restore
    dotnet run
    ```
    The API will be running on the URL indicated in the console (e.g., `http://localhost:5123` or `https://localhost:7123`).

### Steps to Run with Docker

1.  **Build the image:**
    From the repository root (where the `.sln` file is):
    ```bash
    docker build -t technical-test-api -f src/Presentation/TechnicalTest.Api/Dockerfile .
    ```

2.  **Run the container:**
    Run the container, mapping port 8080 and passing the JWT key as an environment variable.
    ```bash
    docker run -d -p 8080:8080 \
           -e "ASPNETCORE_URLS=http://+:8080" \
           -e "Jwt:Key=INSERT_KEY" \
           --name api-test \
           technical-test-api
    ```
    The API will be available at `http://localhost:8080`.

## 🧪 Unit Tests

The `tests/TechnicalTest.Application.Tests` project contains the tests for the business logic (`ProjectService`).

### How to run tests

Navigate to the `.sln` root folder and run:
```bash
dotnet test
```

### Implemented Tests

  * **GetProjectByIdAsync\_ShouldReturnProject\_WhenProjectExistsAndNotDeleted:**
    Tests that the service returns a project if it exists and is not marked as "logically deleted" (soft delete).
  * **GetProjectByIdAsync\_ShouldReturnNull\_WhenProjectIsDeleted:**
    Tests that the service returns null if the requested project exists but is marked as `IsDeleted = true`.
  * **GetAllProjectsAsync\_ShouldOnlyReturnNonDeletedProjects:**
    Verifies that the list of all projects automatically filters out projects that have been logically deleted.
  * **CreateProjectAsync\_ShouldCallRepository\_AndReturnMappedDto:**
    Ensures that the service correctly maps a creation DTO to a Project entity, assigns default values (like `IsDeleted = false`), and calls the repository to save it.
  * **UpdateProjectAsync\_ShouldReturnTrue\_WhenProjectExists:**
    Verifies that the service finds a project, updates its properties from the DTO, and calls the repository to save the changes.
  * **UpdateProjectAsync\_ShouldReturnFalse\_WhenProjectDoesNotExist:**
    Ensures that the service returns false (fails) if an attempt is made to update a project that does not exist.
  * **DeleteProjectAsync\_ShouldReturnTrue\_WhenSoftDeleteSucceeds:**
    Verifies that the service correctly calls the `DeleteAsync` method of the repository (which implements the soft delete).
  * **GetProjectStatsAsync\_ShouldReturnStats\_WhenProjectExists:**
    Tests the logic of the bonus endpoint that calculates statistics (e.g., days active) for a project.

## 📟 API Endpoint Guide

Note: All endpoints (except `/login`) require a JWT Token.

### 1\. Authentication (Get Token)

Obtains a JWT token to authenticate future requests. The test user/password are hardcoded in `JwtAuthService` (in a real app, they would come from the DB).

  * **Endpoint:** `POST /api/auth/login`
  * **Body (JSON):**
    ```json
    {
      "username": "testuser",
      "password": "testpass123"
    }
    ```
  * **Response (Success 200 OK):**
    ```json
    {
      "token": "eyJhbGciOiJIUz..."
    }
    ```
  * **curl command:**
    ```bash
    curl -X POST "https://localhost:7123/api/auth/login" \
         -H "Content-Type: application/json" \
         -d '{"username": "testuser", "password": "testpass123"}'
    ```

### 2\. Get All Projects

Lists all non-deleted projects. Accepts optional filters.

  * **Endpoint:** `GET /api/projects`
  * **Authentication:** Required (Bearer Token).
  * **Query Params (Optional):**
      * `?status=active`
      * `?ownerId=user-123`
  * **curl command:** (Replace `{TOKEN}`)
    ```bash
    curl -X GET "https://localhost:7123/api/projects?status=active" \
         -H "Authorization: Bearer {TOKEN}"
    ```

### 3\. Create a New Project

Creates a new project.

  * **Endpoint:** `POST /api/projects`
  * **Authentication:** Required (Bearer Token).
  * **Body (JSON):**
    ```json
    {
      "name": "Facade Renovation",
      "description": "Cladding estimation job",
      "ownerId": "user-123",
      "status": "active"
    }
    ```
  * **curl command:**
    ```bash
    curl -X POST "https://localhost:7123/api/projects" \
         -H "Authorization: Bearer {TOKEN}" \
         -H "Content-Type: application/json" \
         -d '{"name":"Facade Renovation","description":"Job","ownerId":"user-123","status":"active"}'
    ```

### 4\. Get Project by ID

Gets the details of a specific project.

  * **Endpoint:** `GET /api/projects/{id}`
  * **Authentication:** Required (Bearer Token).
  * **curl command:** (Replace `{TOKEN}` and `{ID}`)
    ```bash
    curl -X GET "https://localhost:7123/api/projects/{ID}" \
         -H "Authorization: Bearer {TOKEN}"
    ```

### 5\. Update a Project

Updates an existing project.

  * **Endpoint:** `PUT /api/projects/{id}`
  * **Authentication:** Required (Bearer Token).
  * **Body (JSON):**
    ```json
    {
      "name": "Updated Project Name",
      "description": "Updated description",
      "ownerId": "user-456",
      "status": "completed"
    }
    ```
  * **curl command:**
    ```bash
    curl -X PUT "https://localhost:7123/api/projects/{ID}" \
         -H "Authorization: Bearer {TOKEN}" \
         -H "Content-Type: application/json" \
         -d '{"name":"Updated Name","description":"Updated Desc","ownerId":"user-456","status":"completed"}'
    ```

### 6\. Delete a Project (Soft Delete)

Marks a project as deleted (`IsDeleted = true`), but does not remove it from the database.

  * **Endpoint:** `DELETE /api/projects/{id}`
  * **Authentication:** Required (Bearer Token).
  * **curl command:**
    ```bash
    curl -X DELETE "https://localhost:7123/api/projects/{ID}" \
         -H "Authorization: Bearer {TOKEN}"
    ```

### 7\. Get Project Statistics (Bonus)

Gets calculated statistics for a project.

  * **Endpoint:** `GET /api/projects/{id}/stats`
  * **Authentication:** Required (Bearer Token).
  * **Response (Success 200 OK):**
    ```json
    {
      "daysActive": 120,
      "lastUpdate": "2025-10-30T15:00:00Z"
    }
    ```
  * **curl command:**
    ```bash
    curl -X GET "https://localhost:7123/api/projects/{ID}/stats" \
         -H "Authorization: Bearer {TOKEN}"
    ```

<!-- end list -->


