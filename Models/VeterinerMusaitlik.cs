using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class VeterinerMusaitlik
{
    [Key]
    public int Id { get; set; }

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Required]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;
}