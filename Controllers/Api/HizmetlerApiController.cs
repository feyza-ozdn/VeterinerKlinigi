using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[AllowAnonymous]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public HizmetlerApiController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/hizmetler
    [HttpGet]
    public async Task<IActionResult> GetHizmetler(
        int? klinikId,
        string? arama,
        decimal? minUcret,
        decimal? maxUcret,
        int? maxSure)
    {
        if (minUcret < 0 ||
            maxUcret < 0 ||
            maxSure <= 0 ||
            (minUcret.HasValue &&
             maxUcret.HasValue &&
             minUcret > maxUcret))
        {
            return BadRequest(new
            {
                mesaj = "Geçersiz filtre değerleri."
            });
        }

        var sorgu = _context.Hizmetler
            .AsNoTracking()
            .Where(x => x.AktifMi);

        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(x =>
                x.KlinikId == klinikId.Value);
        }

        if (!string.IsNullOrWhiteSpace(arama))
        {
            arama = arama.Trim();

            sorgu = sorgu.Where(x =>
                x.Ad.Contains(arama) ||
                (x.Aciklama != null &&
                 x.Aciklama.Contains(arama)));
        }

        if (maxSure.HasValue)
        {
            sorgu = sorgu.Where(x =>
                x.SureDakika <= maxSure.Value);
        }

        var hizmetler = await sorgu
            .OrderBy(x => x.Ad)
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Aciklama,
                x.SureDakika,
                x.Ucret,
                x.KlinikId,
                KlinikAdi = x.Klinik.Ad
            })
            .ToListAsync();

        // SQLite decimal karşılaştırmaları için
        // ücret filtrelerini bellekte uygula.
        var sonuc = hizmetler.Where(x =>
            (!minUcret.HasValue ||
             x.Ucret >= minUcret.Value) &&
            (!maxUcret.HasValue ||
             x.Ucret <= maxUcret.Value))
            .ToList();

        return Ok(sonuc);
    }

    // GET: api/hizmetler/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetHizmet(int id)
    {
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .Where(x => x.Id == id && x.AktifMi)
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Aciklama,
                x.SureDakika,
                x.Ucret,
                x.KlinikId,
                KlinikAdi = x.Klinik.Ad
            })
            .FirstOrDefaultAsync();

        if (hizmet == null)
        {
            return NotFound(new
            {
                mesaj = "Aktif hizmet bulunamadı."
            });
        }

        return Ok(hizmet);
    }
}