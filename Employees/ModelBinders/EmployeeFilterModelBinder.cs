using Microsoft.AspNetCore.Mvc.ModelBinding;
using Employees.ViewModels;

namespace Employees.ModelBinders;

/// <summary>
/// Custom Model Binder for EmployeeFilterViewModel
/// Demonstrates custom model binding logic
/// </summary>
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

        // Bind Department
        var departmentValue = bindingContext.ValueProvider.GetValue("department");
        if (departmentValue != ValueProviderResult.None)
        {
            model.Department = departmentValue.FirstValue;
        }

        // Bind MinSalary with validation
        var minSalaryValue = bindingContext.ValueProvider.GetValue("minSalary");
        if (minSalaryValue != ValueProviderResult.None && 
            decimal.TryParse(minSalaryValue.FirstValue, out var minSalary))
        {
            model.MinSalary = minSalary >= 0 ? minSalary : null;
        }

        // Bind MaxSalary with validation
        var maxSalaryValue = bindingContext.ValueProvider.GetValue("maxSalary");
        if (maxSalaryValue != ValueProviderResult.None && 
            decimal.TryParse(maxSalaryValue.FirstValue, out var maxSalary))
        {
            model.MaxSalary = maxSalary >= 0 ? maxSalary : null;
        }

        // Bind HireDateFrom
        var hireDateFromValue = bindingContext.ValueProvider.GetValue("hireDateFrom");
        if (hireDateFromValue != ValueProviderResult.None && 
            DateTime.TryParse(hireDateFromValue.FirstValue, out var hireDateFrom))
        {
            model.HireDateFrom = hireDateFrom;
        }

        // Bind HireDateTo
        var hireDateToValue = bindingContext.ValueProvider.GetValue("hireDateTo");
        if (hireDateToValue != ValueProviderResult.None && 
            DateTime.TryParse(hireDateToValue.FirstValue, out var hireDateTo))
        {
            model.HireDateTo = hireDateTo;
        }

        // Bind IncludeInactive
        var includeInactiveValue = bindingContext.ValueProvider.GetValue("includeInactive");
        if (includeInactiveValue != ValueProviderResult.None)
        {
            model.IncludeInactive = includeInactiveValue.FirstValue?.ToLower() == "true";
        }

        // Bind PageNumber with default
        var pageNumberValue = bindingContext.ValueProvider.GetValue("pageNumber");
        if (pageNumberValue != ValueProviderResult.None && 
            int.TryParse(pageNumberValue.FirstValue, out var pageNumber))
        {
            model.PageNumber = pageNumber > 0 ? pageNumber : 1;
        }

        // Bind PageSize with constraints
        var pageSizeValue = bindingContext.ValueProvider.GetValue("pageSize");
        if (pageSizeValue != ValueProviderResult.None && 
            int.TryParse(pageSizeValue.FirstValue, out var pageSize))
        {
            // Limit page size between 5 and 100
            model.PageSize = Math.Max(5, Math.Min(100, pageSize));
        }

        // Bind SortBy with validation
        var sortByValue = bindingContext.ValueProvider.GetValue("sortBy");
        if (sortByValue != ValueProviderResult.None)
        {
            var allowedSortFields = new[] { "FirstName", "LastName", "Email", "Department", "Salary", "HireDate" };
            var sortBy = sortByValue.FirstValue ?? "LastName";
            model.SortBy = allowedSortFields.Contains(sortBy) ? sortBy : "LastName";
        }

        // Bind SortOrder
        var sortOrderValue = bindingContext.ValueProvider.GetValue("sortOrder");
        if (sortOrderValue != ValueProviderResult.None)
        {
            var sortOrder = sortOrderValue.FirstValue?.ToLower();
            model.SortOrder = sortOrder == "desc" ? "desc" : "asc";
        }

        bindingContext.Result = ModelBindingResult.Success(model);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Model Binder Provider for EmployeeFilterModelBinder
/// </summary>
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
