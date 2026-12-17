
namespace VeterinerKlinigi.DTOs;

public class HizmetDto
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string? Aciklama { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;
}
