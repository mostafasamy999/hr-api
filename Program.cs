using HrApi.Data;
using HrApi.Filters;
using HrApi.Repositories;
using HrApi.Services;
using HrApi.UseCases.Transfer;
using HrApi.clock;
using Microsoft.EntityFrameworkCore;

// ============================================================
// Program.cs has two phases:
//   1. builder.Services... -> register SERVICES (Dependency Injection container)
//   2. app.Use... / app.Map... -> build the request PIPELINE (middleware, in order)
// ============================================================

var builder = WebApplication.CreateBuilder(args);

// ---------- 1. SERVICES ----------
builder.Services.AddControllers(o => o.Filters.AddService<ApiKeyFilter>());   // finds every class that inherits ControllerBase
                                                                              // + API key check on EVERY controller action
builder.Services.AddOpenApi();                 // generates /openapi/v1.json describing the API
builder.Services.AddProblemDetails();          // standard JSON shape for errors

// EF Core + Postgres. AddDbContext registers AppDbContext as SCOPED (one per HTTP request).
// The connection string comes from "ConnectionStrings:Hr" in appsettings.Development.json.
// Missing? Fail at startup with a clear message, not later on the first request.
var hrConnectionString = builder.Configuration.GetConnectionString("Hr")
    ?? throw new InvalidOperationException("Connection string 'Hr' is missing from appsettings.");
builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(hrConnectionString)
    .UseSnakeCaseNamingConvention());          // Employees -> employees, DepartmentId -> department_id

// DI lifetimes:
//   AddSingleton -> ONE instance for the whole app        (stateless, thread-safe helpers like the clock)
//   AddScoped    -> one instance PER HTTP REQUEST          (AppDbContext and everything that uses it)
//   AddTransient -> a NEW instance every time it's injected (small stateless helpers)
// RULE: a Singleton must never depend on a Scoped service ("captive dependency").
builder.Services.AddSingleton<IClock,ClockImplementation>();
// SCOPED, not singleton: EfEmployeeService uses AppDbContext (scoped).
builder.Services.AddScoped<IEmployeeService, EfEmployeeService>();
builder.Services.AddScoped<EfDepartmentService>();
// ONE department service instance PER REQUEST, exposed through TWO interfaces (ISP):
//   IDepartmentService -> full CRUD (DepartmentsController)
//   IDepartmentLookup  -> only "does it exist?" (EmployeesController)
builder.Services.AddScoped<IDepartmentService>(sp => sp.GetRequiredService<EfDepartmentService>());
builder.Services.AddScoped<IDepartmentLookup>(sp => sp.GetRequiredService<EfDepartmentService>());
// Repositories + unit of work wrap the Scoped AppDbContext, so they (and the use case) are Scoped too.
// All of them get the SAME AppDbContext inside one request -> the unit of work saves what the repositories loaded.
builder.Services.AddScoped<IEmployeeRepository, EfEmployeeRepository>();
builder.Services.AddScoped<IDepartmentRepository, EfDepartmentRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
// Use case: depends only on the repositories + unit of work above.
builder.Services.AddScoped<TransferEmployeeUseCase>();
builder.Services.AddScoped<TimingFilter>();    // needed for [ServiceFilter(typeof(TimingFilter))]
builder.Services.AddScoped<ApiKeyFilter>();    // AddService<ApiKeyFilter> asks DI for it -> must be registered

var app = builder.Build();

// ---------- 2. PIPELINE (order matters: each request flows top -> bottom) ----------
app.UseExceptionHandler();                     // unhandled exception -> 500 ProblemDetails (no stack trace leak)
app.UseStatusCodePages();                      // empty 404/405... -> ProblemDetails body

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                          // GET /openapi/v1.json
}

// app.UseHttpsRedirection();                  // enable when you run with the https profile
app.UseAuthorization();

app.MapControllers();                          // CONTROLLERS: connect [Route]/[HttpGet]... to URLs  -> /api/employees, /api/departments

app.Run();
