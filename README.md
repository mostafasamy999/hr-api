# HrApi — How to Use the APIs

A small HR (employees) API built with **ASP.NET Core / .NET 10**.
All endpoints use **controllers**:

| Resource | Base URL | Code |
|---|---|---|
| Employees | `/api/employees` | [Controllers/EmployeesController.cs](Controllers/EmployeesController.cs) |
| Departments | `/api/departments` | [Controllers/DepartmentsController.cs](Controllers/DepartmentsController.cs) |

Data is kept **in memory** (4 seeded employees), so every restart resets it.

---

## 1. Run it

```bash
git clone https://github.com/mostafasamy999/hr-api.git
cd /Users/mostafasamy/learn/hr-api
dotnet run
```

The API listens at **http://localhost:5206**. Press `Ctrl+C` to stop it.

---

## 2. Endpoints

Base URL: `http://localhost:5206`

### Employees

| Method | URL |
|---|---|
| GET | `/api/employees` |
| GET | `/api/employees/{id}` |
| POST | `/api/employees` |
| PUT | `/api/employees/{id}` |
| DELETE | `/api/employees/{id}` |
| POST | `/api/employees/{id}/promote` |
| POST | `/api/employees/{id}/transfer` |
| GET | `/api/employees/whoami` |
| GET | `/api/employees/boom` |

### Departments

| Method | URL | Notes |
|---|---|---|
| GET | `/api/departments` | includes `employeeCount` |
| GET | `/api/departments/{id}` | |
| POST | `/api/departments` | 409 if the name is already used |
| PUT | `/api/departments/{id}` | 409 if the name is already used |
| DELETE | `/api/departments/{id}` | 409 if the department still has employees |
