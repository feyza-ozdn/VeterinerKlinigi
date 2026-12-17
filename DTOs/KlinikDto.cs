
namespace VeterinerKlinigi.DTOs;

public class KlinikDto
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Adres { get; set; } = string.Empty;

    public string Telefon { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Aciklama { get; set; }
}
