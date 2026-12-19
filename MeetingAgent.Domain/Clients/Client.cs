using MeetingAgent.Domain.Common;

namespace MeetingAgent.Domain.Clients;

public sealed class Client
{
    public int Id { get; private set; }
    public string? ContactName { get; private set; }
    public string? CompanyName { get; private set; }
    public string? Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Client()
    {
    }

    public Client(string? contactName, string? companyName, string? email, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainException("O cliente deve possuir ao menos e-mail ou telefone.");

        ContactName = contactName;
        CompanyName = companyName;
        Email = email;
        PhoneNumber = phoneNumber;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateContactInfo(string? contactName, string? companyName, string? email, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainException("O cliente deve possuir ao menos e-mail ou telefone.");

        ContactName = contactName;
        CompanyName = companyName;
        Email = email;
        PhoneNumber = phoneNumber;
    }

    public bool HasPhone => !string.IsNullOrWhiteSpace(PhoneNumber);

    public bool HasEmail => !string.IsNullOrWhiteSpace(Email);
}
