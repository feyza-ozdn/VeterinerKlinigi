using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class AdminPanelViewModel
{
    public int ToplamKullanici { get; set; }

    public int AktifVeteriner { get; set; }

    public int ToplamEvcilHayvan { get; set; }

    public int ToplamRandevu { get; set; }

    public int BekleyenRandevu { get; set; }

    public int OnaylananRandevu { get; set; }

    public int TamamlananRandevu { get; set; }

    public int ReddedilenRandevu { get; set; }

    public int IptalEdilenRandevu { get; set; }

    public decimal TamamlananHizmetTutari { get; set; }

    public List<AdminRandevuOzet> SonRandevular { get; set; }
        = new();

    public double YuzdeHesapla(int adet)
    {
        return ToplamRandevu == 0
            ? 0
            : Math.Round(adet * 100.0 / ToplamRandevu, 1);
    }
}

public class AdminRandevuOzet
{
    public int Id { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    public string VeterinerAdi { get; set; } = string.Empty;

    public string HizmetAdi { get; set; } = string.Empty;

    public DateTime BaslangicZamani { get; set; }

    public RandevuDurumu Durum { get; set; }

    public decimal Ucret { get; set; }
}