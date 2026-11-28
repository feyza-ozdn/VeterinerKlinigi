using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    [Key]
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik Klinik { get; set; } = null!;

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(500)]
    [Display(Name = "Özgeçmiş")]
    public string? Ozgecmis { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    public string? KullaniciId { get; set; }

    public IdentityUser? Kullanici { get; set; }
}