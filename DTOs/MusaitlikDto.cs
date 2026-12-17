
namespace VeterinerKlinigi.DTOs;

public class MusaitlikDto
{
    public int HizmetId { get; set; }

    public string HizmetAdi { get; set; } = string.Empty;

    public DateTime Baslangic { get; set; }

    public DateTime Bitis { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public int MusaitVeterinerSayisi { get; set; }

    public List<MusaitVeterinerDto> Veterinerler { get; set; } = new();

    public string Mesaj { get; set; } = string.Empty;
}
