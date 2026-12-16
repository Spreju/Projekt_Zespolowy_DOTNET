using System.ComponentModel.DataAnnotations;
using Olympus.Core.Entities;

namespace Olympus.Web.ViewModels;

public class SadDuszyViewModel
{
    public int NicId { get; set; }
    public string ImieSmiertelnika { get; set; } = string.Empty;
    public int PoziomPoboznosci { get; set; }
    public int LiczbaModlitw { get; set; }
    public int ZaakceptowaneModlitwy { get; set; }
    public int UkaraneModlitwy { get; set; }

    [Required(ErrorMessage = "Wybierz przeznaczenie duszy.")]
    public PrzeznaczenieDuszy? Przeznaczenie { get; set; }

    [Required(ErrorMessage = "Wpisz uzasadnienie wyroku.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Uzasadnienie musi mieć od 5 do 2000 znaków.")]
    public string UzasadnienieWyroku { get; set; } = string.Empty;
}