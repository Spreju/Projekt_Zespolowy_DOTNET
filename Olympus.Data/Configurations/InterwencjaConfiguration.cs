using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Olympus.Core.Entities;

namespace Olympus.Data.Configurations;

public class InterwencjaConfiguration : IEntityTypeConfiguration<Interwencja>
{
    public void Configure(EntityTypeBuilder<Interwencja> builder)
    {
        builder.Property(i => i.Opis).IsRequired().HasMaxLength(1000);
        builder.Property(i => i.Kraina).IsRequired().HasMaxLength(300);
        builder.Property(i => i.KomentarzZeusa).HasMaxLength(500);

        // Enumy zapisywane jako tekst (czytelniejsze w bazie niż liczby)
        builder.Property(i => i.Typ).HasConversion<string>().HasMaxLength(30);
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

        // OneToMany: Bóg -> Interwencje (nie kasujemy boga, który ma interwencje)
        builder.HasOne(i => i.Bog)
               .WithMany(b => b.Interwencje)
               .HasForeignKey(i => i.BogId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => i.Status);
    }
}
