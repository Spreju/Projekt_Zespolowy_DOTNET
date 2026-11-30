using Microsoft.EntityFrameworkCore;
using Olympus.Core.Entities;
using Olympus.Core.Interfaces;
using Olympus.Data.Data;

namespace Olympus.Data.Services;

public class MisjaService : IMisjaService
{
    private readonly ApplicationDbContext _db;

    // db dostajemy przez konstruktor (dependency injection)
    public MisjaService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Misja>> PobierzWszystkieAsync()
    {
        // aktywne na gorze, potem od najnowszych
        // asnotracking = tylko odczyt, szybciej
        return await _db.Misje.AsNoTracking()
            .Include(m => m.Bog)
            .Include(m => m.Herosi)
            .OrderBy(m => m.Status != StatusMisji.Aktywna)
            .ThenByDescending(m => m.DataUtworzenia)
            .ToListAsync();
    }

    public async Task<Misja?> PobierzAsync(int id)
    {
        // dociagamy boga i herosow razem z misja
        return await _db.Misje.AsNoTracking()
            .Include(m => m.Bog)
            .Include(m => m.Herosi)
                .ThenInclude(mh => mh.Heros)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<IReadOnlyList<MisjaHeros>> PobierzMisjeHerosaAsync(string userId)
    {
        // misje przyjete przez herosa o danym koncie
        return await _db.MisjeHerosow.AsNoTracking()
            .Include(mh => mh.Misja)
                .ThenInclude(m => m.Bog)
            .Where(mh => mh.Heros.UserId == userId)
            .OrderByDescending(mh => mh.DataPrzyjecia)
            .ToListAsync();
    }

    public async Task<Misja> ZlecAsync(string userId, MisjaDane dane)
    {
        // konto musi byc powiazane z bostwem (Bogowie.UserId)
        var bog = await _db.Bogowie.FirstOrDefaultAsync(b => b.UserId == userId)
            ?? throw new InvalidOperationException(
                "Twoje konto nie jest powiązane z żadnym bóstwem, więc nie możesz zlecać misji.");

        if (dane.Termin.HasValue && dane.Termin.Value < Dzis())
        {
            throw new InvalidOperationException("Termin nie może być datą z przeszłości.");
        }

        var misja = new Misja
        {
            Tytul = dane.Tytul.Trim(),
            Opis = dane.Opis.Trim(),
            PoziomTrudnosci = dane.PoziomTrudnosci,
            Termin = dane.Termin,
            Status = StatusMisji.Aktywna,
            DataUtworzenia = DateTime.UtcNow, // zawsze utc (wymaga tego postgres)
            BogId = bog.Id
        };

        _db.Misje.Add(misja);
        await _db.SaveChangesAsync();
        return misja;
    }

    public async Task AktualizujAsync(int id, string userId, bool jestZeusem, MisjaDane dane)
    {
        var misja = await PobierzDoZarzadzaniaAsync(id, userId, jestZeusem);

        misja.Tytul = dane.Tytul.Trim();
        misja.Opis = dane.Opis.Trim();
        misja.PoziomTrudnosci = dane.PoziomTrudnosci;
        misja.Termin = dane.Termin;
        misja.Status = dane.Status;

        await _db.SaveChangesAsync();
    }

    public async Task UsunAsync(int id, string userId, bool jestZeusem)
    {
        var misja = await PobierzDoZarzadzaniaAsync(id, userId, jestZeusem);

        // przypisania herosow kasuja sie kaskadowo (ustawione w konfiguracji)
        _db.Misje.Remove(misja);
        await _db.SaveChangesAsync();
    }

    public async Task PrzyjmijAsync(int misjaId, string userId, string imie)
    {
        var misja = await _db.Misje.FirstOrDefaultAsync(m => m.Id == misjaId)
            ?? throw new KeyNotFoundException();

        if (misja.Status != StatusMisji.Aktywna)
        {
            throw new InvalidOperationException("Ta misja jest już zakończona.");
        }
        if (misja.Termin.HasValue && misja.Termin.Value < Dzis())
        {
            throw new InvalidOperationException("Termin tej misji już minął.");
        }

        // profil herosa tworzymy przy pierwszej przyjetej misji
        var heros = await _db.Herosi.FirstOrDefaultAsync(h => h.UserId == userId);
        if (heros == null)
        {
            var nazwa = string.IsNullOrWhiteSpace(imie) ? "Nieznany heros" : imie.Trim();
            heros = new Heros
            {
                UserId = userId,
                Imie = nazwa.Length > 100 ? nazwa[..100] : nazwa
            };
            _db.Herosi.Add(heros);
        }
        else if (await _db.MisjeHerosow.AnyAsync(mh => mh.MisjaId == misjaId && mh.HerosId == heros.Id))
        {
            // ta sama misja drugi raz
            throw new InvalidOperationException("Już przyjąłeś tę misję.");
        }

        // wpis w tabeli laczacej (relacja ManyToMany)
        _db.MisjeHerosow.Add(new MisjaHeros
        {
            Misja = misja,
            Heros = heros,
            Status = StatusRealizacji.Przyjeta,
            DataPrzyjecia = DateTime.UtcNow
        });

        // jeden zapis: profil herosa i przypisanie powstaja razem
        await _db.SaveChangesAsync();
    }

    public async Task ZglosWykonanieAsync(int misjaId, string userId, string raport)
    {
        // heros widzi tylko wlasne przypisania (cudze = nie znaleziono)
        var przypisanie = await _db.MisjeHerosow
            .Include(mh => mh.Misja)
            .FirstOrDefaultAsync(mh => mh.MisjaId == misjaId && mh.Heros.UserId == userId)
            ?? throw new KeyNotFoundException();

        if (przypisanie.Status == StatusRealizacji.Wykonana)
        {
            throw new InvalidOperationException("Raport z tej misji został już złożony.");
        }
        if (przypisanie.Misja.Status != StatusMisji.Aktywna)
        {
            throw new InvalidOperationException("Ta misja została zakończona, nie można złożyć raportu.");
        }

        przypisanie.Status = StatusRealizacji.Wykonana;
        przypisanie.DataWykonania = DateTime.UtcNow;
        przypisanie.Raport = raport.Trim();

        await _db.SaveChangesAsync();
    }

    // bog zarzadza swoimi misjami, zeus wszystkimi
    private async Task<Misja> PobierzDoZarzadzaniaAsync(int id, string userId, bool jestZeusem)
    {
        var misja = await _db.Misje
            .Include(m => m.Bog)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (misja == null || (!jestZeusem && misja.Bog.UserId != userId))
        {
            throw new KeyNotFoundException();
        }

        return misja;
    }

    private static DateOnly Dzis() => DateOnly.FromDateTime(DateTime.UtcNow);
}