# Advanced ASP.NET Core MVC Features Guide

This document covers advanced features added to the Employee Management System, including:
- Advanced ViewModels
- Data Filtering in Controllers
- Custom Routing & Route Constraints
- Session & Application State Management
- Custom Model Binding
- Enhanced Repository Pattern with EF Core
- Dependency Injection Patterns
- RESTful Web API Best Practices
- Attribute Routing
- AJAX Integration
- Hands-On Labs

---

## Table of Contents

1. [Advanced ViewModel Classes](#advanced-viewmodel-classes)
2. [Data Filtering in Controllers](#data-filtering-in-controllers)
3. [Routing Mechanism](#routing-mechanism)
4. [Custom Routes & Constraints](#custom-routes--constraints)
5. [Session & Application State](#session--application-state)
6. [Custom Model Binding](#custom-model-binding)
7. [Repository Pattern with EF Core](#repository-pattern-with-ef-core)
8. [Dependency Injection in MVC](#dependency-injection-in-mvc)
9. [Web API Fundamentals](#web-api-fundamentals)
10. [RESTful Services & Content Negotiation](#restful-services--content-negotiation)
11. [Attribute Routing](#attribute-routing)
12. [AJAX Calls to REST APIs](#ajax-calls-to-rest-apis)
13. [Hands-On Labs](#hands-on-labs)

---

## Advanced ViewModel Classes

### Overview

ViewModels are specialized classes designed for view rendering and data transfer. They differ from domain models by including view-specific properties and validation.

### File: `ViewModels/FilterViewModel.cs`

This file contains several advanced ViewModels for filtering, pagination, and dashboard display.

#### 1. EmployeeFilterViewModel

```csharp
public class EmployeeFilterViewModel
{
    public string? SearchTerm { get; set; }
    public string? Department { get; set; }
    public decimal? MinSalary { get; set; }
    public decimal? MaxSalary { get; set; }
    public DateTime? HireDateFrom { get; set; }
    public DateTime? HireDateTo { get; set; }
    public bool IncludeInactive { get; set; } = false;
    
    // Pagination
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    
    // Sorting
    public string SortBy { get; set; } = "LastName";
    public string SortOrder { get; set; } = "asc";
}
```

**Purpose**: Captures all filter criteria from the user interface
**Features**:
- Nullable properties for optional filters
- Default values for pagination and sorting
- Supports complex filtering scenarios

**Usage Example**:
```csharp
public async Task<IActionResult> Index(EmployeeFilterViewModel filter)
{
    var employees = await _repository.GetAllAsync();
    
    // Apply filter.SearchTerm, filter.Department, etc.
    if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
    {
        employees = employees.Where(e => e.FirstName.Contains(filter.SearchTerm));
    }
    
    return View(employees);
}
```

#### 2. PaginatedViewModel<T>

```csharp
public class PaginatedViewModel<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}
```

**Purpose**: Generic paginated list with metadata
**Features**:
- Calculated properties (TotalPages, HasNextPage, HasPreviousPage)
- Type-safe generic implementation
- Supports any entity type

**Usage**:
```csharp
var viewModel = new PaginatedViewModel<EmployeeViewModel>
{
    Items = employees.Take(10).ToList(),
    TotalCount = totalCount,
    PageNumber = 1,
    PageSize = 10
};
```

#### 3. DashboardViewModel

```csharp
public class DashboardViewModel
{
    public int TotalEmployees { get; set; }
    public int ActiveEmployees { get; set; }
    public int InactiveEmployees { get; set; }
    public decimal AverageSalary { get; set; }
    public decimal TotalSalaryExpense { get; set; }
    public Dictionary<string, int> EmployeesByDepartment { get; set; } = new();
    public List<Employee> RecentHires { get; set; } = new();
    public List<Employee> HighestPaidEmployees { get; set; } = new();
}
```

**Purpose**: Aggregated data for dashboard display
**Features**:
- Statistics and metrics
- Grouped data (by department)
- Top-N lists (recent hires, highest paid)

#### 4. SearchResultViewModel

```csharp
public class SearchResultViewModel
{
    public List<EmployeeViewModel> Results { get; set; } = new();
    public string SearchTerm { get; set; } = string.Empty;
    public int ResultCount { get; set; }
    public long SearchDurationMs { get; set; }
    public Dictionary<string, int> FacetsByDepartment { get; set; } = new();
}
```

**Purpose**: Search results with performance metrics and facets
**Features**:
- Performance tracking (SearchDurationMs)
- Faceted search (group counts)
- Original search term for display

---

## Data Filtering in Controllers

### Advanced Filtering Implementation

**File: `Controllers/MVC/AdvancedEmployeesController.cs`**

The Advanced Employees Controller demonstrates comprehensive filtering:

```csharp
private IEnumerable<Employee> ApplyFilters(
    IEnumerable<Employee> employees, 
    EmployeeFilterViewModel filter)
{
    // Text search
    if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
    {
        employees = employees.Where(e =>
            e.FirstName.Contains(filter.SearchTerm, StringComparison.OrdinalIgnoreCase) ||
            e.LastName.Contains(filter.SearchTerm, StringComparison.OrdinalIgnoreCase) ||
            e.Email.Contains(filter.SearchTerm, StringComparison.OrdinalIgnoreCase));
    }

    // Department filter
    if (!string.IsNullOrWhiteSpace(filter.Department))
    {
        employees = employees.Where(e => e.Department == filter.Department);
    }

    // Salary range
    if (filter.MinSalary.HasValue)
    {
        employees = employees.Where(e => e.Salary >= filter.MinSalary.Value);
    }

    if (filter.MaxSalary.HasValue)
    {
        employees = employees.Where(e => e.Salary <= filter.MaxSalary.Value);
    }

    // Date range
    if (filter.HireDateFrom.HasValue)
    {
        employees = employees.Where(e => e.HireDate >= filter.HireDateFrom.Value);
    }

    if (filter.HireDateTo.HasValue)
    {
        employees = employees.Where(e => e.HireDate <= filter.HireDateTo.Value);
    }

    // Status filter
    if (!filter.IncludeInactive)
    {
        employees = employees.Where(e => e.IsActive);
    }

    return employees;
}
```

### Dynamic Sorting

```csharp
private IEnumerable<Employee> ApplySorting(
    IEnumerable<Employee> employees, 
    string sortBy, 
    string sortOrder)
{
    return sortBy switch
    {
        "FirstName" => sortOrder == "desc" 
            ? employees.OrderByDescending(e => e.FirstName) 
            : employees.OrderBy(e => e.FirstName),
        "Email" => sortOrder == "desc" 
            ? employees.OrderByDescending(e => e.Email) 
            : employees.OrderBy(e => e.Email),
        "Department" => sortOrder == "desc" 
            ? employees.OrderByDescending(e => e.Department) 
            : employees.OrderBy(e => e.Department),
        "Salary" => sortOrder == "desc" 
            ? employees.OrderByDescending(e => e.Salary) 
            : employees.OrderBy(e => e.Salary),
        "HireDate" => sortOrder == "desc" 
            ? employees.OrderByDescending(e => e.HireDate) 
            : employees.OrderBy(e => e.HireDate),
        _ => sortOrder == "desc" 
            ? employees.OrderByDescending(e => e.LastName) 
            : employees.OrderBy(e => e.LastName)
    };
}
```

### Pagination

```csharp
var paginated = employees
    .Skip((filter.PageNumber - 1) * filter.PageSize)
    .Take(filter.PageSize)
    .ToList();
```

### Complete Filter Pipeline

```csharp
public async Task<IActionResult> Index(EmployeeFilterViewModel filter)
{
    var employees = await _repository.GetAllAsync();
    
    // Step 1: Apply filters
    employees = ApplyFilters(employees, filter);
    
    // Step 2: Apply sorting
    employees = ApplySorting(employees, filter.SortBy, filter.SortOrder);
    
    // Step 3: Get total count
    var totalCount = employees.Count();
    
    // Step 4: Apply pagination
    var paginated = employees
        .Skip((filter.PageNumber - 1) * filter.PageSize)
        .Take(filter.PageSize)
        .ToList();
    
    var viewModel = new PaginatedViewModel<EmployeeViewModel>
    {
        Items = paginated.Select(MapToViewModel).ToList(),
        TotalCount = totalCount,
        PageNumber = filter.PageNumber,
        PageSize = filter.PageSize
    };
    
    return View(viewModel);
}
```

---

## Routing Mechanism

### How ASP.NET Core Routing Works

1. **Request arrives** at the server
2. **Routing middleware** matches URL to route pattern
3. **Controller and Action** are determined
4. **Model binding** maps route/query parameters to action parameters
5. **Action executes** and returns result
6. **View or JSON** is rendered to response

### Default Route Configuration

**File: `Program.cs`**

```csharp
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

**Pattern Breakdown**:
- `{controller=Home}`: Controller name (default: Home)
- `{action=Index}`: Action name (default: Index)
- `{id?}`: Optional ID parameter

**URL Examples**:
| URL | Controller | Action | id |
|-----|------------|--------|-----|
| `/` | Home | Index | null |
| `/Employees` | Employees | Index | null |
| `/Employees/Details` | Employees | Details | null |
| `/Employees/Details/5` | Employees | Details | 5 |
| `/Account/Login` | Account | Login | null |

---

## Custom Routes & Constraints

### Custom Route Definitions

**File: `Program.cs`**

```csharp
// Route for employees by department
app.MapControllerRoute(
    name: "employeeByDept",
    pattern: "employees/dept/{department}",
    defaults: new { controller = "Employees", action = "Index" });

// Route with integer constraint and range validation
app.MapControllerRoute(
    name: "employeeDetails",
    pattern: "employee/{id:int}/details",
    defaults: new { controller = "Employees", action = "Details" },
    constraints: new { id = new RangeRouteConstraint(1, 999999) });

// Route for employees hired in specific year
app.MapControllerRoute(
    name: "employeeByYear",
    pattern: "employees/hired/{year:int}",
    defaults: new { controller = "Employees", action = "Index" },
    constraints: new { year = new RangeRouteConstraint(2000, 2100) });
```

### Route Examples

| Custom URL | Mapped To |
|------------|-----------|
| `/employees/dept/IT` | Employees/Index?department=IT |
| `/employee/5/details` | Employees/Details/5 |
| `/employees/hired/2024` | Employees/Index?year=2024 |

### Route Constraints

Built-in constraints:
- `:int` - Integer values only
- `:bool` - Boolean values
- `:datetime` - DateTime values
- `:decimal` - Decimal values
- `:guid` - GUID values
- `:alpha` - Alphabetic characters
- `:length(min,max)` - String length
- `:min(value)` - Minimum value
- `:max(value)` - Maximum value
- `:range(min,max)` - Value range

**Example**:
```csharp
[Route("employees/{id:int:min(1)}")]
public IActionResult Details(int id)
{
    // id is guaranteed to be >= 1
}
```

---

## Session & Application State

### Session State

Session state stores user-specific data between HTTP requests.

**Configuration in Program.cs**:

```csharp
// Add distributed memory cache
builder.Services.AddDistributedMemoryCache();

// Configure session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".EmployeeManagement.Session";
});

// Enable session middleware
app.UseSession();
```

### Using Session in Controllers

**File: `Controllers/MVC/DashboardController.cs`**

```csharp
public async Task<IActionResult> Index()
{
    // Read from session
    var sessionKey = "DashboardViews";
    var currentViews = HttpContext.Session.GetInt32(sessionKey) ?? 0;
    
    // Write to session
    HttpContext.Session.SetInt32(sessionKey, currentViews + 1);
    ViewBag.PageViews = currentViews + 1;
    
    return View();
}
```

### Session Methods

```csharp
// Set values
HttpContext.Session.SetString("Username", "john");
HttpContext.Session.SetInt32("UserId", 123);

// Get values
string username = HttpContext.Session.GetString("Username");
int? userId = HttpContext.Session.GetInt32("UserId");

// Remove value
HttpContext.Session.Remove("Username");

// Clear all session data
HttpContext.Session.Clear();
```

### Session in Account Controller

**File: `Controllers/MVC/AccountController.cs`**

```csharp
[HttpPost]
public async Task<IActionResult> Login(LoginViewModel model)
{
    var user = await _userRepository.GetByUsernameAsync(model.Username);
    
    if (user != null && BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
    {
        // Store user info in session
        HttpContext.Session.SetString("UserId", user.Id.ToString());
        HttpContext.Session.SetString("Username", user.Username);
        HttpContext.Session.SetString("UserRole", user.Role.ToString());
        
        return RedirectToAction("Index", "Home");
    }
    
    return View(model);
}

public IActionResult Logout()
{
    HttpContext.Session.Clear();
    return RedirectToAction("Index", "Home");
}
```

### Application State

Application state stores data shared across all users and sessions.

**File: `Controllers/MVC/DashboardController.cs`**

```csharp
public class ApplicationStateService
{
    private int _totalRequests = 0;
    private readonly object _lock = new object();

    public int TotalRequests
    {
        get
        {
            lock (_lock)
            {
                return _totalRequests;
            }
        }
    }

    public void IncrementRequests()
    {
        lock (_lock)
        {
            _totalRequests++;
        }
    }
}
```

**Registration in Program.cs**:

```csharp
// Singleton - lives for application lifetime
builder.Services.AddSingleton<ApplicationStateService>();
```

**Usage in Controller**:

```csharp
public class DashboardController : Controller
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public DashboardController(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public IActionResult Index()
    {
        var appState = _httpContextAccessor.HttpContext?.RequestServices
            .GetService<ApplicationStateService>();
            
        ViewBag.TotalAppRequests = appState?.TotalRequests ?? 0;
        
        return View();
    }
}
```

**Usage in Middleware**:

```csharp
public async Task InvokeAsync(HttpContext context, ApplicationStateService appState)
{
    appState.IncrementRequests();
    await _next(context);
}
```

---

## Custom Model Binding

### What is Model Binding?

Model binding automatically maps HTTP request data to action method parameters.

**Sources**:
1. Form values (POST data)
2. Route values (`/employee/5` → id=5)
3. Query strings (`?name=john` → name="john")
4. Request headers
5. Request body (JSON, XML)

### Custom Model Binder

**File: `ModelBinders/EmployeeFilterModelBinder.cs`**

```csharp
public class EmployeeFilterModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        if (bindingContext == null)
        {
            throw new ArgumentNullException(nameof(bindingContext));
        }

        var model = new EmployeeFilterViewModel();

        // Bind SearchTerm
        var searchTermValue = bindingContext.ValueProvider.GetValue("searchTerm");
        if (searchTermValue != ValueProviderResult.None)
        {
            model.SearchTerm = searchTermValue.FirstValue;
        }

        // Bind MinSalary with validation
        var minSalaryValue = bindingContext.ValueProvider.GetValue("minSalary");
        if (minSalaryValue != ValueProviderResult.None && 
            decimal.TryParse(minSalaryValue.FirstValue, out var minSalary))
        {
            model.MinSalary = minSalary >= 0 ? minSalary : null;
        }

        // Bind PageSize with constraints (5-100)
        var pageSizeValue = bindingContext.ValueProvider.GetValue("pageSize");
        if (pageSizeValue != ValueProviderResult.None && 
            int.TryParse(pageSizeValue.FirstValue, out var pageSize))
        {
            model.PageSize = Math.Max(5, Math.Min(100, pageSize));
        }

        // Bind SortBy with validation against allowed fields
        var sortByValue = bindingContext.ValueProvider.GetValue("sortBy");
        if (sortByValue != ValueProviderResult.None)
        {
            var allowedSortFields = new[] { "FirstName", "LastName", "Email", "Department", "Salary", "HireDate" };
            var sortBy = sortByValue.FirstValue ?? "LastName";
            model.SortBy = allowedSortFields.Contains(sortBy) ? sortBy : "LastName";
        }

        bindingContext.Result = ModelBindingResult.Success(model);
        return Task.CompletedTask;
    }
}
```

### Custom Model Binder Provider

```csharp
public class EmployeeFilterModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        if (context.Metadata.ModelType == typeof(EmployeeFilterViewModel))
        {
            return new EmployeeFilterModelBinder();
        }

        return null;
    }
}
```

### Registration in Program.cs

```csharp
builder.Services.AddControllersWithViews(options =>
{
    // Add custom model binder provider
    options.ModelBinderProviders.Insert(0, new EmployeeFilterModelBinderProvider());
});
```

### Using Custom Model Binder

```csharp
public async Task<IActionResult> Index(
    [ModelBinder(typeof(EmployeeFilterModelBinder))] 
    EmployeeFilterViewModel filter)
{
    // filter is already populated and validated
    var employees = await _repository.GetAllAsync();
    employees = ApplyFilters(employees, filter);
    
    return View(employees);
}
```

**Benefits**:
- Centralized validation logic
- Automatic constraint enforcement (e.g., PageSize 5-100)
- Whitelist validation (e.g., allowed sort fields)
- Default value assignment
- Type conversion with error handling

---

## Repository Pattern with EF Core

### Enhanced Repository Pattern

The repository pattern provides an abstraction layer between the data access logic and business logic.

**Benefits**:
1. Separation of Concerns
2. Testability (easy mocking)
3. Centralized data access logic
4. Flexibility to change data source

### Repository Interface

**File: `Repositories/IEmployeeRepository.cs`**

```csharp
public interface IEmployeeRepository
{
    // Basic CRUD
    Task<IEnumerable<Employee>> GetAllAsync(bool includeInactive = false);
    Task<Employee?> GetByIdAsync(int id);
    Task<Employee> CreateAsync(Employee employee);
    Task<Employee> UpdateAsync(Employee employee);
    Task<bool> DeleteAsync(int id);
    
    // Queries
    Task<IEnumerable<Employee>> SearchAsync(string searchTerm);
    Task<IEnumerable<Employee>> GetByDepartmentAsync(string department);
    Task<IEnumerable<Employee>> GetActiveEmployeesAsync();
    
    // Validation
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<bool> ExistsAsync(int id);
    
    // Aggregation
    Task<IEnumerable<string>> GetDepartmentsAsync();
}
```

### Repository Implementation

**File: `Repositories/EmployeeRepository.cs`**

```csharp
public class EmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _context;

    public EmployeeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Employee>> GetAllAsync(bool includeInactive = false)
    {
        var query = _context.Employees.AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(e => e.IsActive);
        }

        return await query
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .ToListAsync();
    }

    public async Task<Employee> CreateAsync(Employee employee)
    {
        employee.CreatedAt = DateTime.UtcNow;
        employee.IsActive = true;

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        return employee;
    }

    public async Task<IEnumerable<string>> GetDepartmentsAsync()
    {
        return await _context.Employees
            .Where(e => e.IsActive)
            .Select(e => e.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();
    }
}
```

### Advanced EF Core Techniques

#### 1. Efficient Querying

```csharp
// AsNoTracking for read-only queries (better performance)
public async Task<IEnumerable<Employee>> GetAllAsync()
{
    return await _context.Employees
        .AsNoTracking()
        .Where(e => e.IsActive)
        .ToListAsync();
}
```

#### 2. Include Related Data

```csharp
// Load related entities
public async Task<Employee?> GetByIdWithDetailsAsync(int id)
{
    return await _context.Employees
        .Include(e => e.Department)  // If navigation property exists
        .Include(e => e.Projects)     // If navigation property exists
        .FirstOrDefaultAsync(e => e.Id == id);
}
```

#### 3. Projection

```csharp
// Project to DTO for better performance
public async Task<IEnumerable<EmployeeSummaryDto>> GetSummariesAsync()
{
    return await _context.Employees
        .Select(e => new EmployeeSummaryDto
        {
            Id = e.Id,
            Name = $"{e.FirstName} {e.LastName}",
            Department = e.Department
        })
        .ToListAsync();
}
```

#### 4. Pagination in Repository

```csharp
public async Task<PaginatedResult<Employee>> GetPagedAsync(int pageNumber, int pageSize)
{
    var query = _context.Employees.Where(e => e.IsActive);
    
    var totalCount = await query.CountAsync();
    
    var items = await query
        .OrderBy(e => e.LastName)
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();
    
    return new PaginatedResult<Employee>
    {
        Items = items,
        TotalCount = totalCount,
        PageNumber = pageNumber,
        PageSize = pageSize
    };
}
```

---

## Dependency Injection in MVC

### Service Lifetimes

ASP.NET Core supports three service lifetimes:

1. **Transient**: Created each time requested
2. **Scoped**: Created once per HTTP request
3. **Singleton**: Created once for application lifetime

### Registration in Program.cs

```csharp
// Scoped - new instance per HTTP request
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Singleton - single instance for app lifetime
builder.Services.AddSingleton<ApplicationStateService>();

// Transient - new instance every time
builder.Services.AddTransient<IEmailService, EmailService>();

// Built-in services
builder.Services.AddHttpContextAccessor();
builder.Services.AddLogging();
```

### Constructor Injection

**Most common pattern**:

```csharp
public class EmployeesController : Controller
{
    private readonly IEmployeeRepository _repository;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(
        IEmployeeRepository repository,
        ILogger<EmployeesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        _logger.LogInformation("Loading employee list");
        var employees = await _repository.GetAllAsync();
        return View(employees);
    }
}
```

### Multiple Services

```csharp
public class DashboardController : Controller
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        IHttpContextAccessor httpContextAccessor,
        ILogger<DashboardController> logger)
    {
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }
}
```

### Service Locator Pattern (Anti-pattern - avoid)

```csharp
// DON'T DO THIS - breaks testability
public IActionResult Bad()
{
    var repository = HttpContext.RequestServices.GetService<IEmployeeRepository>();
    return View();
}
```

### Action Injection (alternative)

```csharp
public IActionResult Index([FromServices] IEmployeeRepository repository)
{
    var employees = repository.GetAllAsync().Result;
    return View(employees);
}
```

**Note**: Constructor injection is preferred over action injection.

---

## Web API Fundamentals

### RESTful API Controller

**File: `Controllers/API/EmployeesApiController.cs`**

```csharp
[ApiController]
[Route("api/v1/employees")]
[Produces("application/json", "application/xml")]
public class EmployeesApiController : ControllerBase
{
    private readonly IEmployeeRepository _repository;

    public EmployeesApiController(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<EmployeeViewModel>>>> GetEmployees()
    {
        var employees = await _repository.GetAllAsync();
        
        return Ok(new ApiResponse<List<EmployeeViewModel>>
        {
            Success = true,
            Data = employees.Select(MapToViewModel).ToList(),
            Message = "Employees retrieved successfully",
            Timestamp = DateTime.UtcNow
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<EmployeeViewModel>>> GetEmployee(int id)
    {
        var employee = await _repository.GetByIdAsync(id);
        
        if (employee == null)
        {
            return NotFound(new ApiResponse<EmployeeViewModel>
            {
                Success = false,
                Message = $"Employee with ID {id} not found",
                Timestamp = DateTime.UtcNow
            });
        }

        return Ok(new ApiResponse<EmployeeViewModel>
        {
            Success = true,
            Data = MapToViewModel(employee),
            Timestamp = DateTime.UtcNow
        });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<EmployeeViewModel>>> CreateEmployee(
        [FromBody] EmployeeViewModel dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ApiResponse<EmployeeViewModel>
            {
                Success = false,
                Message = "Validation failed",
                Errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList()
            });
        }

        var employee = MapToEntity(dto);
        var created = await _repository.CreateAsync(employee);

        return CreatedAtRoute("GetEmployeeById", 
            new { id = created.Id }, 
            new ApiResponse<EmployeeViewModel>
            {
                Success = true,
                Data = MapToViewModel(created),
                Message = "Employee created successfully"
            });
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<EmployeeViewModel>>> UpdateEmployee(
        int id, 
        [FromBody] EmployeeViewModel dto)
    {
        if (id != dto.Id)
        {
            return BadRequest(new ApiResponse<EmployeeViewModel>
            {
                Success = false,
                Message = "ID mismatch"
            });
        }

        var employee = MapToEntity(dto);
        var updated = await _repository.UpdateAsync(employee);

        return Ok(new ApiResponse<EmployeeViewModel>
        {
            Success = true,
            Data = MapToViewModel(updated),
            Message = "Employee updated successfully"
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteEmployee(int id)
    {
        var result = await _repository.DeleteAsync(id);
        
        if (!result)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = $"Employee with ID {id} not found"
            });
        }

        return Ok(new ApiResponse<object>
        {
            Success = true,
            Message = "Employee deleted successfully"
        });
    }
}
```

### API Response Wrapper

```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string>? Errors { get; set; }
    public DateTime Timestamp { get; set; }
    public long? Duration { get; set; }
    public Dictionary<string, string>? Links { get; set; }
}
```

**Benefits**:
- Consistent response format
- Success/failure indication
- Error messages collection
- Timestamp for debugging
- HATEOAS links

---

## RESTful Services & Content Negotiation

### HTTP Methods and Their Meanings

| HTTP Method | Purpose | Idempotent | Safe |
|-------------|---------|------------|------|
| GET | Retrieve resource | Yes | Yes |
| POST | Create resource | No | No |
| PUT | Update/Replace resource | Yes | No |
| PATCH | Partial update | No | No |
| DELETE | Delete resource | Yes | No |

### RESTful URL Design

**Good**:
```
GET    /api/v1/employees           - List all employees
GET    /api/v1/employees/5         - Get employee #5
POST   /api/v1/employees           - Create new employee
PUT    /api/v1/employees/5         - Update employee #5
PATCH  /api/v1/employees/5         - Partial update #5
DELETE /api/v1/employees/5         - Delete employee #5
GET    /api/v1/employees/search?term=john  - Search employees
GET    /api/v1/employees/department/IT     - Get by department
```

**Bad**:
```
GET  /api/getEmployees
POST /api/createEmployee
GET  /api/employee?id=5&action=delete
```

### Content Negotiation

Client specifies desired format via `Accept` header:

```http
Accept: application/json
Accept: application/xml
Accept: text/csv
```

**Enable XML Support in Program.cs**:

```csharp
builder.Services.AddControllersWithViews()
    .AddXmlSerializerFormatters();  // Enable XML
```

**Controller Declaration**:

```csharp
[ApiController]
[Produces("application/json", "application/xml")]
public class EmployeesApiController : ControllerBase
{
    // Actions here
}
```

**Response Examples**:

**JSON Response**:
```json
{
  "success": true,
  "data": {
    "id": 1,
    "firstName": "John",
    "lastName": "Doe",
    "email": "john.doe@company.com"
  },
  "message": "Employee retrieved successfully",
  "timestamp": "2024-12-03T10:30:00Z"
}
```

**XML Response**:
```xml
<ApiResponse>
  <Success>true</Success>
  <Data>
    <Id>1</Id>
    <FirstName>John</FirstName>
    <LastName>Doe</LastName>
    <Email>john.doe@company.com</Email>
  </Data>
  <Message>Employee retrieved successfully</Message>
  <Timestamp>2024-12-03T10:30:00Z</Timestamp>
</ApiResponse>
```

### HATEOAS (Hypermedia as the Engine of Application State)

Include links to related resources:

```csharp
return Ok(new ApiResponse<EmployeeViewModel>
{
    Success = true,
    Data = MapToViewModel(employee),
    Links = new Dictionary<string, string>
    {
        { "self", Url.Link("GetEmployeeById", new { id }) ?? "" },
        { "update", Url.Link("UpdateEmployee", new { id }) ?? "" },
        { "delete", Url.Link("DeleteEmployee", new { id }) ?? "" },
        { "all", Url.Action("GetEmployees") ?? "" }
    }
});
```

**Response**:
```json
{
  "success": true,
  "data": { "id": 1, "firstName": "John" },
  "links": {
    "self": "/api/v1/employees/1",
    "update": "/api/v1/employees/1",
    "delete": "/api/v1/employees/1",
    "all": "/api/v1/employees"
  }
}
```

### Pagination with Links

```csharp
var response = new ApiResponse<PaginatedViewModel<EmployeeViewModel>>
{
    Success = true,
    Data = result,
    Links = new Dictionary<string, string>
    {
        { "self", Url.Action("GetEmployees", new { pageNumber }) ?? "" },
        { "first", Url.Action("GetEmployees", new { pageNumber = 1 }) ?? "" },
        { "last", Url.Action("GetEmployees", new { pageNumber = result.TotalPages }) ?? "" }
    }
};

if (result.HasNextPage)
{
    response.Links.Add("next", Url.Action("GetEmployees", new { pageNumber = pageNumber + 1 }) ?? "");
}

if (result.HasPreviousPage)
{
    response.Links.Add("prev", Url.Action("GetEmployees", new { pageNumber = pageNumber - 1 }) ?? "");
}
```

---

## Attribute Routing

### What is Attribute Routing?

Attribute routing uses attributes directly on controllers and actions to define routes.

### Controller-Level Routing

```csharp
[Route("api/v1/employees")]
public class EmployeesApiController : ControllerBase
{
    // Base route: /api/v1/employees
}
```

### Action-Level Routing

```csharp
[HttpGet]  // GET /api/v1/employees
public async Task<IActionResult> GetAll() { }

[HttpGet("{id:int}")]  // GET /api/v1/employees/5
public async Task<IActionResult> GetById(int id) { }

[HttpGet("search")]  // GET /api/v1/employees/search
public async Task<IActionResult> Search(string term) { }

[HttpGet("department/{department}")]  // GET /api/v1/employees/department/IT
public async Task<IActionResult> GetByDepartment(string department) { }

[HttpPost]  // POST /api/v1/employees
public async Task<IActionResult> Create([FromBody] EmployeeViewModel model) { }

[HttpPut("{id:int}")]  // PUT /api/v1/employees/5
public async Task<IActionResult> Update(int id, [FromBody] EmployeeViewModel model) { }

[HttpPatch("{id:int}")]  // PATCH /api/v1/employees/5
public async Task<IActionResult> Patch(int id, [FromBody] Dictionary<string, object> updates) { }

[HttpDelete("{id:int}")]  // DELETE /api/v1/employees/5
public async Task<IActionResult> Delete(int id) { }
```

### Named Routes

```csharp
[HttpGet("{id:int}", Name = "GetEmployeeById")]
public async Task<IActionResult> GetById(int id)
{
    var employee = await _repository.GetByIdAsync(id);
    return Ok(employee);
}

[HttpPost]
public async Task<IActionResult> Create([FromBody] EmployeeViewModel model)
{
    var created = await _repository.CreateAsync(MapToEntity(model));
    
    // Use named route to generate location header
    return CreatedAtRoute("GetEmployeeById", new { id = created.Id }, created);
}
```

### Route Constraints

```csharp
[HttpGet("{id:int:min(1)}")]  // ID must be >= 1
public IActionResult GetById(int id) { }

[HttpGet("{year:int:range(2000,2100)}")]  // Year between 2000-2100
public IActionResult GetByYear(int year) { }

[HttpGet("{department:alpha}")]  // Letters only
public IActionResult GetByDept(string department) { }

[HttpGet("{email:regex(^[\\w-\\.]+@@([\\w-]+\\.)+[\\w-]{{2,4}}$)}")]  // Email format
public IActionResult GetByEmail(string email) { }
```

### MVC Controller with Attribute Routing

```csharp
[Route("AdvancedEmployees")]
public class AdvancedEmployeesController : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index() { }

    [HttpGet("FilterAjax")]
    public async Task<IActionResult> FilterAjax(EmployeeFilterViewModel filter) { }

    [HttpGet("QuickSearch")]
    public async Task<IActionResult> QuickSearch(string term) { }

    [HttpGet("GetDetails/{id:int}")]
    public async Task<IActionResult> GetDetails(int id) { }

    [HttpPost("BulkUpdateStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkUpdateStatus([FromBody] BulkUpdateRequest request) { }
}
```

**URL Examples**:
- `/AdvancedEmployees` → Index
- `/AdvancedEmployees/Index` → Index
- `/AdvancedEmployees/FilterAjax?searchTerm=john` → FilterAjax
- `/AdvancedEmployees/QuickSearch?term=doe` → QuickSearch
- `/AdvancedEmployees/GetDetails/5` → GetDetails

---

## AJAX Calls to REST APIs

### jQuery AJAX Examples

**File: `Views/AdvancedEmployees/Index.cshtml`**

#### 1. GET Request - Filter Employees

```javascript
$('#applyFiltersAjax').click(function() {
    const formData = $('#filterForm').serialize();
    
    $.get('@Url.Action("FilterAjax")', formData, function(response) {
        if (response.success) {
            updateEmployeeTable(response.data);
            alert(`Loaded ${response.data.length} employees`);
        }
    });
});
```

#### 2. GET Request - Quick Search with Debounce

```javascript
let searchTimeout;
$('#quickSearch').on('input', function() {
    clearTimeout(searchTimeout);
    const term = $(this).val();
    
    if (term.length < 2) {
        $('#quickSearchResults').hide();
        return;
    }

    searchTimeout = setTimeout(function() {
        $.get('@Url.Action("QuickSearch")', { term }, function(response) {
            if (response.success) {
                displayQuickSearchResults(response.results);
            }
        });
    }, 300);  // Wait 300ms after typing stops
});
```

#### 3. GET Request - Load Statistics

```javascript
$('#loadStats').click(function() {
    const dept = $('select[name="department"]').val();
    const btn = $(this);
    
    btn.prop('disabled', true)
       .html('<span class="spinner-border spinner-border-sm"></span> Loading...');
    
    $.get('@Url.Action("SalaryStats")', { department: dept }, function(data) {
        if (data.success) {
            $('#statsDisplay').html(`
                <div class="card">
                    <div class="card-body">
                        <p><strong>Count:</strong> ${data.stats.count}</p>
                        <p><strong>Average:</strong> $${data.stats.average.toFixed(2)}</p>
                        <p><strong>Min:</strong> $${data.stats.min.toFixed(2)}</p>
                        <p><strong>Max:</strong> $${data.stats.max.toFixed(2)}</p>
                    </div>
                </div>
            `);
        }
        
        btn.prop('disabled', false)
           .html('<i class="bi bi-bar-chart-fill"></i> Load Statistics');
    });
});
```

#### 4. GET Request - View Employee Details

```javascript
$('.view-details').click(function() {
    const id = $(this).data('id');
    
    $.get('@Url.Action("GetDetails")/' + id, function(response) {
        if (response.success) {
            const emp = response.data;
            $('#employeeModalBody').html(`
                <dl class="row">
                    <dt class="col-sm-4">Name:</dt>
                    <dd class="col-sm-8">${emp.firstName} ${emp.lastName}</dd>
                    <dt class="col-sm-4">Email:</dt>
                    <dd class="col-sm-8">${emp.email}</dd>
                    <dt class="col-sm-4">Department:</dt>
                    <dd class="col-sm-8">${emp.department}</dd>
                    <dt class="col-sm-4">Salary:</dt>
                    <dd class="col-sm-8">$${emp.salary.toFixed(2)}</dd>
                </dl>
            `);
            $('#employeeModal').modal('show');
        }
    });
});
```

#### 5. POST Request - Bulk Update

```javascript
$('#bulkActivate, #bulkDeactivate').click(function() {
    const isActivate = $(this).attr('id') === 'bulkActivate';
    const selected = $('.employee-select:checked').map(function() {
        return parseInt($(this).val());
    }).get();

    if (selected.length === 0) {
        alert('Please select employees');
        return;
    }

    const token = $('input[name="__RequestVerificationToken"]').val();
    
    $.ajax({
        url: '@Url.Action("BulkUpdateStatus")',
        method: 'POST',
        contentType: 'application/json',
        headers: { 'RequestVerificationToken': token },
        data: JSON.stringify({
            employeeIds: selected,
            isActive: isActivate
        }),
        success: function(response) {
            if (response.success) {
                alert(response.message);
                location.reload();
            }
        },
        error: function(xhr, status, error) {
            alert('Error: ' + error);
        }
    });
});
```

### Fetch API Examples (Modern Approach)

#### GET Request

```javascript
async function loadEmployees() {
    try {
        const response = await fetch('/api/v1/employees');
        const data = await response.json();
        
        if (data.success) {
            displayEmployees(data.data);
        }
    } catch (error) {
        console.error('Error:', error);
    }
}
```

#### POST Request

```javascript
async function createEmployee(employeeData) {
    try {
        const response = await fetch('/api/v1/employees', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify(employeeData)
        });
        
        const data = await response.json();
        
        if (data.success) {
            alert('Employee created successfully');
        } else {
            alert('Error: ' + data.message);
        }
    } catch (error) {
        console.error('Error:', error);
    }
}
```

#### PUT Request

```javascript
async function updateEmployee(id, employeeData) {
    try {
        const response = await fetch(`/api/v1/employees/${id}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify(employeeData)
        });
        
        const data = await response.json();
        return data.success;
    } catch (error) {
        console.error('Error:', error);
        return false;
    }
}
```

#### DELETE Request

```javascript
async function deleteEmployee(id) {
    if (!confirm('Are you sure?')) return;
    
    try {
        const response = await fetch(`/api/v1/employees/${id}`, {
            method: 'DELETE'
        });
        
        const data = await response.json();
        
        if (data.success) {
            alert('Employee deleted');
            location.reload();
        }
    } catch (error) {
        console.error('Error:', error);
    }
}
```

---

## Hands-On Labs

### Lab 1: Create Advanced Filter

**Objective**: Implement multi-criteria filtering with pagination

**Steps**:

1. **Create FilterViewModel**:
```csharp
public class ProductFilterViewModel
{
    public string? Name { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? Category { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
```

2. **Create Controller Action**:
```csharp
public async Task<IActionResult> Index(ProductFilterViewModel filter)
{
    var products = await _repository.GetAllAsync();
    
    if (!string.IsNullOrWhiteSpace(filter.Name))
    {
        products = products.Where(p => p.Name.Contains(filter.Name));
    }
    
    if (filter.MinPrice.HasValue)
    {
        products = products.Where(p => p.Price >= filter.MinPrice.Value);
    }
    
    // Add more filters...
    
    var paginated = products
        .Skip((filter.PageNumber - 1) * filter.PageSize)
        .Take(filter.PageSize)
        .ToList();
    
    return View(new PaginatedViewModel<Product>
    {
        Items = paginated,
        TotalCount = products.Count(),
        PageNumber = filter.PageNumber,
        PageSize = filter.PageSize
    });
}
```

3. **Create View with Filter Form**:
```html
<form asp-action="Index" method="get">
    <input type="text" name="Name" placeholder="Product name" />
    <input type="number" name="MinPrice" placeholder="Min price" />
    <input type="number" name="MaxPrice" placeholder="Max price" />
    <button type="submit">Filter</button>
</form>
```

### Lab 2: Implement Custom Model Binder

**Objective**: Create a custom model binder for date range

**Steps**:

1. **Create DateRangeViewModel**:
```csharp
public class DateRangeViewModel
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}
```

2. **Create Custom Binder**:
```csharp
public class DateRangeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var model = new DateRangeViewModel();
        
        var startValue = bindingContext.ValueProvider.GetValue("start");
        var endValue = bindingContext.ValueProvider.GetValue("end");
        
        if (DateTime.TryParse(startValue.FirstValue, out var start))
        {
            model.StartDate = start;
        }
        
        if (DateTime.TryParse(endValue.FirstValue, out var end))
        {
            model.EndDate = end;
        }
        else
        {
            model.EndDate = DateTime.Now;
        }
        
        bindingContext.Result = ModelBindingResult.Success(model);
        return Task.CompletedTask;
    }
}
```

3. **Use in Action**:
```csharp
public IActionResult Report(
    [ModelBinder(typeof(DateRangeModelBinder))] DateRangeViewModel range)
{
    var data = GetDataBetween(range.StartDate, range.EndDate);
    return View(data);
}
```

### Lab 3: Create RESTful API

**Objective**: Build a complete REST API for a resource

**Steps**:

1. **Create API Controller**:
```csharp
[ApiController]
[Route("api/v1/products")]
public class ProductsApiController : ControllerBase
{
    private readonly IProductRepository _repository;

    public ProductsApiController(IProductRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<List<Product>>> GetAll()
    {
        var products = await _repository.GetAllAsync();
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetById(int id)
    {
        var product = await _repository.GetByIdAsync(id);
        if (product == null) return NotFound();
        return Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<Product>> Create([FromBody] Product product)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        
        var created = await _repository.CreateAsync(product);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Product>> Update(int id, [FromBody] Product product)
    {
        if (id != product.Id) return BadRequest();
        
        var updated = await _repository.UpdateAsync(product);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _repository.DeleteAsync(id);
        return NoContent();
    }
}
```

2. **Test with Postman or curl**:

```bash
# GET all products
curl -X GET https://localhost:5001/api/v1/products

# GET single product
curl -X GET https://localhost:5001/api/v1/products/1

# POST create product
curl -X POST https://localhost:5001/api/v1/products \
  -H "Content-Type: application/json" \
  -d '{"name":"New Product","price":99.99}'

# PUT update product
curl -X PUT https://localhost:5001/api/v1/products/1 \
  -H "Content-Type: application/json" \
  -d '{"id":1,"name":"Updated Product","price":79.99}'

# DELETE product
curl -X DELETE https://localhost:5001/api/v1/products/1
```

### Lab 4: Implement AJAX Search

**Objective**: Create live search with AJAX

**Steps**:

1. **Create API Endpoint**:
```csharp
[HttpGet("search")]
public async Task<IActionResult> Search(string term)
{
    if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
    {
        return Json(new { success = false, message = "Term too short" });
    }

    var results = await _repository.SearchAsync(term);
    var limited = results.Take(10).Select(e => new
    {
        id = e.Id,
        name = e.Name,
        description = e.Description
    });

    return Json(new { success = true, results = limited });
}
```

2. **Create HTML**:
```html
<input type="text" id="liveSearch" placeholder="Search..." />
<div id="searchResults" class="dropdown-menu"></div>
```

3. **Add JavaScript**:
```javascript
let timeout;
$('#liveSearch').on('input', function() {
    clearTimeout(timeout);
    const term = $(this).val();
    
    if (term.length < 2) {
        $('#searchResults').hide();
        return;
    }
    
    timeout = setTimeout(function() {
        $.get('/api/v1/employees/search', { term }, function(data) {
            if (data.success) {
                const html = data.results.map(r => 
                    `<a class="dropdown-item" href="/employees/${r.id}">${r.name}</a>`
                ).join('');
                
                $('#searchResults').html(html).show();
            }
        });
    }, 300);
});
```

### Lab 5: Session Management

**Objective**: Implement shopping cart using session

**Steps**:

1. **Create Cart Model**:
```csharp
public class CartItem
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}
```

2. **Create Cart Service**:
```csharp
public class CartService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    
    public CartService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }
    
    public List<CartItem> GetCart()
    {
        var session = _httpContextAccessor.HttpContext.Session;
        var cartJson = session.GetString("Cart");
        
        if (string.IsNullOrEmpty(cartJson))
        {
            return new List<CartItem>();
        }
        
        return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new();
    }
    
    public void AddToCart(CartItem item)
    {
        var cart = GetCart();
        var existing = cart.FirstOrDefault(c => c.ProductId == item.ProductId);
        
        if (existing != null)
        {
            existing.Quantity += item.Quantity;
        }
        else
        {
            cart.Add(item);
        }
        
        SaveCart(cart);
    }
    
    private void SaveCart(List<CartItem> cart)
    {
        var session = _httpContextAccessor.HttpContext.Session;
        var cartJson = JsonSerializer.Serialize(cart);
        session.SetString("Cart", cartJson);
    }
}
```

3. **Use in Controller**:
```csharp
public class CartController : Controller
{
    private readonly CartService _cartService;

    public CartController(CartService cartService)
    {
        _cartService = cartService;
    }

    public IActionResult Index()
    {
        var cart = _cartService.GetCart();
        return View(cart);
    }

    [HttpPost]
    public IActionResult AddToCart(int productId, string name, decimal price, int quantity)
    {
        _cartService.AddToCart(new CartItem
        {
            ProductId = productId,
            Name = name,
            Price = price,
            Quantity = quantity
        });
        
        return RedirectToAction(nameof(Index));
    }
}
```

---

## Summary

This guide covered advanced ASP.NET Core MVC features:

✅ **Advanced ViewModels** - Filtering, pagination, dashboard models
✅ **Data Filtering** - Multi-criteria filtering with sorting and pagination
✅ **Custom Routing** - Route patterns and constraints
✅ **Session & App State** - User-specific and application-wide data
✅ **Custom Model Binding** - Validation and transformation during binding
✅ **Repository Pattern** - Clean data access with EF Core
✅ **Dependency Injection** - Service lifetimes and injection patterns
✅ **Web API** - RESTful services with proper HTTP verbs
✅ **Content Negotiation** - JSON/XML support
✅ **Attribute Routing** - Direct route configuration on actions
✅ **AJAX Integration** - jQuery and Fetch API examples
✅ **Hands-On Labs** - Practical exercises

### Key Takeaways

1. **ViewModels** separate UI concerns from domain models
2. **Filtering** should be composable and reusable
3. **Custom routes** provide cleaner URLs
4. **Session** stores user-specific data between requests
5. **Model binding** can include custom validation logic
6. **Repository pattern** abstracts data access
7. **DI** promotes loose coupling and testability
8. **RESTful APIs** follow HTTP semantics
9. **Attribute routing** provides fine-grained control
10. **AJAX** enables dynamic, responsive UIs

### Next Steps

1. Add authentication and authorization
2. Implement real-time features with SignalR
3. Add caching for performance
4. Implement API versioning
5. Add comprehensive error handling
6. Write unit and integration tests
7. Add API documentation with Swagger
8. Implement rate limiting
9. Add logging and monitoring
10. Deploy to production

---

**End of Advanced Features Guide**
