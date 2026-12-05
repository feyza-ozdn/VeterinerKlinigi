using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[AllowAnonymous]
[Route("api/musaitlik")]
public class MusaitlikApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public MusaitlikApiController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/musaitlik?hizmetId=1&tarih=2026-12-07&saat=10:00
    [HttpGet]
    public async Task<IActionResult> GetMusaitVeterinerler(
        int hizmetId,
        DateTime? tarih,
        TimeOnly? saat)
    {
        // Parametre kontrolü
        if (hizmetId <= 0 ||
            !tarih.HasValue ||
            !saat.HasValue)
        {
            return BadRequest(new
            {
                mesaj = "Hizmet, tarih ve saat bilgileri zorunludur."
            });
        }

        // Aktif hizmet kontrolü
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
            hizmet.SureDakika > 480)
        {
            return BadRequest(new
            {
                mesaj = "Hizmet süresi geçersiz."
            });
        }

        var baslangic = tarih.Value.Date
            .Add(saat.Value.ToTimeSpan());

        // Geçmiş tarih kontrolü
        if (baslangic <= DateTime.Now)
        {
            return BadRequest(new
            {
                mesaj = "Geçmiş tarih ve saat sorgulanamaz."
            });
        }

        if (baslangic > DateTime.MaxValue.AddMinutes(-480))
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

        var gun = baslangic.DayOfWeek;

        var baslangicSaati =
            TimeOnly.FromDateTime(baslangic);

        var bitisSaati =
            TimeOnly.FromDateTime(bitis);

        // Klinik çalışma saatleri kontrolü
        bool klinikAcik =
            await _context.KlinikCalismaSaatleri
                .AnyAsync(x =>
                    x.KlinikId == hizmet.KlinikId &&
                    x.Gun == gun &&
                    x.AcikMi &&
                    x.AcilisSaati <= baslangicSaati &&
                    x.KapanisSaati >= bitisSaati);

        if (!klinikAcik)
        {
            return Ok(new
            {
                hizmetId = hizmet.Id,
                hizmetAdi = hizmet.Ad,
                baslangic,
                bitis,
                sureDakika = hizmet.SureDakika,
                ucret = hizmet.Ucret,
                musaitVeterinerSayisi = 0,
                veterinerler = Array.Empty<object>(),
                mesaj = "Klinik seçilen zaman aralığında kapalıdır."
            });
        }

        // Hizmeti verebilen ve müsait olan veterinerler
        var veterinerler = await _context.Veterinerler
            .AsNoTracking()

            // Aktif veteriner ve klinik kontrolü
            .Where(v =>
                v.AktifMi &&
                v.KlinikId == hizmet.KlinikId)

            // Hizmet yetkinliği kontrolü
            .Where(v =>
                _context.VeterinerHizmetleri.Any(vh =>
                    vh.VeterinerId == v.Id &&
                    vh.HizmetId == hizmetId))

            // Veteriner çalışma saatleri kontrolü
            .Where(v =>
                _context.VeterinerMusaitlikleri.Any(vm =>
                    vm.VeterinerId == v.Id &&
                    vm.Gun == gun &&
                    vm.AktifMi &&
                    vm.BaslangicSaati <= baslangicSaati &&
                    vm.BitisSaati >= bitisSaati))

            // Randevu çakışması kontrolü
            .Where(v =>
                !_context.Randevular.Any(r =>
                    r.VeterinerId == v.Id &&
                    (r.Durum == RandevuDurumu.Bekliyor ||
                     r.Durum == RandevuDurumu.Onaylandi ||
                     r.Durum == RandevuDurumu.Tamamlandi) &&
                    r.BaslangicZamani < bitis &&
                    r.BitisZamani > baslangic))

            .OrderBy(v => v.Ad)
            .ThenBy(v => v.Soyad)

            .Select(v => new
            {
                v.Id,
                v.Ad,
                v.Soyad,
                v.KlinikId,
                KlinikAdi = v.Klinik.Ad
            })

            .ToListAsync();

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

            mesaj = veterinerler.Count > 0
                ? "Müsait veterinerler bulundu."
                : "Seçilen saatte müsait veteriner bulunamadı."
        });
    }
}