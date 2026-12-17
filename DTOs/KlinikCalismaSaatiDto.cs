
namespace VeterinerKlinigi.DTOs;

public class KlinikCalismaSaatiDto
{
    public string Gun { get; set; } = string.Empty;

    public bool AcikMi { get; set; }

    public string? AcilisSaati { get; set; }

    public string? KapanisSaati { get; set; }
}
