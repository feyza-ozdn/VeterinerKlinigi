namespace VeterinerKlinigi.ViewModels;

public class VeterinerYetkinlikViewModel
{
    public int VeterinerId { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public List<int> SeciliUzmanlikIds { get; set; } = new();

    public List<int> SeciliHizmetIds { get; set; } = new();

    public List<YetkinlikSecenekViewModel> Uzmanliklar
        { get; set; } = new();

    public List<YetkinlikSecenekViewModel> Hizmetler
        { get; set; } = new();
}

public class YetkinlikSecenekViewModel
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;
}