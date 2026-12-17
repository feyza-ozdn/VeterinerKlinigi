
namespace VeterinerKlinigi.DTOs;

public class VeterinerDetayDto
{
    public VeterinerDto Veteriner { get; set; } = new();

    public List<VeterinerUzmanlikDto> Uzmanliklar { get; set; } = new();

    public List<VeterinerHizmetDto> Hizmetler { get; set; } = new();
}
