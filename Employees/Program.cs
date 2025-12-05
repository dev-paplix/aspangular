using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Employees.Data;
using Employees.Repositories;
using Employees.Controllers.MVC;
using Employees.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllersWithViews(options =>
{
    // Add custom model binder provider
    options.ModelBinderProviders.Insert(0, new Employees.ModelBinders.EmployeeFilterModelBinderProvider());
})
.AddXmlSerializerFormatters(); // Enable XML content negotiation

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Employee Management API",
        Version = "v1",
        Description = "RESTful API for Employee Management System"
    });
});

// Add session support for MVC
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".EmployeeManagement.Session";
});

// Add distributed memory cache for session
builder.Services.AddDistributedMemoryCache();

// Add HTTP Context Accessor for accessing HttpContext in services
builder.Services.AddHttpContextAccessor();

// Configure SQLite database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register repositories (Dependency Injection - Scoped per request)
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Register application state service (Singleton - application lifetime)
builder.Services.AddSingleton<ApplicationStateService>();

// Add logging
builder.Services.AddLogging(logging =>
{
    logging.AddConsole();
    logging.AddDebug();
});

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"] ?? "YourSuperSecretKeyForJWTTokenGeneration123456");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"] ?? "EmployeeManagementAPI",
        ValidAudience = jwtSettings["Audience"] ?? "EmployeeManagementClient",
        IssuerSigningKey = new SymmetricSecurityKey(key)
    };
});

builder.Services.AddAuthorization();

// Configure CORS for frontend access
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:4200", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Create database and apply migrations
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.EnsureCreated();
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Add custom request tracking middleware
app.UseRequestTracking();

app.UseRouting();

app.UseCors("AllowFrontend");

app.UseSession();  // Enable session middleware

app.UseAuthentication();
app.UseAuthorization();

// Map MVC routes with custom routes and constraints
app.MapControllerRoute(
    name: "employeeByDept",
    pattern: "employees/dept/{department}",
    defaults: new { controller = "Employees", action = "Index" });

app.MapControllerRoute(
    name: "employeeDetails",
    pattern: "employee/{id:int}/details",
    defaults: new { controller = "Employees", action = "Details" },
    constraints: new { id = new Microsoft.AspNetCore.Routing.Constraints.RangeRouteConstraint(1, 999999) });

app.MapControllerRoute(
    name: "employeeByYear",
    pattern: "employees/hired/{year:int}",
    defaults: new { controller = "Employees", action = "Index" },
    constraints: new { year = new Microsoft.AspNetCore.Routing.Constraints.RangeRouteConstraint(2000, 2100) });

app.MapControllerRoute(
    name: "api",
    pattern: "api/{controller}/{action}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
