using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Olympus.Core.Entities;
using Olympus.Data.Identity;
using Olympus.DATA.Identity;

namespace Olympus.Data.Data;

public static class OlympusDataSeeder
{
    private const string DomyslneHaslo = "Olimp2026!";

    /// <summary>Wstawia bóstwa olimpijskie, jeśli tabela Bogowie jest pusta.</summary>
    public static async Task SeedBogowieAsync(ApplicationDbContext db)
    {
        if (await db.Bogowie.AnyAsync())
        {
            return;
        }

        db.Bogowie.AddRange(
            new Bog { Imie = "Zeus", Domena = "niebo i burze" },
            new Bog { Imie = "Hera", Domena = "małżeństwo i rodzina" },
            new Bog { Imie = "Posejdon", Domena = "morza i trzęsienia ziemi" },
            new Bog { Imie = "Demeter", Domena = "urodzaj i rolnictwo" },
            new Bog { Imie = "Atena", Domena = "mądrość i wojna" },
            new Bog { Imie = "Apollo", Domena = "światło, muzyka i proroctwa" },
            new Bog { Imie = "Artemida", Domena = "łowy i księżyc" },
            new Bog { Imie = "Ares", Domena = "wojna" },
            new Bog { Imie = "Afrodyta", Domena = "miłość i piękno" },
            new Bog { Imie = "Hefajstos", Domena = "kuźnia i ogień" },
            new Bog { Imie = "Hermes", Domena = "podróże i handel" },
            new Bog { Imie = "Dionizos", Domena = "wino i radość" });

        await db.SaveChangesAsync();
    }

    /// <summary>Tworzy konta dla Zeusa (admina), pozostałych Bogów oraz ról funkcyjnych.</summary>
    public static async Task SeedKontaSystemoweAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        var kontaBogow = new (string ImieBoga, string Email, string[] Role)[]
        {
            ("Zeus", "zeus@olympus.pl", [UserRoles.Zeus, UserRoles.God]),
            ("Hera", "hera@olympus.pl", [UserRoles.God]),
            ("Posejdon", "posejdon@olympus.pl", [UserRoles.God]),
            ("Demeter", "demeter@olympus.pl", [UserRoles.God]),
            ("Atena", "atena@olympus.pl", [UserRoles.God]),
            ("Apollo", "apollo@olympus.pl", [UserRoles.God]),
            ("Artemida", "artemida@olympus.pl", [UserRoles.God]),
            ("Ares", "ares@olympus.pl", [UserRoles.God]),
            ("Afrodyta", "afrodyta@olympus.pl", [UserRoles.God]),
            ("Hefajstos", "hefajstos@olympus.pl", [UserRoles.God]),
            ("Hermes", "hermes@olympus.pl", [UserRoles.God]),
            ("Dionizos", "dionizos@olympus.pl", [UserRoles.God])
        };

        foreach (var (imieBoga, email, role) in kontaBogow)
        {
            var user = await PobierzLubUtworzKontoAsync(userManager, email, imieBoga, role);

            var bog = await db.Bogowie.FirstOrDefaultAsync(b => b.Imie == imieBoga);
            if (bog != null && bog.UserId != user.Id)
            {
                bog.UserId = user.Id;
            }
        }

        var kontaFunkcyjne = new (string DisplayName, string Email, string[] Role)[]
        {
            ("Hades", "hades@olympus.pl", [UserRoles.Hades]),
            ("Wyrocznia Delficka", "wyrocznia@olympus.pl", [UserRoles.Oracle]),
            ("Herakles", "heros@olympus.pl", [UserRoles.Hero])
        };

        foreach (var (displayName, email, role) in kontaFunkcyjne)
        {
            await PobierzLubUtworzKontoAsync(userManager, email, displayName, role);
        }

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> PobierzLubUtworzKontoAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string displayName,
        string[] role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = displayName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, DomyslneHaslo);
            if (!createResult.Succeeded)
            {
                var bledy = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Nie udało się utworzyć konta {email}: {bledy}");
            }
        }

        foreach (var rola in role)
        {
            if (!await userManager.IsInRoleAsync(user, rola))
            {
                await userManager.AddToRoleAsync(user, rola);
            }
        }

        return user;
    }
}