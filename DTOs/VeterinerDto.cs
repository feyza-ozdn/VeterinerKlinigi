
namespace VeterinerKlinigi.DTOs;

public class VeterinerDto
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Soyad { get; set; } = string.Empty;

    public string? Ozgecmis { get; set; }

    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;
}
