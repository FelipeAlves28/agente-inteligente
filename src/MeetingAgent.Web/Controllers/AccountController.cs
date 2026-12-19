using MeetingAgent.Application.Abstractions;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Infrastructure.Identity;
using MeetingAgent.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Web.Controllers;

public sealed class AccountController : Controller
{
    private const int MaxAuditedPathLength = 200;

    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditService _auditService;
    private readonly IClock _clock;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IAuditService auditService,
        IClock clock)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _auditService = auditService;
        _clock = clock;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (_signInManager.IsSignedIn(User))
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user is not null && !TryEnsureCanSignIn(user))
            return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            await _auditService.RecordAsync(AuditActions.LoginFailed, $"E-mail: {model.Email}");
            ModelState.AddModelError(string.Empty, "Credenciais inválidas.");
            return View(model);
        }

        await _auditService.RecordAsync(AuditActions.LoginSucceeded, $"E-mail: {model.Email}");

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return RedirectToAction(nameof(Login));

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        user.MustChangePassword = false;
        user.TemporaryPasswordExpiresAtUtc = null;
        await _userManager.UpdateAsync(user);

        // Atualiza o principal para remover a claim de troca obrigatória (RF23).
        await _signInManager.RefreshSignInAsync(user);

        TempData["SyncMessage"] = "Senha alterada com sucesso.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _auditService.RecordAsync(AuditActions.Logout);
        await _signInManager.SignOutAsync();

        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> AccessDenied(string? returnUrl = null)
    {
        // O endpoint é anônimo (a view precisa renderizar); só sessões autenticadas
        // representam um acesso realmente negado, evitando poluir a auditoria com chamadas diretas.
        if (User.Identity?.IsAuthenticated == true)
            await _auditService.RecordAsync(AuditActions.AccessDenied, DescribeResource(returnUrl));

        return View();
    }

    // A query string é descartada porque pode carregar identificadores ou tokens.
    private static string? DescribeResource(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl) || returnUrl[0] != '/' || returnUrl.StartsWith("//") || returnUrl.StartsWith("/\\"))
            return null;

        var path = returnUrl.Split('?', '#')[0];
        return $"Recurso: {(path.Length > MaxAuditedPathLength ? path[..MaxAuditedPathLength] : path)}";
    }

    private bool TryEnsureCanSignIn(ApplicationUser user)
    {
        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Usuário inativo. Contate o administrador.");
            return false;
        }

        if (user.MustChangePassword
            && user.TemporaryPasswordExpiresAtUtc is { } expiresAt
            && expiresAt < _clock.UtcNow)
        {
            ModelState.AddModelError(string.Empty, "Senha temporária expirada. Solicite um novo acesso ao administrador.");
            return false;
        }

        return true;
    }
}
