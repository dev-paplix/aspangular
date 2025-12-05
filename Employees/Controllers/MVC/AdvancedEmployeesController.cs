using Microsoft.AspNetCore.Mvc;
using Employees.Models;
using Employees.ViewModels;
using Employees.Repositories;

namespace Employees.Controllers.MVC;

/// <summary>
/// Advanced Employees Controller with filtering and AJAX support
/// Route: /AdvancedEmployees/*
/// </summary>
[Route("AdvancedEmployees")]
public class AdvancedEmployeesController : Controller
{
    private readonly IEmployeeRepository _repository;
    private readonly ILogger<AdvancedEmployeesController> _logger;

    public AdvancedEmployeesController(
        IEmployeeRepository repository,
        ILogger<AdvancedEmployeesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Index with advanced filtering using custom model binder
    /// GET: /AdvancedEmployees
    /// </summary>
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(
        [ModelBinder(typeof(Employees.ModelBinders.EmployeeFilterModelBinder))] 
        EmployeeFilterViewModel filter)
    {
        _logger.LogInformation("Filtering employees with: {@Filter}", filter);

        var employees = await _repository.GetAllAsync();

        // Apply filters
        employees = ApplyFilters(employees, filter);

        // Apply sorting
        employees = ApplySorting(employees, filter.SortBy, filter.SortOrder);

        // Get total count
        var totalCount = employees.Count();

        // Apply pagination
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

        ViewBag.Filter = filter;
        ViewBag.Departments = await _repository.GetDepartmentsAsync();

        return View(viewModel);
    }

    /// <summary>
    /// Filter employees via AJAX
    /// GET: /AdvancedEmployees/FilterAjax
    /// </summary>
    [HttpGet("FilterAjax")]
    public async Task<IActionResult> FilterAjax(
        [ModelBinder(typeof(Employees.ModelBinders.EmployeeFilterModelBinder))] 
        EmployeeFilterViewModel filter)
    {
        var employees = await _repository.GetAllAsync();
        
        employees = ApplyFilters(employees, filter);
        employees = ApplySorting(employees, filter.SortBy, filter.SortOrder);

        var totalCount = employees.Count();
        var paginated = employees
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(MapToViewModel)
            .ToList();

        return Json(new
        {
            success = true,
            data = paginated,
            totalCount,
            pageNumber = filter.PageNumber,
            pageSize = filter.PageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize)
        });
    }

    /// <summary>
    /// Quick search via AJAX
    /// GET: /AdvancedEmployees/QuickSearch?term=john
    /// </summary>
    [HttpGet("QuickSearch")]
    public async Task<IActionResult> QuickSearch(string term)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
        {
            return Json(new { success = false, message = "Search term too short" });
        }

        var results = await _repository.SearchAsync(term);
        var employees = results.Take(10).Select(e => new
        {
            id = e.Id,
            name = $"{e.FirstName} {e.LastName}",
            email = e.Email,
            department = e.Department,
            position = e.Position
        });

        return Json(new { success = true, results = employees });
    }

    /// <summary>
    /// Get employee details via AJAX
    /// GET: /AdvancedEmployees/GetDetails/5
    /// </summary>
    [HttpGet("GetDetails/{id:int}")]
    public async Task<IActionResult> GetDetails(int id)
    {
        var employee = await _repository.GetByIdAsync(id);
        
        if (employee == null)
        {
            return Json(new { success = false, message = "Employee not found" });
        }

        return Json(new
        {
            success = true,
            data = MapToViewModel(employee)
        });
    }

    /// <summary>
    /// Get departments for dropdown
    /// GET: /AdvancedEmployees/GetDepartments
    /// </summary>
    [HttpGet("GetDepartments")]
    public async Task<IActionResult> GetDepartments()
    {
        var departments = await _repository.GetDepartmentsAsync();
        return Json(new { success = true, departments });
    }

    /// <summary>
    /// Get salary statistics
    /// GET: /AdvancedEmployees/SalaryStats?department=IT
    /// </summary>
    [HttpGet("SalaryStats")]
    public async Task<IActionResult> SalaryStats(string? department = null)
    {
        var employees = await _repository.GetAllAsync();
        
        if (!string.IsNullOrWhiteSpace(department))
        {
            employees = employees.Where(e => e.Department == department);
        }

        var active = employees.Where(e => e.IsActive).ToList();

        var stats = new
        {
            count = active.Count,
            min = active.Any() ? active.Min(e => e.Salary) : 0,
            max = active.Any() ? active.Max(e => e.Salary) : 0,
            average = active.Any() ? active.Average(e => e.Salary) : 0,
            total = active.Sum(e => e.Salary)
        };

        return Json(new { success = true, stats });
    }

    /// <summary>
    /// Bulk update status via AJAX
    /// POST: /AdvancedEmployees/BulkUpdateStatus
    /// </summary>
    [HttpPost("BulkUpdateStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkUpdateStatus([FromBody] BulkUpdateRequest request)
    {
        try
        {
            int updated = 0;
            foreach (var id in request.EmployeeIds)
            {
                var employee = await _repository.GetByIdAsync(id);
                if (employee != null)
                {
                    employee.IsActive = request.IsActive;
                    await _repository.UpdateAsync(employee);
                    updated++;
                }
            }

            return Json(new
            {
                success = true,
                message = $"Updated {updated} employees",
                count = updated
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during bulk update");
            return Json(new { success = false, message = "Update failed" });
        }
    }

    // Helper methods
    private IEnumerable<Employee> ApplyFilters(IEnumerable<Employee> employees, EmployeeFilterViewModel filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            employees = employees.Where(e =>
                e.FirstName.Contains(filter.SearchTerm, StringComparison.OrdinalIgnoreCase) ||
                e.LastName.Contains(filter.SearchTerm, StringComparison.OrdinalIgnoreCase) ||
                e.Email.Contains(filter.SearchTerm, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.Department))
        {
            employees = employees.Where(e => e.Department == filter.Department);
        }

        if (filter.MinSalary.HasValue)
        {
            employees = employees.Where(e => e.Salary >= filter.MinSalary.Value);
        }

        if (filter.MaxSalary.HasValue)
        {
            employees = employees.Where(e => e.Salary <= filter.MaxSalary.Value);
        }

        if (filter.HireDateFrom.HasValue)
        {
            employees = employees.Where(e => e.HireDate >= filter.HireDateFrom.Value);
        }

        if (filter.HireDateTo.HasValue)
        {
            employees = employees.Where(e => e.HireDate <= filter.HireDateTo.Value);
        }

        if (!filter.IncludeInactive)
        {
            employees = employees.Where(e => e.IsActive);
        }

        return employees;
    }

    private IEnumerable<Employee> ApplySorting(IEnumerable<Employee> employees, string sortBy, string sortOrder)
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

    private EmployeeViewModel MapToViewModel(Employee employee) => new()
    {
        Id = employee.Id,
        FirstName = employee.FirstName,
        LastName = employee.LastName,
        Email = employee.Email,
        Phone = employee.Phone,
        Department = employee.Department,
        Position = employee.Position,
        Salary = employee.Salary,
        HireDate = employee.HireDate,
        IsActive = employee.IsActive,
        CreatedAt = employee.CreatedAt,
        UpdatedAt = employee.UpdatedAt
    };
}

public class BulkUpdateRequest
{
    public List<int> EmployeeIds { get; set; } = new();
    public bool IsActive { get; set; }
}
