using Olympus.Core.Entities;

namespace Olympus.Core.Interfaces;

// dane misji przekazywane z kontrolera do serwisu
public class MisjaDane
{
    public string Tytul { get; set; } = string.Empty;
    public string Opis { get; set; } = string.Empty;
    public int PoziomTrudnosci { get; set; }
    public DateOnly? Termin { get; set; }
    public StatusMisji Status { get; set; } = StatusMisji.Aktywna;
}

// KeyNotFoundException = brak misji lub brak dostepu (kontroler zwraca 404)
// InvalidOperationException = zlamana regula biznesowa (komunikat dla uzytkownika)
public interface IMisjaService
{
    Task<IReadOnlyList<Misja>> PobierzWszystkieAsync();
    Task<Misja?> PobierzAsync(int id);
    Task<IReadOnlyList<MisjaHeros>> PobierzMisjeHerosaAsync(string userId);

    Task<Misja> ZlecAsync(string userId, MisjaDane dane);
    Task AktualizujAsync(int id, string userId, bool jestZeusem, MisjaDane dane);
    Task UsunAsync(int id, string userId, bool jestZeusem);

    Task PrzyjmijAsync(int misjaId, string userId, string imie);
    Task ZglosWykonanieAsync(int misjaId, string userId, string raport);
}