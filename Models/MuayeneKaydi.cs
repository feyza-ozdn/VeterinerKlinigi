using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class MuayeneKaydi
{
    [Key]
    public int Id { get; set; }

    public int RandevuId { get; set; }

    public Randevu Randevu { get; set; } = null!;

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Teşhis")]
    public string? Teshis { get; set; }

    [StringLength(1000)]
    [Display(Name = "Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(1000)]
    [Display(Name = "Öneriler")]
    public string? Oneriler { get; set; }

    [Display(Name = "Kayıt Tarihi")]
    public DateTime KayitTarihi { get; set; }
        = DateTime.UtcNow;
}