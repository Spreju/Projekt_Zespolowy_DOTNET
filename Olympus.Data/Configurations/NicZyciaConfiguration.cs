using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Olympus.Core.Entities;

namespace Olympus.Data.Configurations;

public class NicZyciaConfiguration : IEntityTypeConfiguration<NicZycia>
{
    public void Configure(EntityTypeBuilder<NicZycia> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(n => n.Przeznaczenie).HasConversion<string>().HasMaxLength(30);
        builder.Property(n => n.UzasadnienieWyroku).HasMaxLength(2000);
        builder.Property(n => n.SedziaUserId).HasMaxLength(450);

        // Relacja 1:1 — jeden śmiertelnik ma jedną nić życia
        builder.HasIndex(n => n.SmiertelnikId).IsUnique();

        builder.HasOne(n => n.Smiertelnik)
               .WithOne()
               .HasForeignKey<NicZycia>(n => n.SmiertelnikId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}