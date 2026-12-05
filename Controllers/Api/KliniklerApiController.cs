using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[AllowAnonymous]
[Route("api/klinikler")]
public class KliniklerApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public KliniklerApiController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/klinikler
    [HttpGet]
    public async Task<IActionResult> GetKlinikler()
    {
        var klinikler = await _context.Klinikler
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Adres,
                x.Telefon,
                x.Email,
                x.Aciklama
            })
            .ToListAsync();

        return Ok(klinikler);
    }

    // GET: api/klinikler/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetKlinik(int id)
    {
        var klinik = await _context.Klinikler
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Adres,
                x.Telefon,
                x.Email,
                x.Aciklama
            })
            .FirstOrDefaultAsync();

        if (klinik == null)
        {
            return NotFound(new
            {
                mesaj = "Klinik bulunamadı."
            });
        }

        return Ok(klinik);
    }

    // GET: api/klinikler/1/calisma-saatleri
    [HttpGet("{id:int}/calisma-saatleri")]
    public async Task<IActionResult> GetCalismaSaatleri(int id)
    {
        bool klinikVar = await _context.Klinikler
            .AnyAsync(x => x.Id == id);

        if (!klinikVar)
        {
            return NotFound(new
            {
                mesaj = "Klinik bulunamadı."
            });
        }

        var saatler = await _context.KlinikCalismaSaatleri
            .AsNoTracking()
            .Where(x => x.KlinikId == id)
            .OrderBy(x => ((int)x.Gun + 6) % 7)
            .Select(x => new
            {
                x.Gun,
                x.AcikMi,
                x.AcilisSaati,
                x.KapanisSaati
            })
            .ToListAsync();

        string[] gunler =
        {
            "Pazar",
            "Pazartesi",
            "Salı",
            "Çarşamba",
            "Perşembe",
            "Cuma",
            "Cumartesi"
        };

        var sonuc = saatler.Select(x => new
        {
            gun = gunler[(int)x.Gun],
            acikMi = x.AcikMi,
            acilisSaati = x.AcikMi
                ? x.AcilisSaati.ToString("HH:mm")
                : null,
            kapanisSaati = x.AcikMi
                ? x.KapanisSaati.ToString("HH:mm")
                : null
        });

        return Ok(sonuc);
    }
}