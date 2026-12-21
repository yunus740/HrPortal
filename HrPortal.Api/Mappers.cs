using HrPortal.Common.Dtos;
using HrPortal.Common.Models;

namespace HrPortal.Api;

public static class Mappers
{
    // Maaş yalnızca İK/Admin'e (ve kişinin kendisine) gösterilir.
    public static EmployeeDto ToDto(Employee e, bool includeSalary) => new(
        e.Id, e.FullName, e.Email, e.Role, e.IsActive, e.Phone,
        e.DepartmentId, e.Department?.Name ?? "", e.JobTitleId, e.JobTitle?.Title ?? "",
        e.HireDate, includeSalary ? (decimal?)e.Salary : null, e.AnnualLeaveDays);
}
