using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class VeterinerMusaitlikViewModel
{
    public int VeterinerId { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public List<VeterinerMusaitlikGunuViewModel> Gunler
        { get; set; } = new();
}

public class VeterinerMusaitlikGunuViewModel
{
    public DayOfWeek Gun { get; set; }

    public bool KlinikAcikMi { get; set; }

    public TimeOnly KlinikAcilisSaati { get; set; }

    public TimeOnly KlinikKapanisSaati { get; set; }

    public bool AktifMi { get; set; }

    [DataType(DataType.Time)]
    public TimeOnly BaslangicSaati { get; set; }

    [DataType(DataType.Time)]
    public TimeOnly BitisSaati { get; set; }
}