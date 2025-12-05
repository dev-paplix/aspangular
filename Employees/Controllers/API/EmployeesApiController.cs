using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Employees.Models;
using Employees.Repositories;
using Employees.ViewModels;
using System.Diagnostics;

namespace Employees.Controllers.API;

/// <summary>
/// RESTful API Controller with:
/// - Attribute routing
/// - Content negotiation
/// - Proper HTTP verbs
/// - HATEOAS principles
/// - Advanced filtering
/// </summary>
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

    /// <summary>
    /// Get all employees with advanced filtering and pagination
    /// </summary>
    /// <param name="filter">Filter criteria</param>
    /// <returns>Paginated list of employees</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PaginatedViewModel<EmployeeViewModel>>>> GetEmployees(
        [FromQuery] EmployeeFilterViewModel filter)
    {
        var stopwatch = Stopwatch.StartNew();
        
        var employees = await _repository.GetAllAsync();

        // Apply filters
        var filtered = ApplyFilters(employees, filter);

        // Apply sorting
        filtered = ApplySorting(filtered, filter.SortBy, filter.SortOrder);

        // Get total count before pagination
        var totalCount = filtered.Count();

        // Apply pagination
        var paginated = filtered
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToList();

        stopwatch.Stop();

        var result = new PaginatedViewModel<EmployeeViewModel>
        {
            Items = paginated.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize
        };

        var response = new ApiResponse<PaginatedViewModel<EmployeeViewModel>>
        {
            Success = true,
            Data = result,
            Message = "Employees retrieved successfully",
            Timestamp = DateTime.UtcNow,
            Duration = stopwatch.ElapsedMilliseconds,
            Links = new Dictionary<string, string>
            {
                { "self", Url.Action(nameof(GetEmployees), new { filter }) ?? "" },
                { "first", GeneratePaginationLink(filter, 1) },
                { "last", GeneratePaginationLink(filter, result.TotalPages) }
            }
        };

        if (result.HasNextPage)
        {
            response.Links.Add("next", GeneratePaginationLink(filter, filter.PageNumber + 1));
        }

        if (result.HasPreviousPage)
        {
            response.Links.Add("prev", GeneratePaginationLink(filter, filter.PageNumber - 1));
        }

        return Ok(response);
    }

    /// <summary>
    /// Get employee by ID
    /// </summary>
    [HttpGet("{id:int}", Name = "GetEmployeeById")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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
            Data = MapToDto(employee),
            Message = "Employee retrieved successfully",
            Timestamp = DateTime.UtcNow,
            Links = new Dictionary<string, string>
            {
                { "self", Url.Link("GetEmployeeById", new { id }) ?? "" },
                { "update", Url.Link("UpdateEmployee", new { id }) ?? "" },
                { "delete", Url.Link("DeleteEmployee", new { id }) ?? "" },
                { "all", Url.Action(nameof(GetEmployees)) ?? "" }
            }
        });
    }

    /// <summary>
    /// Search employees by term
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SearchResultViewModel>>> Search(
        [FromQuery] string term)
    {
        var stopwatch = Stopwatch.StartNew();
        
        var results = string.IsNullOrWhiteSpace(term) 
            ? await _repository.GetAllAsync()
            : await _repository.SearchAsync(term);

        stopwatch.Stop();

        var employees = results.ToList();
        var viewModel = new SearchResultViewModel
        {
            Results = employees.Select(e => MapToViewModel(e)).ToList(),
            SearchTerm = term ?? "",
            ResultCount = employees.Count,
            SearchDurationMs = stopwatch.ElapsedMilliseconds,
            FacetsByDepartment = employees
                .GroupBy(e => e.Department)
                .ToDictionary(g => g.Key, g => g.Count())
        };

        return Ok(new ApiResponse<SearchResultViewModel>
        {
            Success = true,
            Data = viewModel,
            Message = $"Found {viewModel.ResultCount} results",
            Timestamp = DateTime.UtcNow,
            Duration = stopwatch.ElapsedMilliseconds
        });
    }

    /// <summary>
    /// Get employees by department
    /// </summary>
    [HttpGet("department/{department}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<EmployeeViewModel>>>> GetByDepartment(string department)
    {
        var employees = await _repository.GetByDepartmentAsync(department);
        
        return Ok(new ApiResponse<List<EmployeeViewModel>>
        {
            Success = true,
            Data = employees.Select(MapToDto).ToList(),
            Message = $"Retrieved {employees.Count()} employees from {department}",
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Create new employee
    /// </summary>
    [HttpPost(Name = "CreateEmployee")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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
                    .ToList(),
                Timestamp = DateTime.UtcNow
            });
        }

        if (await _repository.EmailExistsAsync(dto.Email))
        {
            return BadRequest(new ApiResponse<EmployeeViewModel>
            {
                Success = false,
                Message = "Email already exists",
                Timestamp = DateTime.UtcNow
            });
        }

        var employee = MapToEntity(dto);
        var created = await _repository.CreateAsync(employee);

        var response = new ApiResponse<EmployeeViewModel>
        {
            Success = true,
            Data = MapToDto(created),
            Message = "Employee created successfully",
            Timestamp = DateTime.UtcNow,
            Links = new Dictionary<string, string>
            {
                { "self", Url.Link("GetEmployeeById", new { id = created.Id }) ?? "" },
                { "update", Url.Link("UpdateEmployee", new { id = created.Id }) ?? "" },
                { "delete", Url.Link("DeleteEmployee", new { id = created.Id }) ?? "" }
            }
        };

        return CreatedAtRoute("GetEmployeeById", new { id = created.Id }, response);
    }

    /// <summary>
    /// Update employee
    /// </summary>
    [HttpPut("{id:int}", Name = "UpdateEmployee")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EmployeeViewModel>>> UpdateEmployee(
        int id, 
        [FromBody] EmployeeViewModel dto)
    {
        if (id != dto.Id)
        {
            return BadRequest(new ApiResponse<EmployeeViewModel>
            {
                Success = false,
                Message = "ID mismatch",
                Timestamp = DateTime.UtcNow
            });
        }

        var existing = await _repository.GetByIdAsync(id);
        if (existing == null)
        {
            return NotFound(new ApiResponse<EmployeeViewModel>
            {
                Success = false,
                Message = $"Employee with ID {id} not found",
                Timestamp = DateTime.UtcNow
            });
        }

        if (await _repository.EmailExistsAsync(dto.Email, id))
        {
            return BadRequest(new ApiResponse<EmployeeViewModel>
            {
                Success = false,
                Message = "Email already exists",
                Timestamp = DateTime.UtcNow
            });
        }

        var employee = MapToEntity(dto);
        var updated = await _repository.UpdateAsync(employee);

        return Ok(new ApiResponse<EmployeeViewModel>
        {
            Success = true,
            Data = MapToDto(updated),
            Message = "Employee updated successfully",
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Partial update employee (PATCH)
    /// </summary>
    [HttpPatch("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EmployeeViewModel>>> PatchEmployee(
        int id,
        [FromBody] Dictionary<string, object> updates)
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

        // Apply partial updates
        foreach (var update in updates)
        {
            var property = typeof(Employee).GetProperty(update.Key);
            if (property != null && property.CanWrite)
            {
                var value = Convert.ChangeType(update.Value, property.PropertyType);
                property.SetValue(employee, value);
            }
        }

        var updated = await _repository.UpdateAsync(employee);

        return Ok(new ApiResponse<EmployeeViewModel>
        {
            Success = true,
            Data = MapToDto(updated),
            Message = "Employee partially updated successfully",
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Delete employee (soft delete)
    /// </summary>
    [HttpDelete("{id:int}", Name = "DeleteEmployee")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> DeleteEmployee(int id)
    {
        var result = await _repository.DeleteAsync(id);
        
        if (!result)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = $"Employee with ID {id} not found",
                Timestamp = DateTime.UtcNow
            });
        }

        return Ok(new ApiResponse<object>
        {
            Success = true,
            Message = "Employee deleted successfully",
            Timestamp = DateTime.UtcNow
        });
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
        var sorted = sortBy switch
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

        return sorted;
    }

    private string GeneratePaginationLink(EmployeeFilterViewModel filter, int pageNumber)
    {
        return Url.Action(nameof(GetEmployees), new
        {
            searchTerm = filter.SearchTerm,
            department = filter.Department,
            minSalary = filter.MinSalary,
            maxSalary = filter.MaxSalary,
            hireDateFrom = filter.HireDateFrom,
            hireDateTo = filter.HireDateTo,
            includeInactive = filter.IncludeInactive,
            pageNumber,
            pageSize = filter.PageSize,
            sortBy = filter.SortBy,
            sortOrder = filter.SortOrder
        }) ?? "";
    }

    private EmployeeViewModel MapToDto(Employee employee) => new()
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
        IsActive = employee.IsActive
    };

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

    private Employee MapToEntity(EmployeeViewModel dto) => new()
    {
        Id = dto.Id,
        FirstName = dto.FirstName,
        LastName = dto.LastName,
        Email = dto.Email,
        Phone = dto.Phone,
        Department = dto.Department,
        Position = dto.Position,
        Salary = dto.Salary,
        HireDate = dto.HireDate,
        IsActive = dto.IsActive,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}

/// <summary>
/// Standard API Response wrapper
/// </summary>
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
