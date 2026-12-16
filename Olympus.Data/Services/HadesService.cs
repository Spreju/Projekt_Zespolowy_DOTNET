using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Olympus.Core.Entities;
using Olympus.Core.Interfaces;
using Olympus.Data.Data;
using Olympus.Data.Identity;
using Olympus.DATA.Identity;

namespace Olympus.Data.Services;

public class HadesService : IHadesService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public HadesService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<NicZycia>> PobierzWszystkieNiciAsync()
    {
        return await _db.NiciZycia.AsNoTracking()
            .Include(n => n.Smiertelnik)
                .ThenInclude(s => s.Modlitwy)
            .OrderBy(n => n.Status)
            .ThenByDescending(n => n.DataUtworzenia)
            .ToListAsync();
    }

    public async Task<NicZycia?> PobierzNicAsync(int id)
    {
        return await _db.NiciZycia.AsNoTracking()
            .Include(n => n.Smiertelnik)
                .ThenInclude(s => s.Modlitwy)
            .FirstOrDefaultAsync(n => n.Id == id);
    }

    public async Task<NicZycia?> PobierzNicSmiertelnikaAsync(string userId)
    {
        return await _db.NiciZycia.AsNoTracking()
            .Include(n => n.Smiertelnik)
                .ThenInclude(s => s.Modlitwy)
            .FirstOrDefaultAsync(n => n.Smiertelnik.UserId == userId);
    }

    public async Task<int> SynchronizujSmiertelnikowAsync()
    {
        // Każde konto z rolą Mortal musi mieć rekord w tabeli Smiertelnicy
        var uzytkownicyMortal = await _userManager.GetUsersInRoleAsync(UserRoles.Mortal);
        var istniejacyUserIds = await _db.Smiertelnicy
            .Where(s => s.UserId != null)
            .Select(s => s.UserId!)
            .ToListAsync();

        foreach (var u in uzytkownicyMortal)
        {
            if (!istniejacyUserIds.Contains(u.Id))
            {
                _db.Smiertelnicy.Add(new Smiertelnik
                {
                    UserId = u.Id,
                    Imie = string.IsNullOrWhiteSpace(u.DisplayName) ? (u.Email ?? "Nieznany śmiertelnik") : u.DisplayName,
                    PoziomPoboznosci = 0
                });
            }
        }
        await _db.SaveChangesAsync();

        // Tworzymy Nić Życia dla każdego śmiertelnika, który jeszcze jej nie posiada
        var bezNici = await _db.Smiertelnicy
            .Where(s => !_db.NiciZycia.Any(n => n.SmiertelnikId == s.Id))
            .ToListAsync();

        foreach (var s in bezNici)
        {
            _db.NiciZycia.Add(new NicZycia
            {
                SmiertelnikId = s.Id,
                DlugoscNici = 100,
                Status = StatusZycia.Aktywna,
                DataUtworzenia = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
        return bezNici.Count;
    }

    public async Task ZmienDlugoscNiciAsync(int id, int nowaDlugosc)
    {
        var nic = await _db.NiciZycia.FirstOrDefaultAsync(n => n.Id == id)
            ?? throw new KeyNotFoundException();

        if (nic.Status != StatusZycia.Aktywna)
        {
            throw new InvalidOperationException("Można zmieniać długość tylko aktywnej nici życia.");
        }
        if (nowaDlugosc < 1 || nowaDlugosc > 100)
        {
            throw new InvalidOperationException("Długość nici musi mieścić się w przedziale od 1% do 100%.");
        }

        nic.DlugoscNici = nowaDlugosc;
        await _db.SaveChangesAsync();
    }

    public async Task PrzetnijNicAsync(int id)
    {
        var nic = await _db.NiciZycia.FirstOrDefaultAsync(n => n.Id == id)
            ?? throw new KeyNotFoundException();

        if (nic.Status != StatusZycia.Aktywna)
        {
            throw new InvalidOperationException("Ta nić życia została już przecięta.");
        }

        nic.DlugoscNici = 0;
        nic.Status = StatusZycia.Przecieta;
        nic.DataPrzeciecia = DateTime.UtcNow;

        await _db.SaveChangesAsync();
    }

    public async Task WydajWyrokAsync(int id, string sedziaUserId, PrzeznaczenieDuszy przeznaczenie, string uzasadnienie)
    {
        var nic = await _db.NiciZycia.FirstOrDefaultAsync(n => n.Id == id)
            ?? throw new KeyNotFoundException();

        if (nic.Status == StatusZycia.Aktywna)
        {
            throw new InvalidOperationException("Najpierw należy przeciąć nić życia śmiertelnika, zanim dusza stanie przed sądem.");
        }
        if (nic.Status == StatusZycia.Osadzona)
        {
            throw new InvalidOperationException("Wyrok dla tej duszy został już wydany.");
        }
        if (string.IsNullOrWhiteSpace(uzasadnienie))
        {
            throw new InvalidOperationException("Podaj uzasadnienie wyroku w księdze Podziemi.");
        }

        nic.Status = StatusZycia.Osadzona;
        nic.Przeznaczenie = przeznaczenie;
        nic.UzasadnienieWyroku = uzasadnienie.Trim();
        nic.DataOsadzenia = DateTime.UtcNow;
        nic.SedziaUserId = sedziaUserId;

        await _db.SaveChangesAsync();
    }
}