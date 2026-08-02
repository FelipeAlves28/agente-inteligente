namespace MeetingAgent.Application.Users;

/// <summary>
/// Monta o e-mail de credenciais enviado ao usuário recém-criado (RF22).
/// </summary>
public static class UserCredentialsEmailTemplate
{
    public const string Subject = "Seu acesso ao MeetingAgent";

    public static string Build(string fullName, string loginEmail, string temporaryPassword, string systemUrl)
    {
        var lines = new[]
        {
            $"Olá, {fullName}!",
            string.Empty,
            "Seu acesso ao sistema foi criado com sucesso.",
            string.Empty,
            $"Usuário: {loginEmail}",
            $"Senha temporária: {temporaryPassword}",
            string.Empty,
            "Acesse o sistema pelo endereço abaixo:",
            systemUrl,
            string.Empty,
            "Por segurança, você deverá alterar sua senha no primeiro acesso."
        };

        return string.Join(Environment.NewLine, lines);
    }
}
