using MeetingAgent.Application.Users;
using MeetingAgent.Application.Users.Dtos;
using MeetingAgent.Domain.Identity;
using MeetingAgent.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Web.Controllers;

[Authorize(Roles = Roles.Administrator)]
public sealed class UsersController : Controller
{
    private readonly IUserAdminService _userAdminService;

    public UsersController(IUserAdminService userAdminService)
    {
        _userAdminService = userAdminService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await _userAdminService.GetUsersAsync(cancellationToken);
        return View(users);
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _userAdminService.CreateUserAsync(
            new CreateUserRequest(model.FullName, model.Email, model.Role, model.IsActive),
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Não foi possível criar o usuário.");
            return View(model);
        }

        SetCredentialsFeedback(model.Email, result.TemporaryPassword);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id, bool isActive, CancellationToken cancellationToken)
    {
        await _userAdminService.SetActiveAsync(id, isActive, cancellationToken);
        TempData["UserMessage"] = isActive ? "Usuário ativado." : "Usuário desativado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendCredentials(string id, CancellationToken cancellationToken)
    {
        var result = await _userAdminService.ResendCredentialsAsync(id, cancellationToken);

        if (!result.Success)
        {
            TempData["UserMessage"] = result.Error ?? "Não foi possível reenviar as credenciais.";
            return RedirectToAction(nameof(Index));
        }

        SetCredentialsFeedback(null, result.TemporaryPassword);
        return RedirectToAction(nameof(Index));
    }

    private void SetCredentialsFeedback(string? email, string? temporaryPassword)
    {
        var prefix = string.IsNullOrEmpty(email) ? "Credenciais reenviadas." : $"Usuário {email} criado.";
        TempData["UserMessage"] =
            $"{prefix} Senha temporária (anote, não será exibida novamente): {temporaryPassword}";
    }
}
