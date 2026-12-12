using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class UyePanelViewModel
{
    public int ToplamHayvan { get; set; }

    public int ToplamRandevu { get; set; }

    public int YaklasanRandevuSayisi { get; set; }

    public int YaklasanAsiSayisi { get; set; }

    public int GecmisAsiPlaniSayisi { get; set; }

    public List<UyeHayvanOzet> Hayvanlar { get; set; }
        = new();

    public List<UyeRandevuOzet> YaklasanRandevular { get; set; }
        = new();

    public List<UyeAsiOzet> AsiHatirlatmalari { get; set; }
        = new();
}

public class UyeHayvanOzet
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string Irk { get; set; } = string.Empty;

    public DateTime DogumTarihi { get; set; }

    public double Kilo { get; set; }

    public int Yas
    {
        get
        {
            var bugun = DateTime.Today;

            int yas = bugun.Year - DogumTarihi.Year;

            if (DogumTarihi.Date > bugun.AddYears(-yas))
            {
                yas--;
            }

            return Math.Max(0, yas);
        }
    }

    public string HayvanIkonu
    {
        get
        {
            return Tur.Trim().ToLowerInvariant() switch
            {
                "kedi" => "🐱",
                "köpek" => "🐶",
                "kopek" => "🐶",
                "kuş" => "🐦",
                "kus" => "🐦",
                "tavşan" => "🐰",
                "tavsan" => "🐰",
                "hamster" => "🐹",
                "balık" => "🐠",
                _ => "🐾"
            };
        }
    }
}

public class UyeRandevuOzet
{
    public int Id { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    public string VeterinerAdi { get; set; } = string.Empty;

    public string HizmetAdi { get; set; } = string.Empty;

    public DateTime BaslangicZamani { get; set; }

    public DateTime BitisZamani { get; set; }

    public RandevuDurumu Durum { get; set; }

    public decimal Ucret { get; set; }
}

public class UyeAsiOzet
{
    public int HayvanId { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    public string AsiAdi { get; set; } = string.Empty;

    public DateTime SonrakiDozTarihi { get; set; }

    public int KalanGun =>
        (SonrakiDozTarihi.Date - DateTime.Today).Days;
}