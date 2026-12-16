using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Olympus.Core.Entities;
using Olympus.Core.Interfaces;
using Olympus.DATA.Identity;
using Olympus.Web.ViewModels;

namespace Olympus.Web.Controllers;

// Moduł interwencji boskich: Bogowie zlecają zjawiska, błogosławieństwa i kary,
// interwencje globalne (wiele krain) zatwierdza Zeus.
[Authorize(Roles = UserRoles.God + "," + UserRoles.Zeus)]
public class InterwencjeController : Controller
{
    private readonly IInterwencjaService _interwencje;
    private readonly ILogger<InterwencjeController> _logger;

    public InterwencjeController(IInterwencjaService interwencje, ILogger<InterwencjeController> logger)
    {
        _interwencje = interwencje;
        _logger = logger;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool JestZeusem => User.IsInRole(UserRoles.Zeus);

    // ───────────── LISTA ─────────────

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var lista = await _interwencje.PobierzListeAsync(UserId, JestZeusem);
        return View(lista);
    }

    // ───────────── SZCZEGÓŁY ─────────────

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var interwencja = await _interwencje.PobierzAsync(id);
        if (interwencja == null || !MozeZarzadzac(interwencja))
        {
            return NotFound();
        }

        return View(new InterwencjaDetailsViewModel
        {
            Interwencja = interwencja,
            MozeZarzadzac = true,
            MozeRozpatrywac = JestZeusem && interwencja.Status == StatusInterwencji.Oczekujaca
        });
    }

    // ───────────── ZLECANIE ─────────────

    [HttpGet]
    public IActionResult Create()
    {
        return View(new InterwencjaFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InterwencjaFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var interwencja = await _interwencje.ZlecAsync(UserId, JestZeusem, DoDanych(model));

            TempData["SuccessMessage"] = interwencja.Status == StatusInterwencji.Oczekujaca
                ? "Interwencja globalna została zgłoszona i czeka na zatwierdzenie przez Zeusa."
                : "Interwencja została zesłana na świat śmiertelników.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się zlecić interwencji");
            ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisu interwencji. Spróbuj ponownie później.");
        }

        return View(model);
    }

    // ───────────── EDYCJA ─────────────

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var interwencja = await _interwencje.PobierzAsync(id);
        if (interwencja == null || !MozeZarzadzac(interwencja))
        {
            return NotFound();
        }
        if (interwencja.Status == StatusInterwencji.Odrzucona)
        {
            TempData["ErrorMessage"] = "Nie można edytować interwencji odrzuconej przez Zeusa.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new InterwencjaFormViewModel
        {
            Id = interwencja.Id,
            Typ = interwencja.Typ,
            Opis = interwencja.Opis,
            Kraina = interwencja.Kraina,
            CzyGlobalna = interwencja.CzyGlobalna
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, InterwencjaFormViewModel model)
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
            await _interwencje.AktualizujAsync(id, UserId, JestZeusem, DoDanych(model));
            TempData["SuccessMessage"] = model.CzyGlobalna && !JestZeusem
                ? "Interwencja została zaktualizowana i ponownie czeka na zatwierdzenie przez Zeusa."
                : "Interwencja została zaktualizowana.";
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
            _logger.LogError(ex, "Nie udało się zaktualizować interwencji {Id}", id);
            ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisu zmian. Spróbuj ponownie później.");
        }

        return View(model);
    }

    // ───────────── USUWANIE ─────────────

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var interwencja = await _interwencje.PobierzAsync(id);
        if (interwencja == null || !MozeZarzadzac(interwencja))
        {
            return NotFound();
        }
        return View(interwencja);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _interwencje.UsunAsync(id, UserId, JestZeusem);
            TempData["SuccessMessage"] = "Interwencja została odwołana.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się usunąć interwencji {Id}", id);
            TempData["ErrorMessage"] = "Wystąpił błąd podczas usuwania interwencji.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ───────────── ZEUS: interwencje do zatwierdzenia ─────────────

    [Authorize(Roles = UserRoles.Zeus)]
    [HttpGet]
    public async Task<IActionResult> DoZatwierdzenia()
    {
        var lista = await _interwencje.PobierzOczekujaceAsync();
        return View(lista);
    }

    [Authorize(Roles = UserRoles.Zeus)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rozpatrz(RozpatrzInterwencjeViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var bledy = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            TempData["ErrorMessage"] = string.Join(" ", bledy);
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        try
        {
            await _interwencje.RozpatrzAsync(model.Id, model.Zatwierdz, model.Komentarz);
            TempData["SuccessMessage"] = model.Zatwierdz
                ? "Interwencja została zatwierdzona."
                : "Interwencja została odrzucona.";
            return RedirectToAction(nameof(DoZatwierdzenia));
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
            _logger.LogError(ex, "Nie udało się rozpatrzyć interwencji {Id}", model.Id);
            TempData["ErrorMessage"] = "Wystąpił błąd podczas zapisu decyzji.";
        }
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    // ───────────── pomocnicze ─────────────

    // Bóg zarządza swoimi interwencjami, Zeus - wszystkimi
    private bool MozeZarzadzac(Interwencja i) => JestZeusem || i.Bog.UserId == UserId;

    private static InterwencjaDane DoDanych(InterwencjaFormViewModel m) => new()
    {
        Typ = m.Typ!.Value,
        Opis = m.Opis,
        Kraina = m.Kraina,
        CzyGlobalna = m.CzyGlobalna
    };
}
