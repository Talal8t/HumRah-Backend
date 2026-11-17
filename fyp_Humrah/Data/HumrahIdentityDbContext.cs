using fyp_Humrah.Data.IdentityEntities;
using fyp_Humrah.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace fyp_humrah.Data;

public class HumrahIdentityDbContext: IdentityUserContext<HumrahIdentityUser, int>
{
    public HumrahIdentityDbContext(
        DbContextOptions<HumrahIdentityDbContext> options)
        : base(options)
    {
    }

    public DbSet<SignupEmergencyContact> SignupEmergencyContacts
        => Set<SignupEmergencyContact>();


    protected override void OnModelCreating(
        ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Custom table mappings yahan add hongi

        builder.Entity<HumrahIdentityUser>(entity =>
        {
            entity.ToTable("User", "dbo");

            entity.Property(x => x.Id)
                  .HasColumnName("UserId")
                  .ValueGeneratedOnAdd();

            entity.Property(x => x.FullName)
                  .HasMaxLength(100);

            entity.Property(x => x.PasswordHash)
                  .HasMaxLength(512);

            entity.Property(x => x.PhoneNumber)
                  .HasMaxLength(30);

            entity.Property(x => x.ProfileImageUrl)
                  .HasMaxLength(500);

            entity.Property(x => x.CurrentMode)
                  .HasMaxLength(10)
                  .IsUnicode(false);

            entity.Property(x => x.Gender)
                  .HasMaxLength(20);


            entity.Ignore(x => x.TwoFactorEnabled);

        });

        builder.Entity<SignupEmergencyContact>(entity =>
        {
            entity.ToTable("EmergencyContact", "dbo");

            entity.HasKey(x => x.ContactId);

            entity.Property(x => x.ContactId)
                  .ValueGeneratedOnAdd();

            entity.Property(x => x.ContactName)
                  .HasMaxLength(100);

            entity.Property(x => x.PhoneNumber)
                  .HasMaxLength(30);

            entity.Property(x => x.Relationship)
                  .HasMaxLength(50);
        });

    }

}
