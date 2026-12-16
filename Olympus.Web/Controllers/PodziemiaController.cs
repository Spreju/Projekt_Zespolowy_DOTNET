using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Olympus.Core.Entities;
using Olympus.Core.Interfaces;
using Olympus.DATA.Identity;
using Olympus.Web.Services;
using Olympus.Web.ViewModels;

namespace Olympus.Web.Controllers;

[Authorize]
public class PodziemiaController : Controller
{
    private const string RoleHadesu = UserRoles.Hades + "," + UserRoles.Zeus;

    private readonly IHadesService _hades;
    private readonly ISadDuszyPdfService _pdfService;
    private readonly ILogger<PodziemiaController> _logger;

    public PodziemiaController(
        IHadesService hades,
        ISadDuszyPdfService pdfService,
        ILogger<PodziemiaController> logger)
    {
        _hades = hades;
        _pdfService = pdfService;
        _logger = logger;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // ───────────── HADES / ZEUS: Rejestr Nici Życia ─────────────

    [Authorize(Roles = RoleHadesu)]
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        await _hades.SynchronizujSmiertelnikowAsync();
        var lista = await _hades.PobierzWszystkieNiciAsync();
        return View(lista);
    }

    [Authorize(Roles = RoleHadesu)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ZmienDlugosc(int id, int nowaDlugosc)
    {
        try
        {
            await _hades.ZmienDlugoscNiciAsync(id, nowaDlugosc);
            TempData["SuccessMessage"] = $"Zaktualizowano długość nici życia na {nowaDlugosc}%.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleHadesu)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Przetnij(int id)
    {
        try
        {
            await _hades.PrzetnijNicAsync(id);
            TempData["SuccessMessage"] = "Nić życia została przecięta. Dusza oczekuje na Sąd Hadesa.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleHadesu)]
    [HttpGet]
    public async Task<IActionResult> Sad(int id)
    {
        var nic = await _hades.PobierzNicAsync(id);
        if (nic == null)
        {
            return NotFound();
        }
        if (nic.Status != StatusZycia.Przecieta)
        {
            TempData["ErrorMessage"] = "Sąd można przeprowadzić wyłącznie dla duszy z przeciętą nicią życia.";
            return RedirectToAction(nameof(Index));
        }

        var sugerowane = nic.Smiertelnik.PoziomPoboznosci switch
        {
            >= 3 => PrzeznaczenieDuszy.Elizjum,
            >= 1 => PrzeznaczenieDuszy.LakiAsfodelowe,
            _ => PrzeznaczenieDuszy.Tartar
        };

        return View(new SadDuszyViewModel
        {
            NicId = nic.Id,
            ImieSmiertelnika = nic.Smiertelnik.Imie,
            PoziomPoboznosci = nic.Smiertelnik.PoziomPoboznosci,
            LiczbaModlitw = nic.Smiertelnik.Modlitwy.Count,
            ZaakceptowaneModlitwy = nic.Smiertelnik.Modlitwy.Count(m => m.Status == StatusModlitwy.Zaakceptowana),
            UkaraneModlitwy = nic.Smiertelnik.Modlitwy.Count(m => m.Status == StatusModlitwy.Ukarana),
            Przeznaczenie = sugerowane
        });
    }

    [Authorize(Roles = RoleHadesu)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sad(SadDuszyViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _hades.WydajWyrokAsync(model.NicId, UserId, model.Przeznaczenie!.Value, model.UzasadnienieWyroku);
            TempData["SuccessMessage"] = "Wyrok Sądu Dusz został zapisany w księgach Podziemi.";
            return RedirectToAction(nameof(Details), new { id = model.NicId });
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
            _logger.LogError(ex, "Błąd podczas wydawania wyroku dla nici {Id}", model.NicId);
            ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisu wyroku.");
        }

        return View(model);
    }

    // ───────────── ŚMIERTELNIK: Podgląd własnej Nici Życia ─────────────

    [Authorize(Roles = UserRoles.Mortal)]
    [HttpGet]
    public async Task<IActionResult> MojaNic()
    {
        await _hades.SynchronizujSmiertelnikowAsync();
        var nic = await _hades.PobierzNicSmiertelnikaAsync(UserId);
        if (nic == null)
        {
            return NotFound();
        }
        return View("Details", nic);
    }

    // ───────────── SZCZEGÓŁY i EKSPORT DO PDF ─────────────

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var nic = await _hades.PobierzNicAsync(id);
        if (nic == null || !MaDostep(nic))
        {
            return NotFound();
        }
        return View(nic);
    }

    [HttpGet]
    public async Task<IActionResult> PobierzPdf(int id)
    {
        var nic = await _hades.PobierzNicAsync(id);
        if (nic == null || !MaDostep(nic))
        {
            return NotFound();
        }
        if (nic.Status != StatusZycia.Osadzona)
        {
            TempData["ErrorMessage"] = "Akt PDF można wygenerować dopiero po wydaniu wyroku Sądu Dusz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var pdfBytes = _pdfService.GenerujAktSadu(nic);
        return File(pdfBytes, "application/pdf", $"Akt_Sadu_Duszy_{nic.Id}.pdf");
    }

    private bool MaDostep(NicZycia nic) =>
        User.IsInRole(UserRoles.Hades)
        || User.IsInRole(UserRoles.Zeus)
        || nic.Smiertelnik.UserId == UserId;
}