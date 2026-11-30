using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class VeterinerHesapViewModel
{
    public int VeterinerId { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre),
        ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrarı")]
    public string SifreTekrar { get; set; } = string.Empty;
}