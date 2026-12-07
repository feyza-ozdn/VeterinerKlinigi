using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[AllowAnonymous]
[Route("api/musaitlik")]
public class MusaitlikApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly MusaitlikService _musaitlik;

    public MusaitlikApiController(
        ApplicationDbContext context,
        MusaitlikService musaitlik)
    {
        _context = context;
        _musaitlik = musaitlik;
    }

    [HttpGet]
    public async Task<IActionResult> GetMusaitVeterinerler(
        int hizmetId,
        DateTime? tarih,
        TimeOnly? saat)
    {
        if (hizmetId <= 0 ||
            !tarih.HasValue ||
            !saat.HasValue)
        {
            return BadRequest(new
            {
                mesaj = "Hizmet, tarih ve saat bilgileri zorunludur."
            });
        }

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == hizmetId &&
                x.AktifMi);

        if (hizmet == null)
        {
            return NotFound(new
            {
                mesaj = "Aktif hizmet bulunamadı."
            });
        }

        if (hizmet.SureDakika < 1 ||
            hizmet.SureDakika > 480 ||
            hizmet.Ucret < 0 ||
            hizmet.Ucret > 1000000)
        {
            return BadRequest(new
            {
                mesaj = "Hizmetin süre veya ücret bilgisi geçersiz."
            });
        }

        var baslangic = tarih.Value.Date
            .Add(saat.Value.ToTimeSpan());

        if (baslangic <= DateTime.Now)
        {
            return BadRequest(new
            {
                mesaj = "Geçmiş tarih ve saat sorgulanamaz."
            });
        }

        if (baslangic >
            DateTime.MaxValue.AddMinutes(-480))
        {
            return BadRequest(new
            {
                mesaj = "Geçersiz tarih."
            });
        }

        var bitis = baslangic
            .AddMinutes(hizmet.SureDakika);

        if (baslangic.Date != bitis.Date)
        {
            return BadRequest(new
            {
                mesaj = "Randevu aynı gün içerisinde bitmelidir."
            });
        }

        bool klinikAcik =
            await _musaitlik.KlinikUygunMu(
                hizmet.KlinikId,
                baslangic,
                bitis);

        var musaitVeterinerler =
            await _musaitlik.MusaitVeterinerleriGetirAsync(
                hizmetId,
                baslangic,
                bitis);

        var veterinerler = musaitVeterinerler
            .Select(v => new
            {
                v.Id,
                v.Ad,
                v.Soyad,
                v.KlinikId,
                KlinikAdi = v.Klinik.Ad
            })
            .ToList();

        return Ok(new
        {
            hizmetId = hizmet.Id,
            hizmetAdi = hizmet.Ad,
            baslangic,
            bitis,
            sureDakika = hizmet.SureDakika,
            ucret = hizmet.Ucret,

            musaitVeterinerSayisi =
                veterinerler.Count,

            veterinerler,

            mesaj = !klinikAcik
                ? "Klinik seçilen zaman aralığında kapalıdır."
                : veterinerler.Count > 0
                    ? "Müsait veterinerler bulundu."
                    : "Seçilen saatte müsait veteriner bulunamadı."
        });
    }
}