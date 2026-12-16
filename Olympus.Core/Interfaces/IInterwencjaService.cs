using Olympus.Core.Entities;

namespace Olympus.Core.Interfaces;

// dane interwencji przekazywane z kontrolera do serwisu
public class InterwencjaDane
{
    public TypInterwencji Typ { get; set; }
    public string Opis { get; set; } = string.Empty;
    public string Kraina { get; set; } = string.Empty;
    public bool CzyGlobalna { get; set; }
}

// KeyNotFoundException = brak interwencji lub brak dostępu (kontroler zwraca 404)
// InvalidOperationException = złamana reguła biznesowa (komunikat dla użytkownika)
public interface IInterwencjaService
{
    // Bóg widzi swoje interwencje, Zeus - wszystkie
    Task<IReadOnlyList<Interwencja>> PobierzListeAsync(string userId, bool jestZeusem);
    Task<IReadOnlyList<Interwencja>> PobierzOczekujaceAsync();
    Task<Interwencja?> PobierzAsync(int id);

    Task<Interwencja> ZlecAsync(string userId, bool jestZeusem, InterwencjaDane dane);
    Task AktualizujAsync(int id, string userId, bool jestZeusem, InterwencjaDane dane);
    Task UsunAsync(int id, string userId, bool jestZeusem);

    // Tylko Zeus: zatwierdzenie lub odrzucenie interwencji globalnej
    Task RozpatrzAsync(int id, bool zatwierdz, string? komentarz);
}
