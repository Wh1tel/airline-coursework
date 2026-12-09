using System.ComponentModel.DataAnnotations;
using Airline.Web.Labs;

namespace Airline.Web.Models;

public sealed class LoginForm
{
    [Required, EmailAddress, Display(Name = "Электронная почта")]
    public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), Display(Name = "Пароль")]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed class UserForm
{
    [Required, EmailAddress, StringLength(256), Display(Name = "Электронная почта")]
    public string Email { get; set; } = "";
    [DataType(DataType.Password), StringLength(128, MinimumLength = 10), Display(Name = "Новый пароль")]
    public string? Password { get; set; }
    [Required, Display(Name = "Роль")]
    public string Role { get; set; } = Lab05Identity.Operator;
}

public sealed record UserRow(string Id, string Email, IReadOnlyList<string> Roles);
