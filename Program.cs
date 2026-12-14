using HrApi.Filters;
using HrApi.Repositories;
using HrApi.Services;
using HrApi.UseCases.Transfer;
using HrApi.clock;

// ============================================================
// Program.cs has two phases:
//   1. builder.Services... -> register SERVICES (Dependency Injection container)
//   2. app.Use... / app.Map... -> build the request PIPELINE (middleware, in order)
// ============================================================

var builder = WebApplication.CreateBuilder(args);

// ---------- 1. SERVICES ----------
builder.Services.AddControllers();             // finds every class that inherits ControllerBase
builder.Services.AddOpenApi();                 // generates /openapi/v1.json describing the API
builder.Services.AddProblemDetails();          // standard JSON shape for errors

// DI lifetimes:
//   AddSingleton -> ONE instance for the whole app        (our in-memory "DB" must survive between requests)
//   AddScoped    -> one instance PER HTTP REQUEST          (typical for EF Core DbContext / real services)
//   AddTransient -> a NEW instance every time it's injected (small stateless helpers)
builder.Services.AddSingleton<HrDataStore>();  // the shared in-memory "DB" (one for the whole app)
builder.Services.AddSingleton<IClock,ClockImplementation>();
builder.Services.AddSingleton<IEmployeeService, InMemoryEmployeeService>();
builder.Services.AddSingleton<InMemoryDepartmentService>();
// ONE department service instance, exposed through TWO interfaces (ISP):
//   IDepartmentService -> full CRUD (DepartmentsController)
//   IDepartmentLookup  -> only "does it exist?" (EmployeesController)
builder.Services.AddSingleton<IDepartmentService>(sp => sp.GetRequiredService<InMemoryDepartmentService>());
builder.Services.AddSingleton<IDepartmentLookup>(sp => sp.GetRequiredService<InMemoryDepartmentService>());
// Repositories + unit of work: stateless wrappers around the singleton store -> Singleton is safe.
// With EF Core they wrap a Scoped DbContext, so they (and the use case below) must become Scoped.
builder.Services.AddSingleton<IEmployeeRepository, InMemoryEmployeeRepository>();
builder.Services.AddSingleton<IDepartmentRepository, InMemoryDepartmentRepository>();
builder.Services.AddSingleton<IUnitOfWork, InMemoryUnitOfWork>();
// Use case: depends only on the repositories + unit of work above.
builder.Services.AddSingleton<TransferEmployeeUseCase>();
builder.Services.AddScoped<TimingFilter>();    // needed for [ServiceFilter(typeof(TimingFilter))]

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
