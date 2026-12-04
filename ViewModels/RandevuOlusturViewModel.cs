using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class RandevuOlusturViewModel
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Lütfen evcil hayvanınızı seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Lütfen hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Lütfen veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime? Tarih { get; set; }

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Randevu Saati")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500,
        ErrorMessage = "Randevu notu en fazla 500 karakter olabilir.")]
    [Display(Name = "Randevu Notu")]
    public string? Not { get; set; }
}