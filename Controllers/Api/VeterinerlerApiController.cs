using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[AllowAnonymous]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public VeterinerlerApiController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/veterinerler
    [HttpGet]
    public async Task<IActionResult> GetVeterinerler(
        int? klinikId,
        int? hizmetId,
        int? uzmanlikId,
        string? arama)
    {
        if (klinikId <= 0 ||
            hizmetId <= 0 ||
            uzmanlikId <= 0)
        {
            return BadRequest(new
            {
                mesaj = "Geçersiz filtre değeri."
            });
        }

        var sorgu = _context.Veterinerler
            .AsNoTracking()
            .Where(x => x.AktifMi);

        // Kliniğe göre filtreleme
        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(x =>
                x.KlinikId == klinikId.Value);
        }

        // Hizmete göre filtreleme
        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(x =>
                _context.VeterinerHizmetleri.Any(vh =>
                    vh.VeterinerId == x.Id &&
                    vh.HizmetId == hizmetId.Value &&
                    vh.Hizmet.AktifMi &&
                    vh.Hizmet.KlinikId == x.KlinikId));
        }

        // Uzmanlığa göre filtreleme
        if (uzmanlikId.HasValue)
        {
            sorgu = sorgu.Where(x =>
                _context.VeterinerUzmanliklari.Any(vu =>
                    vu.VeterinerId == x.Id &&
                    vu.UzmanlikId == uzmanlikId.Value));
        }

        // Veteriner adına göre arama
        if (!string.IsNullOrWhiteSpace(arama))
        {
            arama = arama.Trim();

            sorgu = sorgu.Where(x =>
                (x.Ad + " " + x.Soyad).Contains(arama));
        }

        var veterinerler = await sorgu
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.Soyad)
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Soyad,
                x.Ozgecmis,
                x.KlinikId,
                KlinikAdi = x.Klinik.Ad
            })
            .ToListAsync();

        return Ok(veterinerler);
    }

    // GET: api/veterinerler/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetVeteriner(int id)
    {
        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .Where(x => x.Id == id && x.AktifMi)
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Soyad,
                x.Ozgecmis,
                x.KlinikId,
                KlinikAdi = x.Klinik.Ad
            })
            .FirstOrDefaultAsync();

        if (veteriner == null)
        {
            return NotFound(new
            {
                mesaj = "Aktif veteriner bulunamadı."
            });
        }

        var uzmanliklar =
            await _context.VeterinerUzmanliklari
                .AsNoTracking()
                .Where(x => x.VeterinerId == id)
                .OrderBy(x => x.Uzmanlik.Ad)
                .Select(x => new
                {
                    x.Uzmanlik.Id,
                    x.Uzmanlik.Ad
                })
                .ToListAsync();

        var hizmetler =
            await _context.VeterinerHizmetleri
                .AsNoTracking()
                .Where(x =>
                    x.VeterinerId == id &&
                    x.Hizmet.AktifMi &&
                    x.Hizmet.KlinikId == veteriner.KlinikId)
                .OrderBy(x => x.Hizmet.Ad)
                .Select(x => new
                {
                    x.Hizmet.Id,
                    x.Hizmet.Ad,
                    x.Hizmet.SureDakika,
                    x.Hizmet.Ucret
                })
                .ToListAsync();

        return Ok(new
        {
            veteriner,
            uzmanliklar,
            hizmetler
        });
    }
}