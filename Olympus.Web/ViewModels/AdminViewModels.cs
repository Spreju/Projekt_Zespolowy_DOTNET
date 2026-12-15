using Microsoft.AspNetCore.Mvc.Rendering;

namespace Olympus.Web.ViewModels;

public class UzytkownikRolaViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public IList<string> Role { get; set; } = new List<string>();
    public string? PrzypisanyBog { get; set; }
}

public class ZarzadzajUzytkownikiemViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    public List<string> WybraneRole { get; set; } = new();
    public List<string> WszystkieRole { get; set; } = new();

    public int? WybranyBogId { get; set; }
    public List<SelectListItem> DostepniBogowie { get; set; } = new();
}