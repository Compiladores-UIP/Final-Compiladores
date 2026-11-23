using System.ComponentModel.DataAnnotations;
using CompiladorRedes.Core;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CompiladorRedes.Web.Models;

public class CompilerViewModel
{
    [Required(ErrorMessage = "Escribe el código fuente"), StringLength(20000)]
    [Display(Name = "Código fuente")]
    public string Source { get; set; } = string.Empty;

    [Display(Name = "Perfil")]
    public int? ProfileId { get; set; }

    public List<SelectListItem> Profiles { get; set; } = new();
    public CompileResult? Result { get; set; }
    public int? ConfigurationId { get; set; }
}

public class LoginViewModel
{
    [Required(ErrorMessage = "El correo es obligatorio"), EmailAddress]
    [Display(Name = "Correo")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria"), DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Recordarme")]
    public bool RememberMe { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "El correo es obligatorio"), EmailAddress]
    [Display(Name = "Correo")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria"), DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mínimo 8 caracteres")]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
