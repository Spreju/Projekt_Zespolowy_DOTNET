using System.ComponentModel.DataAnnotations;

namespace Olympus.Core.Entities;

public enum TypInterwencji
{
    [Display(Name = "Zjawisko naturalne")]
    ZjawiskoNaturalne = 0,

    [Display(Name = "Błogosławieństwo")]
    Blogoslawienstwo = 1,

    [Display(Name = "Kara")]
    Kara = 2
}
