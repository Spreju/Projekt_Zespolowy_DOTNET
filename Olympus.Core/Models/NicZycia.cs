namespace Olympus.Core.Entities;

public class NicZycia
{
    public int Id { get; set; }

    // Relacja OneToOne ze Śmiertelnikiem
    public int SmiertelnikId { get; set; }
    public Smiertelnik Smiertelnik { get; set; } = null!;

    public int DlugoscNici { get; set; } = 100; // 0 - 100%
    public StatusZycia Status { get; set; } = StatusZycia.Aktywna;
    public PrzeznaczenieDuszy? Przeznaczenie { get; set; }
    public string? UzasadnienieWyroku { get; set; }

    public DateTime DataUtworzenia { get; set; }
    public DateTime? DataPrzeciecia { get; set; }
    public DateTime? DataOsadzenia { get; set; }

    // Id konta Hadesa lub Zeusa, który wydał wyrok
    public string? SedziaUserId { get; set; }
}