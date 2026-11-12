using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.Identity;

public sealed class ApplicationIdentityDbContext(DbContextOptions<ApplicationIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(applicationUser => applicationUser.OrganisationId)
                .HasMaxLength(96)
                .IsRequired();
            user.Property(applicationUser => applicationUser.DisplayName)
                .HasMaxLength(80)
                .IsRequired();
        });
    }
}
