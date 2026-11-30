using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class KlinikCalismaSaatiViewModel
{
    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;

    public List<CalismaGunuViewModel> Gunler { get; set; }
        = new();
}

public class CalismaGunuViewModel
{
    public DayOfWeek Gun { get; set; }

    public bool AcikMi { get; set; }

    [DataType(DataType.Time)]
    public TimeOnly AcilisSaati { get; set; }

    [DataType(DataType.Time)]
    public TimeOnly KapanisSaati { get; set; }
}