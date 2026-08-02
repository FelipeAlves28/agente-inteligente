using System.Security.Claims;
using MeetingAgent.Application.Users;
using MeetingAgent.Application.Users.Dtos;
using MeetingAgent.Domain.Identity;
using MeetingAgent.Infrastructure.Identity;
using MeetingAgent.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Web.Controllers;

[Authorize(Roles = Roles.Administrator)]
public sealed class UsersController : Controller
{
    private readonly IUserAdminService _userAdminService;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public UsersController(IUserAdminService userAdminService, SignInManager<ApplicationUser> signInManager)
    {
        _userAdminService = userAdminService;
        _signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, CancellationToken cancellationToken)
    {
        var users = await _userAdminService.GetUsersAsync(q, cancellationToken);
        ViewData["CurrentUserId"] = CurrentUserId;
        ViewData["Search"] = q;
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

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var user = await _userAdminService.GetUserAsync(id, cancellationToken);
        if (user is null)
            return NotFound();

        return View(new EditUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _userAdminService.UpdateUserAsync(
            new UpdateUserRequest(model.Id, model.FullName, model.Role, model.IsActive),
            CurrentUserId,
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Não foi possível atualizar o usuário.");
            return View(model);
        }

        TempData["UserMessage"] = "Usuário atualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var user = await _userAdminService.GetUserAsync(id, cancellationToken);
        if (user is null)
            return NotFound();

        return View(new DeleteUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            IsSelf = user.Id == CurrentUserId
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id, CancellationToken cancellationToken)
    {
        var result = await _userAdminService.DeleteUserAsync(id, CurrentUserId, cancellationToken);

        if (!result.Success)
        {
            TempData["UserMessage"] = result.Error ?? "Não foi possível excluir o usuário.";
            return RedirectToAction(nameof(Index));
        }

        if (result.IsSelfDeletion)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        TempData["UserMessage"] = "Usuário excluído.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id, bool isActive, CancellationToken cancellationToken)
    {
        var result = await _userAdminService.SetActiveAsync(id, isActive, CurrentUserId, cancellationToken);

        TempData["UserMessage"] = result.Success
            ? (isActive ? "Usuário ativado." : "Usuário desativado.")
            : result.Error;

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

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private void SetCredentialsFeedback(string? email, string? temporaryPassword)
    {
        var prefix = string.IsNullOrEmpty(email) ? "Credenciais reenviadas." : $"Usuário {email} criado.";
        TempData["UserMessage"] =
            $"{prefix} Senha temporária (anote, não será exibida novamente): {temporaryPassword}";
    }
}
