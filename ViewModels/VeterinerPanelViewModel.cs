using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class VeterinerPanelViewModel
{
    public string AdSoyad { get; set; } = string.Empty;

    public string KlinikAdi { get; set; } = string.Empty;

    public int RandevuSayisi { get; set; }

    public int MuayeneSayisi { get; set; }

    public int CalismaGunuSayisi { get; set; }

    public int UzmanlikSayisi { get; set; }

    public int HizmetSayisi { get; set; }

    public int BugunkuRandevuSayisi { get; set; }

    public int BekleyenRandevuSayisi { get; set; }

    public int OnaylananRandevuSayisi { get; set; }

    public int TamamlananRandevuSayisi { get; set; }

    public int YaklasanRandevuSayisi { get; set; }

    public List<VeterinerRandevuOzet> BugunkuRandevular
        { get; set; } = new();

    public List<VeterinerRandevuOzet> YaklasanRandevular
        { get; set; } = new();

    public List<VeterinerCalismaOzet> CalismaProgrami
        { get; set; } = new();

    public List<string> Uzmanliklar
        { get; set; } = new();

    public List<VeterinerHizmetOzet> Hizmetler
        { get; set; } = new();
}

public class VeterinerRandevuOzet
{
    public int Id { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    public string HayvanTuru { get; set; } = string.Empty;

    public string HayvanIrki { get; set; } = string.Empty;

    public string HizmetAdi { get; set; } = string.Empty;

    public DateTime BaslangicZamani { get; set; }

    public DateTime BitisZamani { get; set; }

    public RandevuDurumu Durum { get; set; }
}

public class VeterinerCalismaOzet
{
    public DayOfWeek Gun { get; set; }

    public TimeOnly BaslangicSaati { get; set; }

    public TimeOnly BitisSaati { get; set; }
}

public class VeterinerHizmetOzet
{
    public string Ad { get; set; } = string.Empty;

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }
}