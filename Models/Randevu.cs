using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Randevu
{
    [Key]
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }

    public Hizmet Hizmet { get; set; } = null!;

    [Required]
    [Display(Name = "Randevu Başlangıcı")]
    public DateTime BaslangicZamani { get; set; }

    [Required]
    [Display(Name = "Randevu Bitişi")]
    public DateTime BitisZamani { get; set; }

    [Range(1, 480)]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; }

    [Range(0, 1000000)]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Randevu Durumu")]
    public RandevuDurumu Durum { get; set; }
        = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Randevu Notu")]
    public string? Not { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; }
        = DateTime.UtcNow;
}