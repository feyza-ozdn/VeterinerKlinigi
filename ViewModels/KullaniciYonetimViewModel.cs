namespace VeterinerKlinigi.ViewModels;

public class KullaniciYonetimViewModel
{
    public string Id { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string KullaniciAdi { get; set; } = string.Empty;

    public bool EmailOnayliMi { get; set; }

    public bool KilitliMi { get; set; }

    public List<string> Roller { get; set; } = new();

    public int HayvanSayisi { get; set; }

    public string? VeterinerAdi { get; set; }

    public bool VeterinerAktifMi { get; set; }

    public bool VeterinerHesabiVarMi { get; set; }
}