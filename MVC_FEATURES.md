# MVC Features Documentation

This document explains the MVC features added to the Employee Management application, building on top of the existing REST API functionality.

---

## Table of Contents

1. [Overview](#overview)
2. [Repository Pattern](#repository-pattern)
3. [ViewModels and Validation](#viewmodels-and-validation)
4. [MVC Controllers and Action Methods](#mvc-controllers-and-action-methods)
5. [URLs and Routing](#urls-and-routing)
6. [Layout Pages](#layout-pages)
7. [Tag Helpers](#tag-helpers)
8. [Partial Views](#partial-views)
9. [Forms and Post-backs](#forms-and-post-backs)
10. [Client and Server Validation](#client-and-server-validation)
11. [Testing the Application](#testing-the-application)

---

## Overview

The application now supports both REST API endpoints (for frontend consumption) and MVC web interface (for direct browser access). The MVC layer includes:

- **Repository Pattern** for clean data access abstraction
- **ViewModels** with comprehensive validation attributes
- **MVC Controllers** with full CRUD operations
- **Razor Views** with tag helpers and partial views
- **Client and Server Validation** for data integrity
- **Layout Pages** for consistent UI structure
- **Custom Tag Helpers** for reusable UI components

---

## Repository Pattern

The Repository Pattern abstracts data access logic from the controllers, providing a clean separation of concerns.

### Why Use Repository Pattern?

1. **Separation of Concerns**: Controllers don't need to know about database details
2. **Testability**: Easy to mock repositories for unit testing
3. **Maintainability**: Database logic centralized in one place
4. **Flexibility**: Easy to swap data sources without changing controllers

### Employee Repository

**Interface: `Repositories/IEmployeeRepository.cs`**

```csharp
public interface IEmployeeRepository
{
    Task<IEnumerable<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task<Employee> CreateAsync(Employee employee);
    Task<Employee> UpdateAsync(Employee employee);
    Task<bool> DeleteAsync(int id);
    Task<IEnumerable<Employee>> SearchAsync(string searchTerm);
    Task<IEnumerable<Employee>> GetByDepartmentAsync(string department);
    Task<IEnumerable<Employee>> GetActiveEmployeesAsync();
    Task<bool> EmailExistsAsync(string email, int? excludeEmployeeId = null);
    Task<IEnumerable<string>> GetDepartmentsAsync();
}
```

**Implementation: `Repositories/EmployeeRepository.cs`**

Key methods:

1. **GetAllAsync()**: Retrieves all employees
2. **GetByIdAsync(id)**: Finds employee by ID
3. **CreateAsync(employee)**: Creates new employee with timestamp
4. **UpdateAsync(employee)**: Updates existing employee with UpdatedAt timestamp
5. **DeleteAsync(id)**: Soft delete (sets IsActive = false)
6. **SearchAsync(searchTerm)**: Searches by name, email, or department
7. **EmailExistsAsync(email, excludeId)**: Checks for duplicate emails

### User Repository

**Interface: `Repositories/IUserRepository.cs`**

```csharp
public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByUsernameAsync(string username);
    Task<User> CreateAsync(User user);
    Task<User> UpdateAsync(User user);
    Task<bool> DeleteAsync(int id);
    Task<bool> UsernameExistsAsync(string username);
    Task<bool> EmailExistsAsync(string email, int? excludeUserId = null);
    Task<IEnumerable<User>> GetAllAsync();
}
```

### Dependency Injection Registration

In `Program.cs`:

```csharp
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
```

**AddScoped** means a new instance is created per HTTP request and shared within that request.

### Usage in Controllers

```csharp
public class EmployeesController : Controller
{
    private readonly IEmployeeRepository _repository;

    public EmployeesController(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    public async Task<IActionResult> Index()
    {
        var employees = await _repository.GetAllAsync();
        return View(employees);
    }
}
```

---

## ViewModels and Validation

ViewModels are data transfer objects used specifically for views, containing validation attributes for both client and server-side validation.

### EmployeeViewModel

**File: `ViewModels/EmployeeViewModel.cs`**

```csharp
public class EmployeeViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "First name is required")]
    [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required")]
    [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required")]
    [Phone(ErrorMessage = "Invalid phone number format")]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required")]
    [StringLength(50)]
    public string Department { get; set; } = string.Empty;

    [Required(ErrorMessage = "Position is required")]
    [StringLength(50)]
    public string Position { get; set; } = string.Empty;

    [Required(ErrorMessage = "Salary is required")]
    [Range(0, 1000000, ErrorMessage = "Salary must be between 0 and 1,000,000")]
    [DataType(DataType.Currency)]
    public decimal Salary { get; set; }

    [Required(ErrorMessage = "Hire date is required")]
    [DataType(DataType.Date)]
    public DateTime HireDate { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
```

### Validation Attributes Explained

1. **[Required]**: Field cannot be empty
2. **[StringLength(max)]**: Maximum character length
3. **[EmailAddress]**: Validates email format (user@domain.com)
4. **[Phone]**: Validates phone number format
5. **[Range(min, max)]**: Numeric value must be within range
6. **[DataType]**: Specifies data type (Currency, Date, etc.)

### UserViewModel

**File: `ViewModels/UserViewModel.cs`**

Contains three ViewModels:

1. **UserViewModel**: For displaying user information
2. **RegisterViewModel**: For user registration with password validation
3. **LoginViewModel**: For user login

**RegisterViewModel with Complex Validation:**

```csharp
public class RegisterViewModel
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers, and underscores")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{6,}$", 
        ErrorMessage = "Password must contain uppercase, lowercase, digit, and special character")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password")]
    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role is required")]
    public UserRole Role { get; set; }
}
```

**Advanced Validation Attributes:**

1. **[RegularExpression]**: Pattern matching (e.g., password complexity)
2. **[Compare]**: Compares two properties (e.g., password confirmation)
3. **[MinimumLength]**: Minimum string length

---

## MVC Controllers and Action Methods

MVC controllers handle HTTP requests and return views or redirect to other actions.

### EmployeesController (MVC)

**File: `Controllers/MVC/EmployeesController.cs`**

#### Index Action - List Employees

```csharp
public async Task<IActionResult> Index(string? searchTerm, string? department, bool includeInactive = false)
{
    IEnumerable<Employee> employees;

    if (!string.IsNullOrWhiteSpace(searchTerm))
    {
        employees = await _repository.SearchAsync(searchTerm);
    }
    else if (!string.IsNullOrWhiteSpace(department))
    {
        employees = await _repository.GetByDepartmentAsync(department);
    }
    else if (!includeInactive)
    {
        employees = await _repository.GetActiveEmployeesAsync();
    }
    else
    {
        employees = await _repository.GetAllAsync();
    }

    var viewModel = new EmployeeListViewModel
    {
        Employees = employees.Select(MapToViewModel).ToList(),
        Departments = await _repository.GetDepartmentsAsync(),
        SearchTerm = searchTerm,
        SelectedDepartment = department,
        IncludeInactive = includeInactive
    };

    return View(viewModel);
}
```

**Features:**
- Query string parameters for filtering (`?searchTerm=John&department=IT`)
- Conditional data retrieval based on filters
- Returns a view with EmployeeListViewModel

#### Create Actions - GET and POST

**GET Action (Display Form):**

```csharp
public IActionResult Create()
{
    return View(new EmployeeViewModel { HireDate = DateTime.Today });
}
```

**POST Action (Process Form):**

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(EmployeeViewModel model)
{
    if (!ModelState.IsValid)
    {
        return View(model);
    }

    if (await _repository.EmailExistsAsync(model.Email))
    {
        ModelState.AddModelError("Email", "Email already exists");
        return View(model);
    }

    var employee = MapToEntity(model);
    await _repository.CreateAsync(employee);

    TempData["SuccessMessage"] = "Employee created successfully!";
    return RedirectToAction(nameof(Index));
}
```

**Features:**
- `[HttpPost]` attribute restricts to POST requests
- `[ValidateAntiForgeryToken]` prevents CSRF attacks
- `ModelState.IsValid` checks validation attributes
- `TempData` for success messages across redirects
- `RedirectToAction` to prevent duplicate submissions

#### Edit Actions - GET and POST

**GET Action:**

```csharp
public async Task<IActionResult> Edit(int id)
{
    var employee = await _repository.GetByIdAsync(id);
    if (employee == null)
    {
        return NotFound();
    }

    return View(MapToViewModel(employee));
}
```

**POST Action:**

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(int id, EmployeeViewModel model)
{
    if (id != model.Id)
    {
        return BadRequest();
    }

    if (!ModelState.IsValid)
    {
        return View(model);
    }

    if (await _repository.EmailExistsAsync(model.Email, model.Id))
    {
        ModelState.AddModelError("Email", "Email already exists");
        return View(model);
    }

    var employee = MapToEntity(model);
    await _repository.UpdateAsync(employee);

    TempData["SuccessMessage"] = "Employee updated successfully!";
    return RedirectToAction(nameof(Index));
}
```

#### Details Action - View Single Employee

```csharp
public async Task<IActionResult> Details(int id)
{
    var employee = await _repository.GetByIdAsync(id);
    if (employee == null)
    {
        return NotFound();
    }

    return View(MapToViewModel(employee));
}
```

#### Delete Actions - GET and POST

**GET Action (Confirmation Page):**

```csharp
public async Task<IActionResult> Delete(int id)
{
    var employee = await _repository.GetByIdAsync(id);
    if (employee == null)
    {
        return NotFound();
    }

    return View(MapToViewModel(employee));
}
```

**POST Action (Actual Deletion):**

```csharp
[HttpPost, ActionName("Delete")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteConfirmed(int id)
{
    var result = await _repository.DeleteAsync(id);
    if (!result)
    {
        TempData["ErrorMessage"] = "Employee not found";
        return RedirectToAction(nameof(Index));
    }

    TempData["SuccessMessage"] = "Employee deleted successfully!";
    return RedirectToAction(nameof(Index));
}
```

**Note:** `ActionName("Delete")` allows the method to respond to POST `/Employees/Delete/5` while having a different method name.

### AccountController

**File: `Controllers/MVC/AccountController.cs`**

Handles user authentication and registration.

#### Login Actions

**GET Action:**

```csharp
public IActionResult Login(string? returnUrl = null)
{
    ViewData["ReturnUrl"] = returnUrl;
    return View();
}
```

**POST Action:**

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
{
    if (!ModelState.IsValid)
    {
        return View(model);
    }

    var user = await _userRepository.GetByUsernameAsync(model.Username);
    
    if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
    {
        ModelState.AddModelError(string.Empty, "Invalid username or password");
        return View(model);
    }

    if (!user.IsActive)
    {
        ModelState.AddModelError(string.Empty, "Account is inactive");
        return View(model);
    }

    // Store user info in session
    HttpContext.Session.SetString("UserId", user.Id.ToString());
    HttpContext.Session.SetString("Username", user.Username);
    HttpContext.Session.SetString("UserRole", user.Role.ToString());

    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
    {
        return Redirect(returnUrl);
    }

    return RedirectToAction("Index", "Home");
}
```

**Features:**
- BCrypt password verification
- Session storage for user authentication
- Return URL support for redirect after login
- Account status checking

#### Register Actions

**POST Action:**

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Register(RegisterViewModel model)
{
    if (!ModelState.IsValid)
    {
        return View(model);
    }

    if (await _userRepository.UsernameExistsAsync(model.Username))
    {
        ModelState.AddModelError("Username", "Username already exists");
        return View(model);
    }

    if (await _userRepository.EmailExistsAsync(model.Email))
    {
        ModelState.AddModelError("Email", "Email already exists");
        return View(model);
    }

    var user = new User
    {
        Username = model.Username,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
        Email = model.Email,
        Role = model.Role,
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    };

    await _userRepository.CreateAsync(user);

    TempData["SuccessMessage"] = "Registration successful! Please login.";
    return RedirectToAction(nameof(Login));
}
```

#### Logout Action

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Logout()
{
    HttpContext.Session.Clear();
    TempData["InfoMessage"] = "You have been logged out.";
    return RedirectToAction("Index", "Home");
}
```

---

## URLs and Routing

ASP.NET Core MVC uses convention-based routing configured in `Program.cs`.

### Default Route Pattern

```csharp
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

**Pattern Explanation:**
- `{controller=Home}`: Controller name (defaults to Home)
- `{action=Index}`: Action method name (defaults to Index)
- `{id?}`: Optional ID parameter

### URL Examples

| URL | Controller | Action | Parameters |
|-----|------------|--------|------------|
| `/` | Home | Index | - |
| `/Employees` | Employees | Index | - |
| `/Employees/Create` | Employees | Create | - |
| `/Employees/Edit/5` | Employees | Edit | id=5 |
| `/Employees/Details/3` | Employees | Details | id=3 |
| `/Employees/Delete/2` | Employees | Delete | id=2 |
| `/Account/Login` | Account | Login | - |
| `/Account/Register` | Account | Register | - |

### Query String Parameters

Used for filtering and searching:

```
/Employees?searchTerm=John
/Employees?department=IT
/Employees?searchTerm=John&includeInactive=true
```

In the controller:

```csharp
public async Task<IActionResult> Index(string? searchTerm, string? department, bool includeInactive = false)
{
    // Parameters automatically bound from query string
}
```

### Generating URLs in Views

**Using Tag Helpers:**

```html
<a asp-controller="Employees" asp-action="Edit" asp-route-id="@employee.Id">Edit</a>
```

Generates: `/Employees/Edit/5`

**Using Url Helper:**

```csharp
@Url.Action("Edit", "Employees", new { id = employee.Id })
```

---

## Layout Pages

Layout pages provide consistent structure across all views.

### _Layout.cshtml

**File: `Views/Shared/_Layout.cshtml`**

The master layout contains:

1. **HTML Head**: Meta tags, CSS references
2. **Navigation Bar**: Header with menu links
3. **Main Content Area**: `@RenderBody()` placeholder
4. **Footer**: Copyright information
5. **Scripts Section**: `@await RenderSectionAsync("Scripts", required: false)`

**Structure:**

```html
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>@ViewData["Title"] - Employee Management</title>
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css" />
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.0/font/bootstrap-icons.css" />
    <link rel="stylesheet" href="~/css/site.css" asp-append-version="true" />
</head>
<body>
    <header>
        <nav class="navbar navbar-expand-sm navbar-dark bg-dark">
            <!-- Navigation content -->
        </nav>
    </header>
    
    <partial name="_Notifications" />
    
    <div class="container">
        <main role="main" class="pb-3">
            @RenderBody()
        </main>
    </div>

    <footer class="border-top footer text-muted">
        <!-- Footer content -->
    </footer>

    <script src="https://code.jquery.com/jquery-3.7.0.min.js"></script>
    <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js"></script>
    <script src="~/js/site.js" asp-append-version="true"></script>
    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

### Navigation Bar

Session-based user display:

```html
<div class="navbar-nav ms-auto">
    @if (Context.Session.GetString("Username") != null)
    {
        <span class="navbar-text me-3">
            <i class="bi bi-person-circle"></i> @Context.Session.GetString("Username")
            (@Context.Session.GetString("UserRole"))
        </span>
        <form asp-controller="Account" asp-action="Logout" method="post" class="d-inline">
            <button type="submit" class="btn btn-outline-light btn-sm">
                <i class="bi bi-box-arrow-right"></i> Logout
            </button>
        </form>
    }
    else
    {
        <a class="nav-link" asp-controller="Account" asp-action="Login">Login</a>
        <a class="nav-link" asp-controller="Account" asp-action="Register">Register</a>
    }
</div>
```

### _ViewStart.cshtml

**File: `Views/_ViewStart.cshtml`**

Automatically sets the layout for all views:

```csharp
@{
    Layout = "_Layout";
}
```

### _ViewImports.cshtml

**File: `Views/_ViewImports.cshtml`**

Imports namespaces and tag helpers globally:

```csharp
@using Employees
@using Employees.Models
@using Employees.ViewModels
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper *, Employees
```

---

## Tag Helpers

Tag helpers enable server-side code to participate in creating HTML elements in Razor files.

### Built-in Tag Helpers

#### Form Tag Helpers

**asp-action, asp-controller:**

```html
<form asp-controller="Employees" asp-action="Create" method="post">
    <!-- Generates: <form action="/Employees/Create" method="post"> -->
</form>
```

**asp-for:**

```html
<input asp-for="FirstName" class="form-control" />
```

Generates:
```html
<input type="text" id="FirstName" name="FirstName" class="form-control" value="" />
```

**asp-validation-for:**

```html
<span asp-validation-for="Email" class="text-danger"></span>
```

Displays validation error messages for the Email property.

**asp-validation-summary:**

```html
<div asp-validation-summary="ModelOnly" class="text-danger"></div>
```

Displays all validation errors (excluding property-specific ones).

#### Anchor Tag Helpers

**asp-action, asp-controller, asp-route-{parameter}:**

```html
<a asp-controller="Employees" asp-action="Edit" asp-route-id="@employee.Id" class="btn btn-primary">
    Edit
</a>
```

Generates:
```html
<a href="/Employees/Edit/5" class="btn btn-primary">Edit</a>
```

#### Cache Tag Helper

```html
<cache expires-after="TimeSpan.FromMinutes(10)">
    @* Cached content *@
</cache>
```

### Custom Tag Helpers

#### EmployeeStatusTagHelper

**File: `TagHelpers/EmployeeStatusTagHelper.cs`**

Displays employee active/inactive status as a Bootstrap badge.

**Usage:**

```html
<employee-status is-active="@employee.IsActive" />
```

**Output:**

```html
<!-- If IsActive = true -->
<span class="badge bg-success">Active</span>

<!-- If IsActive = false -->
<span class="badge bg-secondary">Inactive</span>
```

**Code:**

```csharp
[HtmlTargetElement("employee-status")]
public class EmployeeStatusTagHelper : TagHelper
{
    public bool IsActive { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.Attributes.SetAttribute("class", IsActive ? "badge bg-success" : "badge bg-secondary");
        output.Content.SetContent(IsActive ? "Active" : "Inactive");
    }
}
```

#### AlertTagHelper

**File: `TagHelpers/AlertTagHelper.cs`**

Creates Bootstrap alert components.

**Usage:**

```html
<alert type="success" dismissible="true">
    Employee created successfully!
</alert>
```

**Output:**

```html
<div class="alert alert-success alert-dismissible fade show" role="alert">
    Employee created successfully!
    <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
</div>
```

**Code:**

```csharp
[HtmlTargetElement("alert")]
public class AlertTagHelper : TagHelper
{
    public string Type { get; set; } = "info";
    public bool Dismissible { get; set; } = false;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        var classes = $"alert alert-{Type}";
        if (Dismissible)
        {
            classes += " alert-dismissible fade show";
        }
        output.Attributes.SetAttribute("class", classes);
        output.Attributes.SetAttribute("role", "alert");

        var childContent = await output.GetChildContentAsync();
        var content = childContent.GetContent();

        if (Dismissible)
        {
            content += "<button type=\"button\" class=\"btn-close\" data-bs-dismiss=\"alert\" aria-label=\"Close\"></button>";
        }

        output.Content.SetHtmlContent(content);
    }
}
```

#### CardTagHelper

**File: `TagHelpers/CardTagHelper.cs`**

Creates Bootstrap card components with optional title.

**Usage:**

```html
<card title="Employee Information" header-class="bg-primary text-white">
    <p>Card content here</p>
</card>
```

**Output:**

```html
<div class="card shadow-sm">
    <div class="card-header bg-primary text-white">
        <h5 class="mb-0">Employee Information</h5>
    </div>
    <div class="card-body">
        <p>Card content here</p>
    </div>
</div>
```

#### ActionButtonTagHelper

**File: `TagHelpers/ActionButtonTagHelper.cs`**

Generates styled buttons with icons for common actions.

**Usage:**

```html
<action-button controller="Employees" action="Create" 
               button-type="success" icon="plus" text="Create New" />
```

**Output:**

```html
<a href="/Employees/Create" class="btn btn-success">
    <i class="bi bi-plus"></i> Create New
</a>
```

**Properties:**
- `controller`: Target controller name
- `action`: Target action name
- `route-id`: Optional ID parameter
- `button-type`: Bootstrap button type (primary, success, danger, etc.)
- `icon`: Bootstrap icon name
- `text`: Button text

---

## Partial Views

Partial views are reusable view components that can be rendered within other views.

### _Notifications Partial

**File: `Views/Shared/_Notifications.cshtml`**

Displays TempData messages (success, error, warning, info).

**Usage in _Layout.cshtml:**

```html
<partial name="_Notifications" />
```

**Code:**

```csharp
@if (TempData["SuccessMessage"] != null)
{
    <alert type="success" dismissible="true">
        <i class="bi bi-check-circle-fill me-2"></i>@TempData["SuccessMessage"]
    </alert>
}

@if (TempData["ErrorMessage"] != null)
{
    <alert type="danger" dismissible="true">
        <i class="bi bi-exclamation-triangle-fill me-2"></i>@TempData["ErrorMessage"]
    </alert>
}

@if (TempData["WarningMessage"] != null)
{
    <alert type="warning" dismissible="true">
        <i class="bi bi-exclamation-circle-fill me-2"></i>@TempData["WarningMessage"]
    </alert>
}

@if (TempData["InfoMessage"] != null)
{
    <alert type="info" dismissible="true">
        <i class="bi bi-info-circle-fill me-2"></i>@TempData["InfoMessage"]
    </alert>
}
```

**Setting Messages in Controllers:**

```csharp
TempData["SuccessMessage"] = "Employee created successfully!";
TempData["ErrorMessage"] = "An error occurred.";
TempData["WarningMessage"] = "Please review your input.";
TempData["InfoMessage"] = "You have been logged out.";
```

### _ValidationScriptsPartial

**File: `Views/Shared/_ValidationScriptsPartial.cshtml`**

Loads jQuery validation libraries for client-side validation.

**Usage:**

```csharp
@section Scripts {
    <partial name="_ValidationScriptsPartial" />
}
```

**Code:**

```html
<script src="https://cdnjs.cloudflare.com/ajax/libs/jquery-validate/1.19.5/jquery.validate.min.js"></script>
<script src="https://cdnjs.cloudflare.com/ajax/libs/jquery-validation-unobtrusive/4.0.0/jquery.validate.unobtrusive.min.js"></script>
```

### _EmployeeInfo Partial

**File: `Views/Shared/_EmployeeInfo.cshtml`**

Displays employee summary information as a sidebar card.

**Usage in Edit.cshtml:**

```html
<div class="col-md-3">
    <partial name="_EmployeeInfo" model="Model" />
</div>
```

**Code:**

```csharp
@model EmployeeViewModel

<card title="Employee Info" header-class="bg-info text-white">
    <dl class="mb-0">
        <dt>Employee ID</dt>
        <dd>#@Model.Id</dd>
        
        <dt>Full Name</dt>
        <dd>@Model.FirstName @Model.LastName</dd>
        
        <dt>Status</dt>
        <dd><employee-status is-active="@Model.IsActive" /></dd>
        
        <dt>Created</dt>
        <dd>@Model.CreatedAt.ToString("MMM dd, yyyy")</dd>
        
        @if (Model.UpdatedAt.HasValue)
        {
            <dt>Last Updated</dt>
            <dd>@Model.UpdatedAt.Value.ToString("MMM dd, yyyy")</dd>
        }
    </dl>
</card>
```

### _EmployeeFormHelp Partial

**File: `Views/Shared/_EmployeeFormHelp.cshtml`**

Provides help text for the employee form.

**Usage in Create.cshtml:**

```html
<div class="col-md-3">
    <partial name="_EmployeeFormHelp" />
</div>
```

**Code:**

```html
<card title="Help" header-class="bg-secondary text-white">
    <h6>Required Fields</h6>
    <ul class="small">
        <li>First Name & Last Name</li>
        <li>Email & Phone</li>
        <li>Department & Position</li>
        <li>Salary & Hire Date</li>
    </ul>
    
    <h6 class="mt-3">Validation Rules</h6>
    <ul class="small">
        <li>Email must be valid format</li>
        <li>Phone must be valid number</li>
        <li>Salary: 0 - 1,000,000</li>
        <li>Names max 50 characters</li>
    </ul>
    
    <div class="alert alert-info small mb-0 mt-3">
        <i class="bi bi-info-circle"></i> All fields marked with * are required
    </div>
</card>
```

---

## Forms and Post-backs

Forms in ASP.NET Core MVC use tag helpers for clean, maintainable markup.

### Create Employee Form

**File: `Views/Employees/Create.cshtml`**

```html
<form asp-action="Create" method="post">
    <div asp-validation-summary="ModelOnly" class="text-danger"></div>
    
    <div class="row">
        <div class="col-md-6 mb-3">
            <label asp-for="FirstName" class="form-label"></label>
            <input asp-for="FirstName" class="form-control" />
            <span asp-validation-for="FirstName" class="text-danger"></span>
        </div>
        
        <div class="col-md-6 mb-3">
            <label asp-for="LastName" class="form-label"></label>
            <input asp-for="LastName" class="form-control" />
            <span asp-validation-for="LastName" class="text-danger"></span>
        </div>
    </div>
    
    <div class="mb-3">
        <label asp-for="Email" class="form-label"></label>
        <input asp-for="Email" class="form-control" type="email" />
        <span asp-validation-for="Email" class="text-danger"></span>
    </div>
    
    <div class="mb-3">
        <label asp-for="Phone" class="form-label"></label>
        <input asp-for="Phone" class="form-control" />
        <span asp-validation-for="Phone" class="text-danger"></span>
    </div>
    
    <div class="row">
        <div class="col-md-6 mb-3">
            <label asp-for="Department" class="form-label"></label>
            <input asp-for="Department" class="form-control" />
            <span asp-validation-for="Department" class="text-danger"></span>
        </div>
        
        <div class="col-md-6 mb-3">
            <label asp-for="Position" class="form-label"></label>
            <input asp-for="Position" class="form-control" />
            <span asp-validation-for="Position" class="text-danger"></span>
        </div>
    </div>
    
    <div class="row">
        <div class="col-md-6 mb-3">
            <label asp-for="Salary" class="form-label"></label>
            <input asp-for="Salary" class="form-control" type="number" step="0.01" />
            <span asp-validation-for="Salary" class="text-danger"></span>
        </div>
        
        <div class="col-md-6 mb-3">
            <label asp-for="HireDate" class="form-label"></label>
            <input asp-for="HireDate" class="form-control" type="date" />
            <span asp-validation-for="HireDate" class="text-danger"></span>
        </div>
    </div>
    
    <div class="mt-4">
        <button type="submit" class="btn btn-primary">
            <i class="bi bi-save"></i> Create Employee
        </button>
        <a asp-action="Index" class="btn btn-secondary">
            <i class="bi bi-x-circle"></i> Cancel
        </a>
    </div>
</form>
```

### Form Tag Helpers

1. **asp-action**: Specifies the action method to call
2. **asp-controller**: Specifies the controller (optional if same controller)
3. **asp-for**: Binds input to model property
4. **asp-validation-for**: Shows validation errors for specific property
5. **asp-validation-summary**: Shows all validation errors

### Anti-Forgery Token

Automatically included by `<form>` tag helper when `method="post"`:

```html
<input name="__RequestVerificationToken" type="hidden" value="..." />
```

Controller validates with `[ValidateAntiForgeryToken]` attribute:

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(EmployeeViewModel model)
{
    // Process form
}
```

### Post-Back Flow

1. User fills out form and clicks submit
2. Browser sends POST request to `/Employees/Create`
3. Model binding maps form data to `EmployeeViewModel`
4. Anti-forgery token validated
5. Validation attributes checked (`ModelState.IsValid`)
6. If valid: Save to database, set TempData message, redirect
7. If invalid: Return same view with error messages

### Search/Filter Form (GET)

**File: `Views/Employees/Index.cshtml`**

```html
<form asp-action="Index" method="get" class="mb-4">
    <div class="row g-3">
        <div class="col-md-4">
            <input type="text" name="searchTerm" value="@Model.SearchTerm" 
                   class="form-control" placeholder="Search by name, email..." />
        </div>
        <div class="col-md-3">
            <select name="department" class="form-select">
                <option value="">All Departments</option>
                @foreach (var dept in Model.Departments)
                {
                    <option value="@dept" selected="@(dept == Model.SelectedDepartment)">
                        @dept
                    </option>
                }
            </select>
        </div>
        <div class="col-md-3">
            <div class="form-check mt-2">
                <input type="checkbox" name="includeInactive" value="true" 
                       class="form-check-input" id="includeInactive"
                       checked="@Model.IncludeInactive" />
                <label class="form-check-label" for="includeInactive">
                    Include Inactive
                </label>
            </div>
        </div>
        <div class="col-md-2">
            <button type="submit" class="btn btn-primary w-100">
                <i class="bi bi-search"></i> Search
            </button>
        </div>
    </div>
</form>
```

**GET method** appends parameters to URL: `/Employees?searchTerm=John&department=IT&includeInactive=true`

---

## Client and Server Validation

ASP.NET Core provides both client-side (JavaScript) and server-side (C#) validation.

### Server-Side Validation

Performed in the controller using validation attributes on ViewModels.

**EmployeeViewModel Validation Attributes:**

```csharp
[Required(ErrorMessage = "First name is required")]
[StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
public string FirstName { get; set; } = string.Empty;

[Required(ErrorMessage = "Email is required")]
[EmailAddress(ErrorMessage = "Invalid email format")]
public string Email { get; set; } = string.Empty;

[Range(0, 1000000, ErrorMessage = "Salary must be between 0 and 1,000,000")]
public decimal Salary { get; set; }
```

**Controller Validation Check:**

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(EmployeeViewModel model)
{
    if (!ModelState.IsValid)
    {
        // Return view with validation errors
        return View(model);
    }
    
    // Additional custom validation
    if (await _repository.EmailExistsAsync(model.Email))
    {
        ModelState.AddModelError("Email", "Email already exists");
        return View(model);
    }
    
    // Save to database
    await _repository.CreateAsync(MapToEntity(model));
    return RedirectToAction(nameof(Index));
}
```

**ModelState Properties:**

- `ModelState.IsValid`: Returns true if all validations passed
- `ModelState.AddModelError(key, message)`: Adds custom validation error
- `ModelState.Clear()`: Clears all validation errors

### Client-Side Validation

JavaScript validation using jQuery Validate and jQuery Unobtrusive Validation.

**Required Scripts:**

```html
@section Scripts {
    <partial name="_ValidationScriptsPartial" />
}
```

**_ValidationScriptsPartial.cshtml:**

```html
<script src="https://cdnjs.cloudflare.com/ajax/libs/jquery-validate/1.19.5/jquery.validate.min.js"></script>
<script src="https://cdnjs.cloudflare.com/ajax/libs/jquery-validation-unobtrusive/4.0.0/jquery.validate.unobtrusive.min.js"></script>
```

**How It Works:**

1. jQuery Unobtrusive Validation reads HTML5 `data-*` attributes generated by tag helpers
2. Validation rules applied based on ViewModel attributes
3. Errors displayed in real-time as user types
4. Form submission prevented if validation fails

**Generated HTML (from `asp-for` tag helper):**

```html
<input type="text" id="FirstName" name="FirstName" 
       class="form-control" 
       data-val="true" 
       data-val-required="First name is required" 
       data-val-length="First name cannot exceed 50 characters" 
       data-val-length-max="50" />
<span class="field-validation-valid text-danger" 
      data-valmsg-for="FirstName" 
      data-valmsg-replace="true"></span>
```

### Validation Display

**Field-Level Validation:**

```html
<span asp-validation-for="Email" class="text-danger"></span>
```

Displays errors for the `Email` property only.

**Form-Level Validation Summary:**

```html
<div asp-validation-summary="ModelOnly" class="text-danger"></div>
```

Displays all model-level errors (excluding property-specific errors).

**All Validation Errors:**

```html
<div asp-validation-summary="All" class="text-danger"></div>
```

### Custom Validation Styling

**File: `wwwroot/css/site.css`**

```css
/* Invalid input styling */
.input-validation-error {
    border-color: #dc3545 !important;
}

/* Valid input styling */
.input-validation-valid {
    border-color: #28a745;
}

/* Validation error message */
.field-validation-error {
    color: #dc3545;
    font-size: 0.875em;
    margin-top: 0.25rem;
}

/* Validation summary */
.validation-summary-errors {
    background-color: #f8d7da;
    border: 1px solid #f5c6cb;
    border-radius: 0.25rem;
    padding: 0.75rem 1.25rem;
    margin-bottom: 1rem;
}
```

### Password Complexity Validation

**RegisterViewModel:**

```csharp
[Required(ErrorMessage = "Password is required")]
[StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
[RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{6,}$", 
    ErrorMessage = "Password must contain uppercase, lowercase, digit, and special character")]
[DataType(DataType.Password)]
public string Password { get; set; } = string.Empty;

[Required(ErrorMessage = "Please confirm your password")]
[DataType(DataType.Password)]
[Compare("Password", ErrorMessage = "Passwords do not match")]
public string ConfirmPassword { get; set; } = string.Empty;
```

**Password Requirements:**
- Minimum 6 characters
- At least one uppercase letter (A-Z)
- At least one lowercase letter (a-z)
- At least one digit (0-9)
- At least one special character (@$!%*?&)

---

## Testing the Application

### Build and Run

```powershell
# Build the project
dotnet build

# Run the application
dotnet run
```

Application will start on `https://localhost:5001` (or configured port).

### Test MVC Web Interface

1. **Home Page**
   - Navigate to `https://localhost:5001`
   - Should display home page with navigation

2. **Register Account**
   - Click "Register" in navigation
   - Fill out registration form:
     - Username: `testuser`
     - Password: `Test@123` (meets complexity requirements)
     - Confirm Password: `Test@123`
     - Email: `test@example.com`
     - Role: Select a role (Admin, Marketing, Sales, or Accounting)
   - Click "Register"
   - Should redirect to login page with success message

3. **Login**
   - Username: `admin` (or created user)
   - Password: `Admin@123` (or created password)
   - Click "Login"
   - Should see username and role in navigation bar

4. **Employee List**
   - Navigate to `/Employees`
   - Should display all active employees
   - Test search by entering name in search box
   - Test filter by selecting department
   - Test "Include Inactive" checkbox

5. **Create Employee**
   - Click "Create New Employee" button
   - Fill out form with valid data:
     - First Name: `John`
     - Last Name: `Doe`
     - Email: `john.doe@company.com`
     - Phone: `555-1234`
     - Department: `IT`
     - Position: `Developer`
     - Salary: `75000`
     - Hire Date: Select a date
   - Click "Create Employee"
   - Should redirect to employee list with success message

6. **Test Validation**
   - Click "Create New Employee"
   - Leave required fields empty and submit
   - Should see red validation messages
   - Enter invalid email (e.g., `notanemail`)
   - Enter salary outside range (e.g., `2000000`)
   - Validation should prevent submission

7. **View Employee Details**
   - Click "Details" button on any employee
   - Should display all employee information in read-only view

8. **Edit Employee**
   - Click "Edit" button on any employee
   - Modify some fields
   - Click "Save Changes"
   - Should redirect to list with success message

9. **Delete Employee**
   - Click "Delete" button on any employee
   - Confirmation page should appear
   - Click "Delete" to confirm
   - Employee should be marked inactive (soft delete)
   - To verify: Check "Include Inactive" and search for employee

10. **Logout**
    - Click "Logout" button
    - Should redirect to home page
    - Navigation should show "Login" and "Register" again

### Test REST API (Existing Functionality)

The REST API endpoints still work alongside MVC:

1. **Swagger UI**
   - Navigate to `https://localhost:5001/swagger`
   - Should display API documentation

2. **Get JWT Token**
   ```bash
   curl -X POST https://localhost:5001/api/auth/login \
     -H "Content-Type: application/json" \
     -d '{"username":"admin","password":"Admin@123"}'
   ```

3. **Get Employees**
   ```bash
   curl -X GET https://localhost:5001/api/employees \
     -H "Authorization: Bearer {token}"
   ```

### Validation Testing Scenarios

1. **Client-Side Validation**
   - Open browser developer tools (F12)
   - Try to submit form with empty required fields
   - Validation errors should appear instantly without server request

2. **Server-Side Validation**
   - Disable JavaScript in browser
   - Submit invalid form
   - Server should still validate and return errors

3. **Duplicate Email**
   - Create employee with email `duplicate@test.com`
   - Try to create another employee with same email
   - Should see "Email already exists" error

4. **Password Complexity**
   - Try registering with weak password (`password`)
   - Should see validation error
   - Try with strong password (`Test@123`)
   - Should succeed

### Session Testing

1. **Login Persistence**
   - Login with credentials
   - Navigate to different pages
   - Username should remain in navigation

2. **Session Timeout**
   - Login and wait 30 minutes (session timeout)
   - Try to navigate to employees page
   - May need to login again (depending on configuration)

3. **Logout**
   - Click logout
   - Try to navigate back to employees
   - Should still work (no authentication required for MVC currently)

---

## Summary of Changes

### Files Added

**Repositories:**
- `Repositories/IEmployeeRepository.cs` - Employee repository interface
- `Repositories/EmployeeRepository.cs` - Employee repository implementation
- `Repositories/IUserRepository.cs` - User repository interface
- `Repositories/UserRepository.cs` - User repository implementation

**ViewModels:**
- `ViewModels/EmployeeViewModel.cs` - Employee form model with validation
- `ViewModels/UserViewModel.cs` - User models (UserViewModel, RegisterViewModel, LoginViewModel)
- `ViewModels/EmployeeListViewModel.cs` - Employee list with filter state

**MVC Controllers:**
- `Controllers/MVC/EmployeesController.cs` - Employee CRUD operations
- `Controllers/MVC/AccountController.cs` - Authentication and registration
- `Controllers/MVC/HomeController.cs` - Home and privacy pages

**Views:**
- `Views/_ViewStart.cshtml` - Sets default layout
- `Views/_ViewImports.cshtml` - Global using statements and tag helpers
- `Views/Shared/_Layout.cshtml` - Master layout page
- `Views/Shared/_Notifications.cshtml` - TempData message display
- `Views/Shared/_ValidationScriptsPartial.cshtml` - Validation scripts
- `Views/Shared/_EmployeeInfo.cshtml` - Employee summary card
- `Views/Shared/_EmployeeFormHelp.cshtml` - Form help text
- `Views/Home/Index.cshtml` - Home page
- `Views/Home/Privacy.cshtml` - Privacy page
- `Views/Employees/Index.cshtml` - Employee list with search
- `Views/Employees/Create.cshtml` - Create employee form
- `Views/Employees/Edit.cshtml` - Edit employee form
- `Views/Employees/Details.cshtml` - Employee details view
- `Views/Employees/Delete.cshtml` - Delete confirmation
- `Views/Account/Login.cshtml` - Login form
- `Views/Account/Register.cshtml` - Registration form

**Tag Helpers:**
- `TagHelpers/EmployeeStatusTagHelper.cs` - Active/inactive badge
- `TagHelpers/AlertTagHelper.cs` - Bootstrap alert component
- `TagHelpers/CardTagHelper.cs` - Bootstrap card component
- `TagHelpers/ActionButtonTagHelper.cs` - Action button with icon

**Static Files:**
- `wwwroot/css/site.css` - Custom styles
- `wwwroot/js/site.js` - Custom JavaScript (placeholder)

### Files Modified

**Program.cs:**
- Added `AddControllersWithViews()` for MVC support
- Added session configuration (`AddSession`)
- Registered repositories in DI container
- Added `UseStaticFiles()` middleware
- Added `UseSession()` middleware
- Added `MapControllerRoute` for MVC routing
- Added exception handler for production

### Key Features Implemented

✅ **Repository Pattern** - Clean data access abstraction
✅ **ViewModels with Validation** - Client and server-side validation
✅ **MVC Controllers** - Full CRUD operations
✅ **URLs & Routing** - Convention-based routing
✅ **Layout Pages** - Consistent UI structure
✅ **Tag Helpers** - Built-in and 4 custom tag helpers
✅ **Partial Views** - Reusable view components
✅ **Forms & Post-backs** - Anti-forgery token protection
✅ **Client Validation** - jQuery Validate
✅ **Server Validation** - DataAnnotations
✅ **Session Management** - User authentication state
✅ **TempData Messages** - Success/error notifications

---

## Next Steps

1. **Add Authorization**
   - Implement role-based authorization
   - Restrict actions based on user roles (Admin, Marketing, Sales, Accounting)
   - Add `[Authorize]` attributes to controllers/actions

2. **Enhance UI**
   - Add more interactive features with JavaScript
   - Implement AJAX for smoother UX
   - Add data tables with sorting/pagination

3. **Add More Features**
   - Employee search with autocomplete
   - Export to Excel/PDF
   - Employee photo upload
   - Audit logging

4. **Testing**
   - Write unit tests for repositories
   - Write integration tests for controllers
   - Add UI tests with Selenium

5. **Performance**
   - Add caching for frequently accessed data
   - Optimize database queries
   - Add pagination for large lists

---

## Conclusion

The Employee Management application now has a complete MVC web interface alongside the existing REST API. Users can manage employees through either the web interface or API endpoints. The implementation follows ASP.NET Core best practices with clean architecture, proper validation, and reusable components.

**Key Takeaways:**
- Repository Pattern provides clean separation between data access and business logic
- ViewModels with DataAnnotations enable both client and server validation
- Tag Helpers reduce code repetition and improve maintainability
- Partial Views promote code reuse across multiple pages
- Layout Pages ensure consistent UI structure
- Form handling with anti-forgery tokens protects against CSRF attacks
- Session management maintains user authentication state

The application is ready for further enhancements and can serve as a foundation for more complex enterprise applications.
