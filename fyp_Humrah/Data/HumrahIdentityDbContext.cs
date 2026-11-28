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

        // Database First: nayi tables sirf approved schema activation par query hoti hain.
        builder.Entity<fyp_Humrah.Services.Authentication.Sessions.AuthSession>(e=>{
            e.ToTable("AuthSession","dbo");e.HasKey(x=>x.SessionId);e.Property(x=>x.DeviceLabel).HasMaxLength(100);
            e.Property(x=>x.RevocationReason).HasMaxLength(32).IsUnicode(false);
            e.HasOne<HumrahIdentityUser>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        });
        builder.Entity<fyp_Humrah.Services.Authentication.Sessions.AuthRefreshToken>(e=>{
            e.ToTable("AuthRefreshToken","dbo");e.HasKey(x=>x.RefreshTokenId);e.Property(x=>x.TokenHash).HasColumnType("binary(32)");
            e.HasIndex(x=>x.TokenHash).IsUnique();e.HasOne<fyp_Humrah.Services.Authentication.Sessions.AuthSession>().WithMany().HasForeignKey(x=>x.SessionId).OnDelete(DeleteBehavior.NoAction);
        });
        builder.Entity<fyp_Humrah.Services.Authentication.Sessions.PasswordRecovery>(e=>{
            e.ToTable("PasswordRecovery","dbo");e.HasKey(x=>x.RecoveryId);e.Property(x=>x.CodeHash).HasColumnType("binary(32)");
            e.HasIndex(x=>x.CodeHash).IsUnique();e.HasOne<HumrahIdentityUser>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        });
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
