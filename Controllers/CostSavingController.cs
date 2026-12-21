using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Infrastructure;
using TaskTracker.Models.Entities;

namespace TaskTracker.Controllers;

[Authorize]
public class CostSavingController : Controller
{
    private readonly ICostSavingDataAccess _dataAccess;
    private readonly IEmployeeDataAccess _employeeDataAccess;
    private readonly ADService _adService;

    public CostSavingController(ICostSavingDataAccess dataAccess, IEmployeeDataAccess employeeDataAccess, ADService adService)
    {
        _dataAccess = dataAccess;
        _employeeDataAccess = employeeDataAccess;
        _adService = adService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        ViewBag.MySavings = await _dataAccess.GetMySavings(lanId);
        ViewBag.AllSavings = await _dataAccess.GetAllSavings();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await LoadDropdowns(lanId);
        return View(new CostSaving { DateOfRealisation = DateTime.Now, ProposedDate = DateTime.Now });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CostSaving model)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        if (string.IsNullOrWhiteSpace(model.ProjectName) || model.YearOfSaving < 2020)
        {
            TempData["ErrorMessage"] = "Please fill all required fields.";
            await LoadDropdowns(lanId);
            return View(model);
        }

        try
        {
            // Calculate Period from DateOfRealisation + Frequency
            model.Period = CalculatePeriod(model);
            await _dataAccess.Insert(model, lanId);
            TempData["SuccessMessage"] = "Cost Saving created successfully!";
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error: {ex.Message} | Inner: {ex.InnerException?.Message}";
            await LoadDropdowns(lanId);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var item = await _dataAccess.GetById(id);
        if (item == null || !item.CreatedBy.Equals(lanId, StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "Not found or access denied.";
            return RedirectToAction("Index");
        }
        await LoadDropdowns(lanId);
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CostSaving model)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (string.IsNullOrWhiteSpace(model.ProjectName))
        {
            TempData["ErrorMessage"] = "Please fill all required fields.";
            await LoadDropdowns(lanId);
            return View(model);
        }
        model.Period = CalculatePeriod(model);
        await _dataAccess.Update(model, lanId);
        TempData["SuccessMessage"] = "Cost Saving updated!";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> GetSubDepartments(int departmentId)
    {
        var subs = await _dataAccess.GetSubDepartments(departmentId);
        return Json(subs.Select(s => new { id = s.Id, name = s.Name }));
    }

    private async Task LoadDropdowns(string lanId)
    {
        ViewBag.Departments = await _dataAccess.GetDepartments();
        ViewBag.SubDepartments = await _dataAccess.GetSubDepartments(1); // default dept
        ViewBag.Employees = await GetEmployeesForDropdown(lanId);
    }

    private async Task<List<Employee>> GetEmployeesForDropdown(string lanId)
    {
        try
        {
            var treeList = _adService.GetAllReporteesRecursive(lanId);
            if (treeList.Count > 0) return ConvertAD(lanId, treeList);
            var drList = _adService.GetDirectReports(lanId);
            if (drList.Count > 0) return ConvertAD(lanId, drList);
        }
        catch { }
        return await _employeeDataAccess.GetEmployeesForAssignment(lanId);
    }

    private static List<Employee> ConvertAD(string lanId, List<ADUserInfo> adList)
    {
        var result = new List<Employee> { new() { LanID = lanId, EmployeeName = "(Self)", Designation = "Self" } };
        foreach (var ad in adList)
            result.Add(new Employee { LanID = ad.LanID, EmployeeName = ad.Name, Email = ad.Email, Designation = ad.Designation, Department = ad.Department });
        return result;
    }

    private static string? CalculatePeriod(CostSaving model)
    {
        if (model.SavingType == "OneTime") return null;
        if (model.DateOfRealisation == null || string.IsNullOrEmpty(model.Frequency)) return null;

        var month = model.DateOfRealisation.Value.Month;
        return model.Frequency switch
        {
            "Quarterly" => month switch { <= 3 => "Q1", <= 6 => "Q2", <= 9 => "Q3", _ => "Q4" },
            "HalfYearly" => month <= 6 ? "H1" : "H2",
            "Monthly" => model.DateOfRealisation.Value.ToString("MMMM"),
            "Yearly" => "Yearly",
            _ => null
        };
    }
}
