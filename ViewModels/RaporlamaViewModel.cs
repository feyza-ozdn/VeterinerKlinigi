namespace VeterinerKlinigi.ViewModels;

public class RaporlamaViewModel
{
    public DateTime? BaslangicTarihi { get; set; }

    public DateTime? BitisTarihi { get; set; }

    // Genel sistem istatistikleri
    public int ToplamKullanici { get; set; }

    public int ToplamUye { get; set; }

    public int ToplamKlinik { get; set; }

    public int ToplamEvcilHayvan { get; set; }

    public int AktifVeteriner { get; set; }

    public int AktifHizmet { get; set; }

    public int ToplamAsiKaydi { get; set; }

    public int ToplamMuayeneKaydi { get; set; }

    // Randevu istatistikleri
    public int ToplamRandevu { get; set; }

    public int BekleyenRandevu { get; set; }

    public int OnaylananRandevu { get; set; }

    public int ReddedilenRandevu { get; set; }

    public int TamamlananRandevu { get; set; }

    public int IptalEdilenRandevu { get; set; }

    public decimal ToplamGelir { get; set; }

    public double TamamlanmaOrani { get; set; }

    public List<VeterinerRaporSatiri>
        VeterinerRaporlari { get; set; } = new();

    public List<HizmetRaporSatiri>
        HizmetRaporlari { get; set; } = new();
}

public class VeterinerRaporSatiri
{
    public string VeterinerAdi { get; set; }
        = string.Empty;

    public int ToplamRandevu { get; set; }

    public int TamamlananRandevu { get; set; }

    public int IptalEdilenRandevu { get; set; }

    public int ReddedilenRandevu { get; set; }

    public decimal Gelir { get; set; }
}

public class HizmetRaporSatiri
{
    public string HizmetAdi { get; set; }
        = string.Empty;

    public int ToplamRandevu { get; set; }

    public int TamamlananRandevu { get; set; }

    public decimal Gelir { get; set; }
}