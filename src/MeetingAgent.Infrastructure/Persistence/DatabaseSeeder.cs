using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Identity;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAgent.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var dbContext = provider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        await EnsureRolesAsync(roleManager);

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        await EnsureUserAsync(userManager, "admin@meetingagent.local", "Administrador do Sistema", "***REMOVED***", Roles.Administrator);
        var ana = await EnsureUserAsync(userManager, "implantador@meetingagent.local", "Ana Implantadora", "Implantador@123", Roles.Implanter);
        var bruno = await EnsureUserAsync(userManager, "bruno@meetingagent.local", "Bruno Implantador", "Implantador@123", Roles.Implanter);

        await SeedMeetingsAsync(dbContext, ana, bruno);
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return existing;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Falha ao criar o usuário {email}: {errors}");
        }

        await userManager.AddToRoleAsync(user, role);
        return user;
    }

    private static async Task SeedMeetingsAsync(AppDbContext dbContext, ApplicationUser ana, ApplicationUser bruno)
    {
        if (await dbContext.Meetings.AnyAsync())
            return;

        var tomorrow = DateTime.UtcNow.Date.AddDays(1);

        var joao = new Client("João Silva", "Empresa XPTO", null, "+5511999990001");
        var acme = new Client(null, "ACME Ltda", "financeiro@acme.com", null);
        var maria = new Client("Maria Souza", "Contoso", "maria@contoso.com", "+5511999990002");
        var semNome = new Client(null, null, null, "+5511999990003");
        var pedro = new Client("Pedro Antunes", "Empresa Beta", null, "+5511999990004");

        var anaMeeting1 = new Meeting(ana.Id, ana.FullName, joao, "Implantação - João Silva - Empresa XPTO", tomorrow.AddHours(14), "Implantação", "https://meet.google.com/abc-defg-hij");
        var anaMeeting2 = new Meeting(ana.Id, ana.FullName, acme, "Implantação - ACME Ltda", tomorrow.AddHours(10), "Implantação");
        var brunoMeeting1 = new Meeting(bruno.Id, bruno.FullName, maria, "Kickoff Implantação - Contoso", tomorrow.AddHours(16), "Kickoff", "https://meet.google.com/klm-nopq-rst");
        var brunoMeeting2 = new Meeting(bruno.Id, bruno.FullName, semNome, "Implantação Cliente 48291", tomorrow.AddHours(9), "Implantação");

        // Reunião confirmada começando em breve, para demonstrar o lembrete de 30 min (RF14).
        var anaReminderSoon = new Meeting(ana.Id, ana.FullName, pedro, "Implantação - Pedro Antunes", DateTime.UtcNow.AddMinutes(20), "Implantação", "https://meet.google.com/soon-link");
        anaReminderSoon.Confirm();

        SeedSampleConversation(anaMeeting1);

        dbContext.Meetings.AddRange(anaMeeting1, anaMeeting2, brunoMeeting1, brunoMeeting2, anaReminderSoon);
        await dbContext.SaveChangesAsync();
    }

    private static void SeedSampleConversation(Meeting meeting)
    {
        var conversation = meeting.StartConversation(MessageChannel.WhatsApp);
        meeting.MarkConfirmationSent();

        conversation.AddOutboundMessage(
            "Olá, João! Tudo bem? Estamos passando para confirmar nossa reunião de implantação amanhã às 14h.",
            actionTaken: "Confirmação enviada");
        conversation.AddInboundMessage(
            "Pode confirmar, estarei presente.",
            detectedIntent: IntentType.Confirm,
            intentConfidence: 0.97);
        conversation.AddOutboundMessage(
            "Perfeito, João! Obrigado pela confirmação. Até amanhã!",
            actionTaken: "Status atualizado para Confirmado");

        meeting.Confirm();
    }
}
