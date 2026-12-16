namespace Olympus.Core.Entities;

public class Interwencja
{
    public int Id { get; set; }
    public TypInterwencji Typ { get; set; }
    public string Opis { get; set; } = string.Empty;

    // Krainy oddzielone przecinkami, np. "Attyka, Sparta"
    public string Kraina { get; set; } = string.Empty;

    // true = wpływa na wiele krain i wymaga zatwierdzenia przez Zeusa
    public bool CzyGlobalna { get; set; }

    public StatusInterwencji Status { get; set; } = StatusInterwencji.Oczekujaca;
    public string? KomentarzZeusa { get; set; }

    public DateTime DataUtworzenia { get; set; }   // zawsze UTC (wymaga tego postgres)
    public DateTime? DataRozpatrzenia { get; set; }

    // OneToMany: Bóg -> Interwencje
    public int BogId { get; set; }
    public Bog Bog { get; set; } = null!;
}
