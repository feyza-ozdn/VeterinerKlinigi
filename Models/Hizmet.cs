using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Hizmet
{
    [Key]
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik Klinik { get; set; } = null!;

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(1, 480, ErrorMessage = "Hizmet süresi 1-480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; }

    [Range(0, 1000000, ErrorMessage = "Geçerli bir ücret giriniz.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;
}