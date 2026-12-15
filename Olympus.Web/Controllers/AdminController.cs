using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Olympus.Data.Data;
using Olympus.Data.Identity;
using Olympus.DATA.Identity;
using Olympus.Web.ViewModels;

namespace Olympus.Web.Controllers;

[Authorize(Roles = UserRoles.Zeus)]
public class AdminController : Controller
{
    private static readonly string[] DostepneRole =
    [
        UserRoles.Mortal,
        UserRoles.Hero,
        UserRoles.God,
        UserRoles.Hades,
        UserRoles.Oracle,
        UserRoles.Zeus
    ];

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public AdminController(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var uzytkownicy = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var bogowie = await _db.Bogowie
            .AsNoTracking()
            .Where(b => b.UserId != null)
            .ToDictionaryAsync(b => b.UserId!, b => $"{b.Imie} ({b.Domena})");

        var lista = new List<UzytkownikRolaViewModel>();
        foreach (var user in uzytkownicy)
        {
            var role = await _userManager.GetRolesAsync(user);
            bogowie.TryGetValue(user.Id, out var przypisanyBog);

            lista.Add(new UzytkownikRolaViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                DisplayName = user.DisplayName,
                Role = role,
                PrzypisanyBog = przypisanyBog
            });
        }

        return View(lista);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var obecneRole = await _userManager.GetRolesAsync(user);
        var obecnyBog = await _db.Bogowie.FirstOrDefaultAsync(b => b.UserId == user.Id);

        var model = new ZarzadzajUzytkownikiemViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            WybraneRole = obecneRole.ToList(),
            WszystkieRole = DostepneRole.ToList(),
            WybranyBogId = obecnyBog?.Id
        };

        await WypelnijDostepnychBogowAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ZarzadzajUzytkownikiemViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null)
        {
            return NotFound();
        }

        var wybraneRole = model.WybraneRole
            .Where(r => DostepneRole.Contains(r))
            .Distinct()
            .ToList();

        // Zabezpieczenie przed przypadkowym odebraniem sobie roli Zeusa
        var aktualnyUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user.Id == aktualnyUserId && !wybraneRole.Contains(UserRoles.Zeus))
        {
            wybraneRole.Add(UserRoles.Zeus);
        }

        // Jeśli wybrano bóstwo, automatycznie dodajemy rolę God
        if (model.WybranyBogId.HasValue && !wybraneRole.Contains(UserRoles.God))
        {
            wybraneRole.Add(UserRoles.God);
        }

        var obecneRole = await _userManager.GetRolesAsync(user);
        var doDodania = wybraneRole.Except(obecneRole).ToList();
        var doUsuniecia = obecneRole.Except(wybraneRole).ToList();

        if (doDodania.Count > 0)
        {
            await _userManager.AddToRolesAsync(user, doDodania);
        }
        if (doUsuniecia.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, doUsuniecia);
        }

        // Aktualizacja powiązania z tabelą Bogowie
        var dotychczasowiBogowie = await _db.Bogowie
            .Where(b => b.UserId == user.Id)
            .ToListAsync();

        foreach (var bog in dotychczasowiBogowie)
        {
            bog.UserId = null;
        }

        if (model.WybranyBogId.HasValue)
        {
            var wybranyBog = await _db.Bogowie.FirstOrDefaultAsync(b => b.Id == model.WybranyBogId.Value);
            if (wybranyBog != null && (wybranyBog.UserId == null || wybranyBog.UserId == user.Id))
            {
                wybranyBog.UserId = user.Id;
            }
        }

        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Zaktualizowano uprawnienia dla użytkownika {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task WypelnijDostepnychBogowAsync(ZarzadzajUzytkownikiemViewModel model)
    {
        var bogowie = await _db.Bogowie
            .AsNoTracking()
            .Where(b => b.UserId == null || b.UserId == model.UserId)
            .OrderBy(b => b.Imie)
            .ToListAsync();

        model.DostepniBogowie = bogowie.Select(b => new SelectListItem
        {
            Value = b.Id.ToString(),
            Text = $"{b.Imie} ({b.Domena})",
            Selected = b.Id == model.WybranyBogId
        }).ToList();
    }
}