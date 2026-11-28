using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class EvcilHayvan
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;

    public IdentityUser Sahip { get; set; } = null!;

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Hayvan Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan türü zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(100)]
    public string Irk { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; }

    [Range(0.01, 1000, ErrorMessage = "Geçerli bir kilo giriniz.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }
}