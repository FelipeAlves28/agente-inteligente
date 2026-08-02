using MeetingAgent.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetingAgent.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.FullName).IsRequired().HasMaxLength(256);

        // Garante que usuários já existentes fiquem ativos após a migração (RF19).
        builder.Property(user => user.IsActive).HasDefaultValue(true);
    }
}
