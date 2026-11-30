using System.ComponentModel.DataAnnotations;
using Olympus.Core.Entities;

namespace Olympus.Web.ViewModels;

// model formularza zlecania i edycji misji
public class MisjaFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Tytuł misji jest wymagany.")]
    [StringLength(100, MinimumLength = 3,
        ErrorMessage = "Tytuł musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Tytuł")]
    public string Tytul { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis misji jest wymagany.")]
    [StringLength(2000, MinimumLength = 10,
        ErrorMessage = "Opis musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Opis")]
    public string Opis { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Poziom trudności musi mieścić się w przedziale od {1} do {2}.")]
    [Display(Name = "Poziom trudności (1-5)")]
    public int PoziomTrudnosci { get; set; } = 1;

    [DataType(DataType.Date)]
    [Display(Name = "Termin wykonania (opcjonalnie)")]
    public DateOnly? Termin { get; set; }

    // uzywane tylko przy edycji (nowa misja jest zawsze aktywna)
    [Display(Name = "Status misji")]
    public StatusMisji Status { get; set; } = StatusMisji.Aktywna;
}

// model listy misji
public class MisjaIndexViewModel
{
    public IReadOnlyList<Misja> Misje { get; set; } = new List<Misja>();
    public string UserId { get; set; } = string.Empty;
    public bool JestZeusem { get; set; }
    public bool MozeZlecac { get; set; }

    // edytowac i usuwac moze autor-bog albo zeus
    public bool MozeZarzadzac(Misja m) =>
        JestZeusem || (m.Bog.UserId != null && m.Bog.UserId == UserId);
}

// model szczegolow misji
public class MisjaDetailsViewModel
{
    public Misja Misja { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public bool MozeZarzadzac { get; set; }
    public bool MozePrzyjac { get; set; }

    // przypisanie zalogowanego herosa (null = jeszcze nie przyjal)
    public MisjaHeros? MojaRealizacja { get; set; }

    public bool MozeZglosic =>
        MojaRealizacja is { Status: StatusRealizacji.Przyjeta }
        && Misja.Status == StatusMisji.Aktywna;
}

// model formularza raportu herosa
public class MisjaRaportViewModel
{
    public int Id { get; set; }

    public string? MisjaTytul { get; set; }

    [Required(ErrorMessage = "Raport jest wymagany.")]
    [StringLength(2000, MinimumLength = 10,
        ErrorMessage = "Raport musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Raport z wykonania misji")]
    public string Raport { get; set; } = string.Empty;
}