using Microsoft.AspNetCore.Mvc;
using Employees.Models;
using Employees.ViewModels;
using Employees.Repositories;

namespace Employees.Controllers.MVC;

public class EmployeesController : Controller
{
    private readonly IEmployeeRepository _repository;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(IEmployeeRepository repository, ILogger<EmployeesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    // GET: /Employees
    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, string? department, bool includeInactive = false)
    {
        try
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
            else
            {
                employees = await _repository.GetAllAsync(includeInactive);
            }

            var viewModel = new EmployeeListViewModel
            {
                Employees = employees.Select(MapToViewModel),
                SearchTerm = searchTerm,
                Department = department,
                IncludeInactive = includeInactive,
                TotalCount = employees.Count()
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving employees");
            TempData["ErrorMessage"] = "An error occurred while retrieving employees.";
            return View(new EmployeeListViewModel());
        }
    }

    // GET: /Employees/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var employee = await _repository.GetByIdAsync(id);

        if (employee == null)
        {
            TempData["ErrorMessage"] = "Employee not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(MapToViewModel(employee));
    }

    // GET: /Employees/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new EmployeeViewModel { HireDate = DateTime.Now });
    }

    // POST: /Employees/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Check for duplicate email
            if (await _repository.EmailExistsAsync(model.Email))
            {
                ModelState.AddModelError("Email", "An employee with this email already exists.");
                return View(model);
            }

            var employee = MapToEntity(model);
            await _repository.CreateAsync(employee);

            TempData["SuccessMessage"] = $"Employee {employee.FirstName} {employee.LastName} created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating employee");
            ModelState.AddModelError("", "An error occurred while creating the employee.");
            return View(model);
        }
    }

    // GET: /Employees/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var employee = await _repository.GetByIdAsync(id);

        if (employee == null)
        {
            TempData["ErrorMessage"] = "Employee not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(MapToViewModel(employee));
    }

    // POST: /Employees/Edit/5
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

        try
        {
            var existingEmployee = await _repository.GetByIdAsync(id);
            if (existingEmployee == null)
            {
                TempData["ErrorMessage"] = "Employee not found.";
                return RedirectToAction(nameof(Index));
            }

            // Check for duplicate email
            if (await _repository.EmailExistsAsync(model.Email, id))
            {
                ModelState.AddModelError("Email", "An employee with this email already exists.");
                return View(model);
            }

            // Update properties
            existingEmployee.FirstName = model.FirstName;
            existingEmployee.LastName = model.LastName;
            existingEmployee.Email = model.Email;
            existingEmployee.Phone = model.Phone;
            existingEmployee.Department = model.Department;
            existingEmployee.Position = model.Position;
            existingEmployee.Salary = model.Salary;
            existingEmployee.HireDate = model.HireDate;
            existingEmployee.IsActive = model.IsActive;

            await _repository.UpdateAsync(existingEmployee);

            TempData["SuccessMessage"] = $"Employee {existingEmployee.FirstName} {existingEmployee.LastName} updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating employee {Id}", id);
            ModelState.AddModelError("", "An error occurred while updating the employee.");
            return View(model);
        }
    }

    // GET: /Employees/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var employee = await _repository.GetByIdAsync(id);

        if (employee == null)
        {
            TempData["ErrorMessage"] = "Employee not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(MapToViewModel(employee));
    }

    // POST: /Employees/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            var employee = await _repository.GetByIdAsync(id);
            if (employee == null)
            {
                TempData["ErrorMessage"] = "Employee not found.";
                return RedirectToAction(nameof(Index));
            }

            var fullName = $"{employee.FirstName} {employee.LastName}";
            await _repository.DeleteAsync(id);

            TempData["SuccessMessage"] = $"Employee {fullName} deactivated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting employee {Id}", id);
            TempData["ErrorMessage"] = "An error occurred while deleting the employee.";
            return RedirectToAction(nameof(Index));
        }
    }

    // Helper methods for mapping
    private static EmployeeViewModel MapToViewModel(Employee employee)
    {
        return new EmployeeViewModel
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

    private static Employee MapToEntity(EmployeeViewModel model)
    {
        return new Employee
        {
            Id = model.Id,
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            Phone = model.Phone,
            Department = model.Department,
            Position = model.Position,
            Salary = model.Salary,
            HireDate = model.HireDate,
            IsActive = model.IsActive
        };
    }
}
