using Airline.Web.Labs;
using Airline.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Controllers;

[Authorize(Policy = "ManageUsers")]
public sealed class UsersController(UserManager<IdentityUser> users, AccountsDb db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var rows = new List<UserRow>();
        foreach (var user in await users.Users.AsNoTracking().OrderBy(user => user.Email).ToListAsync())
            rows.Add(new(user.Id, user.Email ?? "", (await users.GetRolesAsync(user)).ToArray()));
        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string? id)
    {
        ViewBag.Id = id;
        if (id is null)
            return View(new UserForm());

        var user = await users.FindByIdAsync(id);
        if (user is null)
            return NotFound();
        return View(new UserForm { Email = user.Email ?? "", Role = (await users.GetRolesAsync(user)).FirstOrDefault() ?? Lab05Identity.Operator });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string? id, UserForm form)
    {
        ViewBag.Id = id;
        if (!Lab05Identity.Roles.Contains(form.Role))
            ModelState.AddModelError(nameof(form.Role), "Выберите роль из списка.");
        if (id is null && string.IsNullOrWhiteSpace(form.Password))
            ModelState.AddModelError(nameof(form.Password), "Укажите пароль.");
        if (id is not null && id == users.GetUserId(User) && form.Role != Lab05Identity.Admin)
            ModelState.AddModelError(nameof(form.Role), "Сохраните права администратора у своей учётной записи.");
        if (!ModelState.IsValid)
            return View(form);

        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = id is null ? new IdentityUser() : await users.FindByIdAsync(id);
        if (user is null)
            return NotFound();
        user.Email = form.Email.Trim();
        user.UserName = user.Email;
        var result = id is null ? await users.CreateAsync(user, form.Password!) : await users.UpdateAsync(user);
        if (result.Succeeded && id is not null && !string.IsNullOrEmpty(form.Password))
            result = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), form.Password);
        if (result.Succeeded)
        {
            var current = await users.GetRolesAsync(user);
            if (!current.Contains(form.Role))
            {
                result = await users.RemoveFromRolesAsync(user, current);
                if (result.Succeeded)
                    result = await users.AddToRoleAsync(user, form.Role);
            }
        }
        if (result.Succeeded)
        {
            await transaction.CommitAsync();
            TempData["Notice"] = "Учётная запись сохранена.";
            return RedirectToAction(nameof(Index));
        }
        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == users.GetUserId(User))
            return BadRequest("Свою учётную запись удалить нельзя.");
        var user = await users.FindByIdAsync(id);
        if (user is null)
            return NotFound();
        var result = await users.DeleteAsync(user);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Учётная запись удалена."
            : string.Join(" ", result.Errors.Select(error => error.Description));
        return RedirectToAction(nameof(Index));
    }
}
