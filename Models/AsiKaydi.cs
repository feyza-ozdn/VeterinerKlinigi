using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class AsiKaydi
{
    [Key]
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Aşı Tarihi")]
    public DateTime AsiTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }
}