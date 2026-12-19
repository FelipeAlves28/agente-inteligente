using MeetingAgent.Domain.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetingAgent.Infrastructure.Persistence.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.HasKey(client => client.Id);
        builder.Property(client => client.ContactName).HasMaxLength(200);
        builder.Property(client => client.CompanyName).HasMaxLength(200);
        builder.Property(client => client.Email).HasMaxLength(256);
        builder.Property(client => client.PhoneNumber).HasMaxLength(30);
    }
}
