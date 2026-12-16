using System.ComponentModel.DataAnnotations;
using Olympus.Core.Entities;

namespace Olympus.Web.ViewModels;

public class InterwencjaFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Wybierz rodzaj interwencji.")]
    [Display(Name = "Rodzaj interwencji")]
    public TypInterwencji? Typ { get; set; }

    [Required(ErrorMessage = "Opis interwencji jest wymagany.")]
    [StringLength(1000, MinimumLength = 10,
        ErrorMessage = "Opis musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Opis")]
    public string Opis { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj krainę, której dotyczy interwencja.")]
    [StringLength(300, ErrorMessage = "Lista krain może mieć maksymalnie {1} znaków.")]
    // jawna lista liter zamiast \p{L} - walidacja w przeglądarce (JS) nie rozumie \p{L}
    [RegularExpression(@"^[A-Za-zĄĆĘŁŃÓŚŹŻąćęłńóśźż\s,\-]+$",
        ErrorMessage = "Nazwa krainy może zawierać tylko litery, spacje, myślniki i przecinki.")]
    [Display(Name = "Kraina (kilka krain oddziel przecinkami)")]
    public string Kraina { get; set; } = string.Empty;

    [Display(Name = "Interwencja globalna (wymaga zatwierdzenia przez Zeusa)")]
    public bool CzyGlobalna { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var liczbaKrain = (Kraina ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Length;

        if (liczbaKrain == 0)
        {
            yield return new ValidationResult("Podaj co najmniej jedną krainę.", new[] { nameof(Kraina) });
        }
        else if (liczbaKrain > 1 && !CzyGlobalna)
        {
            yield return new ValidationResult(
                "Interwencja na kilka krain jest globalna - zaznacz pole „Interwencja globalna”.",
                new[] { nameof(CzyGlobalna) });
        }
        else if (liczbaKrain == 1 && CzyGlobalna)
        {
            yield return new ValidationResult(
                "Interwencja globalna musi obejmować co najmniej dwie krainy.",
                new[] { nameof(Kraina) });
        }
    }
}

public class InterwencjaDetailsViewModel
{
    public Interwencja Interwencja { get; set; } = null!;
    public bool MozeZarzadzac { get; set; }
    public bool MozeRozpatrywac { get; set; }

    public bool MozeEdytowac => MozeZarzadzac && Interwencja.Status != StatusInterwencji.Odrzucona;
}

public class RozpatrzInterwencjeViewModel
{
    public int Id { get; set; }

    public bool Zatwierdz { get; set; }

    [StringLength(500, ErrorMessage = "Komentarz może mieć maksymalnie {1} znaków.")]
    [Display(Name = "Komentarz Zeusa")]
    public string? Komentarz { get; set; }
}
