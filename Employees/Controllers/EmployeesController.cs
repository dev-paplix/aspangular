using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Employees.Data;
using Employees.Models;
using Employees.DTOs;

namespace Employees.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(AppDbContext context, ILogger<EmployeesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: api/employees
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<EmployeeResponseDto>>>> GetAllEmployees(
        [FromQuery] bool includeInactive = false)
    {
        try
        {
            var query = _context.Employees.AsQueryable();

            if (!includeInactive)
            {
                query = query.Where(e => e.IsActive);
            }

            var employees = await query
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToListAsync();

            var employeeDtos = employees.Select(e => MapToDto(e)).ToList();

            return Ok(new ApiResponse<IEnumerable<EmployeeResponseDto>>
            {
                Success = true,
                Message = "Employees retrieved successfully",
                Data = employeeDtos
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving employees");
            return StatusCode(500, new ApiResponse<IEnumerable<EmployeeResponseDto>>
            {
                Success = false,
                Message = "An error occurred while retrieving employees"
            });
        }
    }

    // GET: api/employees/5
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<EmployeeResponseDto>>> GetEmployee(int id)
    {
        try
        {
            var employee = await _context.Employees.FindAsync(id);

            if (employee == null)
            {
                return NotFound(new ApiResponse<EmployeeResponseDto>
                {
                    Success = false,
                    Message = "Employee not found"
                });
            }

            return Ok(new ApiResponse<EmployeeResponseDto>
            {
                Success = true,
                Message = "Employee retrieved successfully",
                Data = MapToDto(employee)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving employee {Id}", id);
            return StatusCode(500, new ApiResponse<EmployeeResponseDto>
            {
                Success = false,
                Message = "An error occurred while retrieving the employee"
            });
        }
    }

    // POST: api/employees
    [HttpPost]
    public async Task<ActionResult<ApiResponse<EmployeeResponseDto>>> CreateEmployee(EmployeeCreateDto dto)
    {
        try
        {
            // Check if email already exists
            if (await _context.Employees.AnyAsync(e => e.Email == dto.Email))
            {
                return BadRequest(new ApiResponse<EmployeeResponseDto>
                {
                    Success = false,
                    Message = "An employee with this email already exists"
                });
            }

            var employee = new Employee
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                Phone = dto.Phone,
                Department = dto.Department,
                Position = dto.Position,
                Salary = dto.Salary,
                HireDate = dto.HireDate,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetEmployee), new { id = employee.Id },
                new ApiResponse<EmployeeResponseDto>
                {
                    Success = true,
                    Message = "Employee created successfully",
                    Data = MapToDto(employee)
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating employee");
            return StatusCode(500, new ApiResponse<EmployeeResponseDto>
            {
                Success = false,
                Message = "An error occurred while creating the employee"
            });
        }
    }

    // PUT: api/employees/5
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<EmployeeResponseDto>>> UpdateEmployee(int id, EmployeeUpdateDto dto)
    {
        try
        {
            var employee = await _context.Employees.FindAsync(id);

            if (employee == null)
            {
                return NotFound(new ApiResponse<EmployeeResponseDto>
                {
                    Success = false,
                    Message = "Employee not found"
                });
            }

            // Check if email is being changed and if it already exists
            if (dto.Email != null && dto.Email != employee.Email)
            {
                if (await _context.Employees.AnyAsync(e => e.Email == dto.Email && e.Id != id))
                {
                    return BadRequest(new ApiResponse<EmployeeResponseDto>
                    {
                        Success = false,
                        Message = "An employee with this email already exists"
                    });
                }
                employee.Email = dto.Email;
            }

            // Update only the fields that are provided
            if (dto.FirstName != null) employee.FirstName = dto.FirstName;
            if (dto.LastName != null) employee.LastName = dto.LastName;
            if (dto.Phone != null) employee.Phone = dto.Phone;
            if (dto.Department != null) employee.Department = dto.Department;
            if (dto.Position != null) employee.Position = dto.Position;
            if (dto.Salary.HasValue) employee.Salary = dto.Salary.Value;
            if (dto.HireDate.HasValue) employee.HireDate = dto.HireDate.Value;
            if (dto.IsActive.HasValue) employee.IsActive = dto.IsActive.Value;

            employee.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new ApiResponse<EmployeeResponseDto>
            {
                Success = true,
                Message = "Employee updated successfully",
                Data = MapToDto(employee)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating employee {Id}", id);
            return StatusCode(500, new ApiResponse<EmployeeResponseDto>
            {
                Success = false,
                Message = "An error occurred while updating the employee"
            });
        }
    }

    // DELETE: api/employees/5
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteEmployee(int id)
    {
        try
        {
            var employee = await _context.Employees.FindAsync(id);

            if (employee == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Employee not found"
                });
            }

            // Soft delete - just mark as inactive
            employee.IsActive = false;
            employee.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Employee deactivated successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting employee {Id}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "An error occurred while deleting the employee"
            });
        }
    }

    // DELETE: api/employees/5/permanent
    [HttpDelete("{id}/permanent")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteEmployeePermanent(int id)
    {
        try
        {
            var employee = await _context.Employees.FindAsync(id);

            if (employee == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Employee not found"
                });
            }

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Employee permanently deleted"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error permanently deleting employee {Id}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "An error occurred while deleting the employee"
            });
        }
    }

    private static EmployeeResponseDto MapToDto(Employee employee)
    {
        return new EmployeeResponseDto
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
}
