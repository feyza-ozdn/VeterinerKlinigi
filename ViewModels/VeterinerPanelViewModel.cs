namespace VeterinerKlinigi.ViewModels;

public class VeterinerPanelViewModel
{
    public int VeterinerId { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public string? Email { get; set; }

    public int UzmanlikSayisi { get; set; }

    public int HizmetSayisi { get; set; }

    public int CalismaGunuSayisi { get; set; }

    public int RandevuSayisi { get; set; }

    public int MuayeneSayisi { get; set; }
}