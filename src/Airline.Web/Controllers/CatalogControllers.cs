using Route = Airline.Web.Models.Route;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Airline.Web.Data;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Controllers;

public abstract class CatalogController<T>(AirlineDb db, CatalogRules rules, string title) : Controller
    where T : class, IEntity, new()
{
    private static readonly PropertyInfo[] Fields = typeof(T).GetProperties()
        .Where(p => p.GetCustomAttribute<DisplayAttribute>() is not null).ToArray();

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = await db.Set<T>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        return View("~/Views/Catalog/Index.cshtml", new CatalogPage(title, await GetFieldsAsync(), items));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = id == 0 ? new T() : await db.Set<T>().FindAsync(id);
        return item is null ? NotFound() : await RenderAsync(item);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    public async Task<IActionResult> Save(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var item = id == 0 ? new T() : await db.Set<T>().FindAsync(id);
        if (item is null)
            return NotFound();

        await TryUpdateModelAsync(item, "", metadata => Fields.Any(p => p.Name == metadata.PropertyName));
        if (ModelState.IsValid)
        {
            try
            {
                await rules.ValidateAsync(item);
                if (id == 0)
                    db.Add(item);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Notice"] = "Запись сохранена.";
                return RedirectToAction(nameof(Index));
            }
            catch (RuleException error)
            {
                ModelState.AddModelError("", error.Message);
            }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteErrorCode: 19 })
            {
                ModelState.AddModelError("", "Такая запись уже существует или ссылка на справочник недействительна.");
            }
        }

        // SaveChanges can allocate a key before a later transaction failure. Keep the form in create mode.
        if (id == 0)
            item.Id = 0;
        return await RenderAsync(item);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var item = await db.Set<T>().FindAsync(id);
        if (item is null)
            return NotFound();

        try
        {
            if (item is ModelApproval approval)
                await rules.ValidateApprovalRemovalAsync(approval.EmployeeId, approval.ModelId);
            db.Remove(item);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Notice"] = "Запись удалена.";
        }
        catch (RuleException error)
        {
            TempData["Error"] = error.Message;
        }
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            TempData["Error"] = "Запись используется в других разделах.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> RenderAsync(T item) =>
        View("~/Views/Catalog/Edit.cshtml", new CatalogEdit(title, await GetFieldsAsync(), item));

    private async Task<IReadOnlyList<CatalogField>> GetFieldsAsync()
    {
        var fields = new List<CatalogField>();
        foreach (var property in Fields)
        {
            IReadOnlyList<SelectListItem>? options = property.Name switch
            {
                nameof(Aircraft.ModelId) => await db.AircraftModels.OrderBy(m => m.Name)
                    .Select(m => new SelectListItem(m.Name, m.Id.ToString())).ToListAsync(),
                nameof(Route.OriginId) or nameof(Route.DestinationId) => await db.Airports.OrderBy(a => a.Code)
                    .Select(a => new SelectListItem(a.Code + " · " + a.City, a.Id.ToString())).ToListAsync(),
                nameof(ModelApproval.EmployeeId) => await db.Employees.OrderBy(e => e.Name)
                    .Select(e => new SelectListItem(e.Name, e.Id.ToString())).ToListAsync(),
                _ when property.PropertyType.IsEnum => Enum.GetValues(property.PropertyType).Cast<Enum>()
                    .Select(v => new SelectListItem(v.Label(), v.ToString())).ToList(),
                _ => null
            };
            fields.Add(new CatalogField(property, property.GetCustomAttribute<DisplayAttribute>()!.Name!, options));
        }

        return fields;
    }
}

public sealed class AirportsController(AirlineDb db, CatalogRules rules) : CatalogController<Airport>(db, rules, "Аэропорты");
public sealed class ModelsController(AirlineDb db, CatalogRules rules) : CatalogController<AircraftModel>(db, rules, "Модели самолётов");
public sealed class AircraftController(AirlineDb db, CatalogRules rules) : CatalogController<Aircraft>(db, rules, "Самолёты");
public sealed class RoutesController(AirlineDb db, CatalogRules rules) : CatalogController<Route>(db, rules, "Рейсы");
public sealed class EmployeesController(AirlineDb db, CatalogRules rules) : CatalogController<Employee>(db, rules, "Сотрудники");
public sealed class ApprovalsController(AirlineDb db, CatalogRules rules) : CatalogController<ModelApproval>(db, rules, "Допуски к моделям");
