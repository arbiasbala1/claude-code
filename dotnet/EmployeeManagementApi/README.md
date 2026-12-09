# Employee Management API

ASP.NET Core (.NET 10) CRUD API for departments and employees, backed by SQLite and Entity Framework Core.

## Prerequisites

- .NET 10 SDK (the project targets `net10.0`)
- SQLite is embedded through EF Core; no separate SQLite server or service is required
- Windows PowerShell 5.1 or PowerShell 7, if using the examples below

Verify the SDK:

```powershell
dotnet --version
```

This implementation was built and verified with .NET SDK `10.0.404`.

## Run the API

From the repository root:

```powershell
dotnet restore .\dotnet\EmployeeManagementApi\EmployeeManagementApi.csproj
dotnet run --project .\dotnet\EmployeeManagementApi\EmployeeManagementApi.csproj --launch-profile http
```

Or run from the API directory:

```powershell
cd .\dotnet\EmployeeManagementApi
dotnet restore
dotnet run --launch-profile http
```

The `http` launch profile is available at `http://localhost:5241`. The `https` launch profile uses `https://localhost:7084` and `http://localhost:5241`.

```powershell
dotnet run --project .\dotnet\EmployeeManagementApi\EmployeeManagementApi.csproj --launch-profile https
```

The application applies HTTPS redirection middleware. Use the HTTPS URL when TLS redirection is active.

In Development, the generated OpenAPI document is available at:

```text
http://localhost:5241/openapi/v1.json
https://localhost:7084/openapi/v1.json
```

There is no Swagger UI configuration in the current implementation.

## SQLite configuration and initialization

`appsettings.json` contains:

```json
{
  "ConnectionStrings": {
    "EmployeeDatabase": "Data Source=employee-management.db"
  }
}
```

`employee-management.db` is a relative SQLite path. It is resolved from the process working directory, so launching from the API project directory normally creates or opens the database there. Launching with `dotnet run --project` from another directory may place the database in that working directory instead. The existing database should therefore be kept together with the API process working directory.

On every startup, `Program.cs` calls `Database.MigrateAsync()`. The API therefore:

- creates the database if it does not exist;
- applies all pending EF Core migrations; and
- starts before the application begins accepting requests.

The initial migration creates:

| Table | Columns |
|---|---|
| `Departments` | `Id` INTEGER primary key/autoincrement, `Name` TEXT(100), unique index on `Name` |
| `Employees` | `Id` INTEGER primary key/autoincrement, `FirstName` TEXT(100), `LastName` TEXT(100), `Email` TEXT(254), `HireDate` TEXT, `DepartmentId` INTEGER |

`Employees.DepartmentId` is a foreign key to `Departments.Id` with `Restrict` delete behavior, and `Employees.Email` has a unique index. The API does not seed any departments or employees.

## Response conventions

- Successful JSON fields use the DTO property names shown below.
- `POST` returns `201 Created` and a `Location` header.
- `PUT` returns `200 OK`.
- `DELETE` returns `204 No Content` with no response body.
- Missing integer route IDs return `404 Not Found`. The 404 actions in these controllers do not supply a custom response body.
- Data validation failures from `[ApiController]` model binding normally use `400 Bad Request` with an RFC 7807/problem+json response.
- Custom action failures use JSON bodies such as `{"message":"..."}` for `400 Bad Request` and `409 Conflict`.
- Unhandled exceptions are mapped to `500 Internal Server Error` with:

```json
{
  "title": "An unexpected error occurred.",
  "status": 500
}
```

Date values use `YYYY-MM-DD` format via `DateOnly`.

## Endpoints

### Departments

| Method | Route | Success | Other responses |
|---|---|---:|---|
| `GET` | `/api/departments` | `200` array | - |
| `GET` | `/api/departments/{id}` | `200` object | `404` |
| `POST` | `/api/departments` | `201` object | `400`, `409` |
| `PUT` | `/api/departments/{id}` | `200` object | `404`, `409`, and model validation `400` |
| `DELETE` | `/api/departments/{id}` | `204` | `404`, `409` |

Department response:

```json
{
  "id": 1,
  "name": "Engineering",
  "employeeCount": 2
}
```

Create/update request:

```json
{
  "name": "Engineering"
}
```

Validation rules:

- `name` is required.
- `name` length is between 1 and 100 characters.
- Leading and trailing whitespace is trimmed before saving.
- Names are checked for duplicates case-insensitively.

Duplicate name:

```json
{
  "message": "A department with this name already exists."
}
```

Status `409 Conflict`.

A department cannot be deleted while it has employees:

```json
{
  "message": "The department cannot be deleted because it has employees."
}
```

Status `409 Conflict`.

### Employees

| Method | Route | Success | Other responses |
|---|---|---:|---|
| `GET` | `/api/employees` | `200` array | - |
| `GET` | `/api/employees/{id}` | `200` object | `404` |
| `POST` | `/api/employees` | `201` object | `400`, `409` |
| `PUT` | `/api/employees/{id}` | `200` object | `404`, `400`, `409` |
| `DELETE` | `/api/employees/{id}` | `204` | `404` |

Employee response:

```json
{
  "id": 1,
  "firstName": "Ada",
  "lastName": "Lovelace",
  "email": "ada@example.com",
  "hireDate": "2026-01-15",
  "departmentId": 1,
  "departmentName": "Engineering"
}
```

Create/update request:

```json
{
  "firstName": "Ada",
  "lastName": "Lovelace",
  "email": "ada@example.com",
  "hireDate": "2026-01-15",
  "departmentId": 1
}
```

Validation rules:

- `firstName` and `lastName` are required, trimmed before saving, and limited to 1–100 characters.
- `email` is required, must look like an email address, and is limited to 254 characters.
- Email uniqueness is checked case-insensitively after trimming.
- `hireDate` is required and must not be `0001-01-01` or later than the server's current UTC date.
- `departmentId` must be at least `1` and must reference an existing department.

Invalid future/default hire date:

```json
{
  "message": "HireDate must be a valid date that is not in the future."
}
```

Unknown department:

```json
{
  "message": "DepartmentId does not reference an existing department."
}
```

Duplicate email:

```json
{
  "message": "An employee with this email already exists."
}
```

Model validation can produce a standard problem-details shape rather than these custom messages, for example:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": [
      "The Email field is not a valid e-mail address."
    ]
  }
}
```

The exact problem-details fields and validation text can vary slightly with runtime and request payload.

## Practical curl examples

The examples use Windows PowerShell and `curl.exe` (to avoid `curl` being resolved to the PowerShell alias). Set the base URL once:

```powershell
$baseUrl = "http://localhost:5241"
```

If using HTTPS, use `$baseUrl = "https://localhost:7084"`.

### Department CRUD

Create:

```powershell
curl.exe -X POST "$baseUrl/api/departments" `
  -H "Content-Type: application/json" `
  -d '{\"name\":\"Engineering\"}'
```

List:

```powershell
curl.exe "$baseUrl/api/departments"
```

Get department `1`:

```powershell
curl.exe "$baseUrl/api/departments/1"
```

Update department `1`:

```powershell
curl.exe -X PUT "$baseUrl/api/departments/1" `
  -H "Content-Type: application/json" `
  -d '{\"name\":\"Platform Engineering\"}'
```

Delete department `1`:

```powershell
curl.exe -X DELETE "$baseUrl/api/departments/1"
```

Delete is successful only after that department has no employees.

### Employee CRUD

Create an employee in department `1`:

```powershell
curl.exe -X POST "$baseUrl/api/employees" `
  -H "Content-Type: application/json" `
  -d '{\"firstName\":\"Ada\",\"lastName\":\"Lovelace\",\"email\":\"ada@example.com\",\"hireDate\":\"2026-01-15\",\"departmentId\":1}'
```

List:

```powershell
curl.exe "$baseUrl/api/employees"
```

Get employee `1`:

```powershell
curl.exe "$baseUrl/api/employees/1"
```

Update employee `1`:

```powershell
curl.exe -X PUT "$baseUrl/api/employees/1" `
  -H "Content-Type: application/json" `
  -d '{\"firstName\":\"Ada\",\"lastName\":\"Byron\",\"email\":\"ada@example.com\",\"hireDate\":\"2026-01-15\",\"departmentId\":1}'
```

Delete employee `1`:

```powershell
curl.exe -X DELETE "$baseUrl/api/employees/1"
```

## Tests

Run the employee service unit tests from the repository root:

```powershell
dotnet test .\dotnet\EmployeeManagementApi.Tests\EmployeeManagementApi.Tests.csproj
```

The tests use an in-memory SQLite database and cover employee creation/update, validation, duplicate email handling, invalid departments, and missing employees.

## Observable caveats

- The API trims department names and employee names/email values on create and update.
- Department and employee duplicate checks are case-insensitive in application code. Database unique indexes are also present, although SQLite index comparison behavior and database constraint timing are not rewritten by this API.
- Updating a department or employee to the same value is allowed because duplicate checks exclude the current entity ID.
- The department delete endpoint rejects a department before EF Core can encounter the restricted employee foreign key.
- Missing departments/employees return an empty 404 body in the current controller implementations.
- Startup migration failure prevents the app from starting.
