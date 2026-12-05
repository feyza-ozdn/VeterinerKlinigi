using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class RaporlamaController : Controller
{
    private readonly ApplicationDbContext _context;

    public RaporlamaController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        DateTime? baslangicTarihi,
        DateTime? bitisTarihi)
    {
        if (!ModelState.IsValid)
        {
            TempData["Hata"] =
                "Geçerli bir tarih giriniz.";

            return RedirectToAction(nameof(Index));
        }

        if (baslangicTarihi.HasValue &&
            bitisTarihi.HasValue &&
            baslangicTarihi.Value.Date >
            bitisTarihi.Value.Date)
        {
            TempData["Hata"] =
                "Başlangıç tarihi bitiş tarihinden sonra olamaz.";

            return RedirectToAction(nameof(Index));
        }

        if (bitisTarihi.HasValue &&
            bitisTarihi.Value.Date == DateTime.MaxValue.Date)
        {
            TempData["Hata"] =
                "Geçersiz bitiş tarihi.";

            return RedirectToAction(nameof(Index));
        }

        // Tarih aralığına göre randevu sorgusu
        var sorgu = _context.Randevular
            .AsNoTracking();

        if (baslangicTarihi.HasValue)
        {
            var baslangic =
                baslangicTarihi.Value.Date;

            sorgu = sorgu.Where(x =>
                x.BaslangicZamani >= baslangic);
        }

        if (bitisTarihi.HasValue)
        {
            var bitis =
                bitisTarihi.Value.Date.AddDays(1);

            sorgu = sorgu.Where(x =>
                x.BaslangicZamani < bitis);
        }

        // Rapor için gerekli alanları getir
        var randevular = await sorgu
            .Select(x => new
            {
                x.Id,
                x.VeterinerId,
                x.HizmetId,
                x.Durum,
                x.Ucret
            })
            .ToListAsync();

        var veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Soyad
            })
            .ToListAsync();

        var hizmetler = await _context.Hizmetler
            .AsNoTracking()
            .Select(x => new
            {
                x.Id,
                x.Ad
            })
            .ToListAsync();

        // Tamamlanan randevuları belirle
        var tamamlananlar = randevular
            .Where(x =>
                x.Durum == RandevuDurumu.Tamamlandi)
            .ToList();

        // Kullanıcı rollerini say
        int toplamUye = await (
            from ur in _context.UserRoles
            join rol in _context.Roles
                on ur.RoleId equals rol.Id
            where rol.NormalizedName == "UYE"
            select ur.UserId
        )
        .Distinct()
        .CountAsync();

        // Genel istatistikler
        var model = new RaporlamaViewModel
        {
            BaslangicTarihi = baslangicTarihi,
            BitisTarihi = bitisTarihi,

            ToplamKullanici =
                await _context.Users.CountAsync(),

            ToplamUye = toplamUye,

            ToplamKlinik =
                await _context.Klinikler.CountAsync(),

            ToplamEvcilHayvan =
                await _context.EvcilHayvanlar.CountAsync(),

            AktifVeteriner =
                await _context.Veterinerler
                    .CountAsync(x => x.AktifMi),

            AktifHizmet =
                await _context.Hizmetler
                    .CountAsync(x => x.AktifMi),

            ToplamAsiKaydi =
                await _context.AsiKayitlari.CountAsync(),

            ToplamMuayeneKaydi =
                await _context.MuayeneKayitlari.CountAsync(),

            ToplamRandevu = randevular.Count,

            BekleyenRandevu = randevular.Count(x =>
                x.Durum == RandevuDurumu.Bekliyor),

            OnaylananRandevu = randevular.Count(x =>
                x.Durum == RandevuDurumu.Onaylandi),

            ReddedilenRandevu = randevular.Count(x =>
                x.Durum == RandevuDurumu.Reddedildi),

            TamamlananRandevu = tamamlananlar.Count,

            IptalEdilenRandevu = randevular.Count(x =>
                x.Durum == RandevuDurumu.IptalEdildi),

            ToplamGelir = tamamlananlar
                .Sum(x => x.Ucret),

            TamamlanmaOrani = randevular.Count == 0
                ? 0
                : Math.Round(
                    tamamlananlar.Count * 100.0 /
                    randevular.Count, 2)
        };

        // Veterinerlere göre randevuları grupla
        var veterinerGruplari = randevular
            .GroupBy(x => x.VeterinerId)
            .ToDictionary(
                x => x.Key,
                x => x.ToList());

        foreach (var veteriner in veterinerler)
        {
            var kayitlar = veterinerGruplari
                .GetValueOrDefault(veteriner.Id)
                ?? new();

            model.VeterinerRaporlari.Add(
                new VeterinerRaporSatiri
                {
                    VeterinerAdi =
                        veteriner.Ad + " " + veteriner.Soyad,

                    ToplamRandevu = kayitlar.Count,

                    TamamlananRandevu =
                        kayitlar.Count(x =>
                            x.Durum ==
                            RandevuDurumu.Tamamlandi),

                    IptalEdilenRandevu =
                        kayitlar.Count(x =>
                            x.Durum ==
                            RandevuDurumu.IptalEdildi),

                    ReddedilenRandevu =
                        kayitlar.Count(x =>
                            x.Durum ==
                            RandevuDurumu.Reddedildi),

                    Gelir = kayitlar
                        .Where(x =>
                            x.Durum ==
                            RandevuDurumu.Tamamlandi)
                        .Sum(x => x.Ucret)
                });
        }

        model.VeterinerRaporlari =
            model.VeterinerRaporlari
                .OrderByDescending(x => x.TamamlananRandevu)
                .ThenByDescending(x => x.ToplamRandevu)
                .ThenBy(x => x.VeterinerAdi)
                .ToList();

        // Hizmetlere göre randevuları grupla
        var hizmetGruplari = randevular
            .GroupBy(x => x.HizmetId)
            .ToDictionary(
                x => x.Key,
                x => x.ToList());

        foreach (var hizmet in hizmetler)
        {
            var kayitlar = hizmetGruplari
                .GetValueOrDefault(hizmet.Id)
                ?? new();

            model.HizmetRaporlari.Add(
                new HizmetRaporSatiri
                {
                    HizmetAdi = hizmet.Ad,

                    ToplamRandevu = kayitlar.Count,

                    TamamlananRandevu =
                        kayitlar.Count(x =>
                            x.Durum ==
                            RandevuDurumu.Tamamlandi),

                    Gelir = kayitlar
                        .Where(x =>
                            x.Durum ==
                            RandevuDurumu.Tamamlandi)
                        .Sum(x => x.Ucret)
                });
        }

        model.HizmetRaporlari =
            model.HizmetRaporlari
                .OrderByDescending(x => x.ToplamRandevu)
                .ThenBy(x => x.HizmetAdi)
                .ToList();

        return View(model);
    }
}