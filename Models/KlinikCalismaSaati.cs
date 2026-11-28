using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class KlinikCalismaSaati
{
    [Key]
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik Klinik { get; set; } = null!;

    [Required]
    [Display(Name = "Çalışma Günü")]
    public DayOfWeek Gun { get; set; }

    [Required]
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Required]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; }

    [Display(Name = "Açık mı?")]
    public bool AcikMi { get; set; } = true;
}