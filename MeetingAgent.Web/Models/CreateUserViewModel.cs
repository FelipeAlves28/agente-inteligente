using System.ComponentModel.DataAnnotations;
using MeetingAgent.Domain.Identity;

namespace MeetingAgent.Web.Models;

public sealed class CreateUserViewModel
{
    [Display(Name = "Nome completo")]
    [Required(ErrorMessage = "Informe o nome completo.")]
    [StringLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Perfil")]
    [Required(ErrorMessage = "Selecione o perfil.")]
    public string Role { get; set; } = Roles.Implanter;

    [Display(Name = "Status")]
    public bool IsActive { get; set; } = true;
}
