using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Olympus.Core.Entities;
using Olympus.Core.Interfaces;
using Olympus.Data.Identity;
using Olympus.DATA.Identity;
using Olympus.Web.ViewModels;

namespace Olympus.Web.Controllers;

// wejsc moga tylko heros, bog i zeus
[Authorize(Roles = UserRoles.Hero + "," + UserRoles.God + "," + UserRoles.Zeus)]
public class MisjeController : Controller
{
    // role bogow dla akcji zlecania, edycji i usuwania
    private const string RoleBogowie = UserRoles.God + "," + UserRoles.Zeus;

    private readonly IMisjaService _misje;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<MisjeController> _logger;

    public MisjeController(
        IMisjaService misje,
        UserManager<ApplicationUser> userManager,
        ILogger<MisjeController> logger)
    {
        _misje = misje;
        _userManager = userManager;
        _logger = logger;
    }

    // id uzytkownika z claima w ClaimsIdentity
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // lista i szczegoly (heros, bog, zeus)

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var lista = await _misje.PobierzWszystkieAsync();
        return View(new MisjaIndexViewModel
        {
            Misje = lista,
            UserId = UserId,
            JestZeusem = User.IsInRole(UserRoles.Zeus),
            MozeZlecac = User.IsInRole(UserRoles.God) || User.IsInRole(UserRoles.Zeus)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var misja = await _misje.PobierzAsync(id);
        if (misja == null)
        {
            return NotFound();
        }

        // czy zalogowany heros juz przyjal te misje
        var moja = misja.Herosi.FirstOrDefault(h => h.Heros.UserId == UserId);
        var terminMinal = misja.Termin.HasValue
            && misja.Termin.Value < DateOnly.FromDateTime(DateTime.UtcNow);

        return View(new MisjaDetailsViewModel
        {
            Misja = misja,
            UserId = UserId,
            MozeZarzadzac = MozeZarzadzac(misja),
            MojaRealizacja = moja,
            MozePrzyjac = User.IsInRole(UserRoles.Hero)
                && moja == null
                && misja.Status == StatusMisji.Aktywna
                && !terminMinal
        });
    }

    // zlecanie misji (bog, zeus)

    [Authorize(Roles = RoleBogowie)]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new MisjaFormViewModel());
    }

    [Authorize(Roles = RoleBogowie)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MisjaFormViewModel model)
    {
        // walidacja z atrybutow w viewmodelu
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _misje.ZlecAsync(UserId, DoDanych(model));
            TempData["SuccessMessage"] = "Misja została zlecona.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            // blad biznesowy: pokazujemy komunikat z serwisu
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            // nieoczekiwany blad: logujemy, uzytkownikowi dajemy ogolny komunikat
            _logger.LogError(ex, "Nie udało się zapisać misji");
            ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisu misji. Spróbuj ponownie później.");
        }

        return View(model);
    }

    // edycja (bog, zeus)

    [Authorize(Roles = RoleBogowie)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var misja = await _misje.PobierzAsync(id);
        if (misja == null || !MozeZarzadzac(misja))
        {
            return NotFound();
        }

        return View(new MisjaFormViewModel
        {
            Id = misja.Id,
            Tytul = misja.Tytul,
            Opis = misja.Opis,
            PoziomTrudnosci = misja.PoziomTrudnosci,
            Termin = misja.Termin,
            Status = misja.Status
        });
    }

    [Authorize(Roles = RoleBogowie)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MisjaFormViewModel model)
    {
        // id z adresu musi zgadzac sie z id z formularza
        if (id != model.Id)
        {
            return BadRequest();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _misje.AktualizujAsync(id, UserId, User.IsInRole(UserRoles.Zeus), DoDanych(model));
            TempData["SuccessMessage"] = "Misja została zaktualizowana.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się zaktualizować misji {Id}", id);
            ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisu zmian. Spróbuj ponownie później.");
        }

        return View(model);
    }

    // usuwanie (bog, zeus)

    [Authorize(Roles = RoleBogowie)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var misja = await _misje.PobierzAsync(id);
        if (misja == null || !MozeZarzadzac(misja))
        {
            return NotFound();
        }
        return View(misja);
    }

    [Authorize(Roles = RoleBogowie)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _misje.UsunAsync(id, UserId, User.IsInRole(UserRoles.Zeus));
            TempData["SuccessMessage"] = "Misja została usunięta.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się usunąć misji {Id}", id);
            TempData["ErrorMessage"] = "Wystąpił błąd podczas usuwania misji.";
        }
        return RedirectToAction(nameof(Index));
    }

    // heros: moje misje, przyjmowanie, raport

    [Authorize(Roles = UserRoles.Hero)]
    [HttpGet]
    public async Task<IActionResult> Moje()
    {
        var lista = await _misje.PobierzMisjeHerosaAsync(UserId);
        return View(lista);
    }

    [Authorize(Roles = UserRoles.Hero)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Przyjmij(int id)
    {
        try
        {
            // imie herosa bierzemy z nazwy wyswietlanej konta
            var user = await _userManager.GetUserAsync(User);
            var imie = !string.IsNullOrWhiteSpace(user?.DisplayName) ? user.DisplayName : User.Identity?.Name ?? string.Empty;

            await _misje.PrzyjmijAsync(id, UserId, imie);
            TempData["SuccessMessage"] = "Misja została przyjęta. Powodzenia, herosie!";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się przyjąć misji {Id}", id);
            TempData["ErrorMessage"] = "Wystąpił błąd podczas przyjmowania misji.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = UserRoles.Hero)]
    [HttpGet]
    public async Task<IActionResult> Raport(int id)
    {
        var misja = await _misje.PobierzAsync(id);
        var moja = misja?.Herosi.FirstOrDefault(h => h.Heros.UserId == UserId);

        // raport mozna zlozyc tylko do wlasnej, przyjetej misji
        if (misja == null || moja == null)
        {
            return NotFound();
        }
        if (moja.Status != StatusRealizacji.Przyjeta || misja.Status != StatusMisji.Aktywna)
        {
            TempData["ErrorMessage"] = "Nie można złożyć raportu z tej misji.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new MisjaRaportViewModel { Id = id, MisjaTytul = misja.Tytul });
    }

    [Authorize(Roles = UserRoles.Hero)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Raport(int id, MisjaRaportViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _misje.ZglosWykonanieAsync(id, UserId, model.Raport);
            TempData["SuccessMessage"] = "Raport został zapisany. Misja wykonana!";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się zapisać raportu z misji {Id}", id);
            ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisu raportu. Spróbuj ponownie później.");
        }

        return View(model);
    }

    // pomocnicze

    // autor-bog albo zeus
    private bool MozeZarzadzac(Misja misja) =>
        User.IsInRole(UserRoles.Zeus) || (misja.Bog.UserId != null && misja.Bog.UserId == UserId);

    // przepisanie viewmodelu na dane dla serwisu
    private static MisjaDane DoDanych(MisjaFormViewModel m) => new()
    {
        Tytul = m.Tytul,
        Opis = m.Opis,
        PoziomTrudnosci = m.PoziomTrudnosci,
        Termin = m.Termin,
        Status = m.Status
    };
}