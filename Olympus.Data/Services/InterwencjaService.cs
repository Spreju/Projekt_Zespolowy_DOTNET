using Microsoft.EntityFrameworkCore;
using Olympus.Core.Entities;
using Olympus.Core.Interfaces;
using Olympus.Data.Data;

namespace Olympus.Data.Services;

public class InterwencjaService : IInterwencjaService
{
    private readonly ApplicationDbContext _db;

    public InterwencjaService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Interwencja>> PobierzListeAsync(string userId, bool jestZeusem)
    {
        var query = _db.Interwencje.AsNoTracking()
            .Include(i => i.Bog)
            .AsQueryable();

        if (!jestZeusem)
        {
            query = query.Where(i => i.Bog.UserId == userId);
        }

        // Oczekujące na górze, w ramach grupy - od najnowszych
        return await query
            .OrderBy(i => i.Status != StatusInterwencji.Oczekujaca)
            .ThenByDescending(i => i.DataUtworzenia)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Interwencja>> PobierzOczekujaceAsync()
    {
        return await _db.Interwencje.AsNoTracking()
            .Include(i => i.Bog)
            .Where(i => i.Status == StatusInterwencji.Oczekujaca)
            .OrderBy(i => i.DataUtworzenia)
            .ToListAsync();
    }

    public async Task<Interwencja?> PobierzAsync(int id)
    {
        return await _db.Interwencje.AsNoTracking()
            .Include(i => i.Bog)
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<Interwencja> ZlecAsync(string userId, bool jestZeusem, InterwencjaDane dane)
    {
        // konto musi być powiązane z bóstwem (Bogowie.UserId)
        var bog = await _db.Bogowie.FirstOrDefaultAsync(b => b.UserId == userId)
            ?? throw new InvalidOperationException(
                "Twoje konto nie jest powiązane z żadnym bóstwem, więc nie możesz zlecać interwencji.");

        var interwencja = new Interwencja
        {
            BogId = bog.Id,
            DataUtworzenia = DateTime.UtcNow
        };
        Ustaw(interwencja, dane, jestZeusem);

        _db.Interwencje.Add(interwencja);
        await _db.SaveChangesAsync();
        return interwencja;
    }

    public async Task AktualizujAsync(int id, string userId, bool jestZeusem, InterwencjaDane dane)
    {
        var interwencja = await PobierzDoZarzadzaniaAsync(id, userId, jestZeusem);

        if (interwencja.Status == StatusInterwencji.Odrzucona)
        {
            throw new InvalidOperationException("Nie można edytować interwencji odrzuconej przez Zeusa.");
        }

        Ustaw(interwencja, dane, jestZeusem);
        await _db.SaveChangesAsync();
    }

    public async Task UsunAsync(int id, string userId, bool jestZeusem)
    {
        var interwencja = await PobierzDoZarzadzaniaAsync(id, userId, jestZeusem);

        _db.Interwencje.Remove(interwencja);
        await _db.SaveChangesAsync();
    }

    public async Task RozpatrzAsync(int id, bool zatwierdz, string? komentarz)
    {
        var interwencja = await _db.Interwencje.FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new KeyNotFoundException();

        if (interwencja.Status != StatusInterwencji.Oczekujaca)
        {
            throw new InvalidOperationException("Ta interwencja została już rozpatrzona.");
        }
        if (!zatwierdz && string.IsNullOrWhiteSpace(komentarz))
        {
            throw new InvalidOperationException("Podaj powód odrzucenia interwencji.");
        }

        interwencja.Status = zatwierdz ? StatusInterwencji.Zatwierdzona : StatusInterwencji.Odrzucona;
        interwencja.KomentarzZeusa = string.IsNullOrWhiteSpace(komentarz) ? null : komentarz.Trim();
        interwencja.DataRozpatrzenia = DateTime.UtcNow;

        await _db.SaveChangesAsync();
    }

    // Reguła modułu: interwencja lokalna wchodzi w życie od razu,
    // globalna czeka na Zeusa (chyba że zleca ją sam Zeus).
    private static void Ustaw(Interwencja interwencja, InterwencjaDane dane, bool jestZeusem)
    {
        interwencja.Typ = dane.Typ;
        interwencja.Opis = dane.Opis.Trim();
        interwencja.Kraina = NormalizujKrainy(dane.Kraina);
        interwencja.CzyGlobalna = dane.CzyGlobalna;

        if (dane.CzyGlobalna && !jestZeusem)
        {
            interwencja.Status = StatusInterwencji.Oczekujaca;
            interwencja.KomentarzZeusa = null;
            interwencja.DataRozpatrzenia = null;
        }
        else
        {
            interwencja.Status = StatusInterwencji.Zatwierdzona;
            interwencja.DataRozpatrzenia = DateTime.UtcNow;
        }
    }

    // "attyka ,  Sparta" -> "attyka, Sparta"
    private static string NormalizujKrainy(string krainy)
    {
        var lista = krainy.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(", ", lista);
    }

    // Bóg zarządza tylko swoimi interwencjami (cudza = "nie znaleziono"), Zeus - wszystkimi
    private async Task<Interwencja> PobierzDoZarzadzaniaAsync(int id, string userId, bool jestZeusem)
    {
        var interwencja = await _db.Interwencje
            .Include(i => i.Bog)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (interwencja == null || (!jestZeusem && interwencja.Bog.UserId != userId))
        {
            throw new KeyNotFoundException();
        }
        return interwencja;
    }
}
