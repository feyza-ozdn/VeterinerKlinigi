using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye")]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public RandevuController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Üyenin kendi randevularını listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var randevular = await _context.Randevular
            .Include(x => x.EvcilHayvan)
            .Include(x => x.Veteriner)
            .Include(x => x.Hizmet)
            .Where(x => x.EvcilHayvan.SahipId == kullaniciId)
            .AsNoTracking()
            .OrderByDescending(x => x.BaslangicZamani)
            .ToListAsync();

        return View(randevular);
    }

    // Seçilen hizmeti verebilen aktif veterinerler
    private IQueryable<Veteriner> UygunVeterinerler(int hizmetId)
    {
        return _context.VeterinerHizmetleri
            .Where(x =>
                x.HizmetId == hizmetId &&
                x.Hizmet.AktifMi &&
                x.Veteriner.AktifMi &&
                x.Veteriner.KlinikId == x.Hizmet.KlinikId)
            .Select(x => x.Veteriner)
            .Distinct();
    }

    // Randevu formundaki seçim listelerini doldur
    private async Task ListeleriDoldur(
        string kullaniciId,
        RandevuOlusturViewModel model)
    {
        var hayvanlar = await _context.EvcilHayvanlar
            .Where(x => x.SahipId == kullaniciId)
            .OrderBy(x => x.Ad)
            .Select(x => new
            {
                x.Id,
                Ad = x.Ad + " - " + x.Tur
            })
            .ToListAsync();

        ViewBag.Hayvanlar = new SelectList(
            hayvanlar, "Id", "Ad", model.EvcilHayvanId);

        var hizmetler = await _context.Hizmetler
            .Where(x => x.AktifMi)
            .OrderBy(x => x.Ad)
            .ToListAsync();

        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(x => new
            {
                x.Id,
                Ad = $"{x.Ad} - {x.SureDakika} dk - {x.Ucret:N2} TL"
            }),
            "Id",
            "Ad",
            model.HizmetId);

        var veterinerler = await UygunVeterinerler(model.HizmetId)
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.Soyad)
            .Select(x => new
            {
                x.Id,
                Ad = x.Ad + " " + x.Soyad
            })
            .ToListAsync();

        ViewBag.Veterinerler = new SelectList(
            veterinerler, "Id", "Ad", model.VeterinerId);
    }

    // Hizmet seçildiğinde uygun veterinerleri JSON olarak getir
    [HttpGet]
    public async Task<IActionResult> VeterinerleriGetir(int hizmetId)
    {
        var veterinerler = await UygunVeterinerler(hizmetId)
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.Soyad)
            .Select(x => new
            {
                id = x.Id,
                ad = x.Ad + " " + x.Soyad
            })
            .ToListAsync();

        return Json(veterinerler);
    }

    // Hizmet süresi ve ücretini getir
    [HttpGet]
    public async Task<IActionResult> HizmetBilgisiGetir(int hizmetId)
    {
        var hizmet = await _context.Hizmetler
            .Where(x => x.Id == hizmetId && x.AktifMi)
            .Select(x => new
            {
                sure = x.SureDakika,
                ucret = x.Ucret
            })
            .FirstOrDefaultAsync();

        if (hizmet == null)
        {
            return NotFound();
        }

        return Json(hizmet);
    }

    // Yeni randevu oluşturma ekranı
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        bool hayvanVar = await _context.EvcilHayvanlar
            .AnyAsync(x => x.SahipId == kullaniciId);

        if (!hayvanVar)
        {
            TempData["Hata"] =
                "Randevu alabilmek için önce evcil hayvan eklemelisiniz.";

            return RedirectToAction(nameof(Index));
        }

        var model = new RandevuOlusturViewModel
        {
            Tarih = DateTime.Today.AddDays(1)
        };

        await ListeleriDoldur(kullaniciId, model);

        return View(model);
    }

    // Yeni randevuyu kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        RandevuOlusturViewModel model)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(kullaniciId, model);
            return View(model);
        }

        try
        {
            // Kontroller ve kayıt aynı transaction içinde yapılır
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // 1. Hayvan sahipliği kontrolü
            bool hayvanYetkili = await _context.EvcilHayvanlar
                .AnyAsync(x =>
                    x.Id == model.EvcilHayvanId &&
                    x.SahipId == kullaniciId);

            if (!hayvanYetkili)
            {
                ModelState.AddModelError(
                    nameof(model.EvcilHayvanId),
                    "Seçilen evcil hayvan size ait değildir.");
            }

            // 2. Hizmet kontrolü
            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(x =>
                    x.Id == model.HizmetId &&
                    x.AktifMi);

            if (hizmet == null)
            {
                ModelState.AddModelError(
                    nameof(model.HizmetId),
                    "Seçilen hizmet geçerli veya aktif değildir.");
            }

            // 3. Veteriner ve hizmet yetkinliği kontrolü
            var veteriner = await UygunVeterinerler(model.HizmetId)
                .FirstOrDefaultAsync(x =>
                    x.Id == model.VeterinerId);

            if (veteriner == null)
            {
                ModelState.AddModelError(
                    nameof(model.VeterinerId),
                    "Seçilen veteriner bu hizmet için uygun değildir.");
            }

            if (!ModelState.IsValid ||
                hizmet == null ||
                veteriner == null)
            {
                await transaction.RollbackAsync();
                await ListeleriDoldur(kullaniciId, model);
                return View(model);
            }

            // 4. Tarih ve saat hesaplama
            DateTime baslangic = model.Tarih!.Value.Date
                .Add(model.Saat!.Value.ToTimeSpan());

            if (baslangic <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(model.Tarih),
                    "Geçmiş bir tarih veya saate randevu alınamaz.");
            }

            if (hizmet.SureDakika < 1 ||
                hizmet.SureDakika > 480 ||
                hizmet.Ucret < 0 ||
                hizmet.Ucret > 1000000)
            {
                ModelState.AddModelError(
                    nameof(model.HizmetId),
                    "Hizmetin süre veya ücret bilgisi geçersizdir.");

                await transaction.RollbackAsync();
                await ListeleriDoldur(kullaniciId, model);
                return View(model);
            }

            if (baslangic > DateTime.MaxValue.AddMinutes(-480))
            {
                ModelState.AddModelError(
                    nameof(model.Tarih),
                    "Geçerli bir randevu tarihi seçiniz.");

                await transaction.RollbackAsync();
                await ListeleriDoldur(kullaniciId, model);
                return View(model);
            }

            DateTime bitis =
                baslangic.AddMinutes(hizmet.SureDakika);

            if (baslangic.Date != bitis.Date)
            {
                ModelState.AddModelError(
                    nameof(model.Saat),
                    "Randevu aynı gün içerisinde tamamlanmalıdır.");
            }

            var gun = baslangic.DayOfWeek;

            var baslangicSaati =
                TimeOnly.FromDateTime(baslangic);

            var bitisSaati =
                TimeOnly.FromDateTime(bitis);

            // 5. Klinik çalışma saatleri kontrolü
            bool klinikUygun = await _context.KlinikCalismaSaatleri
                .AnyAsync(x =>
                    x.KlinikId == hizmet.KlinikId &&
                    x.Gun == gun &&
                    x.AcikMi &&
                    x.AcilisSaati <= baslangicSaati &&
                    x.KapanisSaati >= bitisSaati);

            if (!klinikUygun)
            {
                ModelState.AddModelError(
                    nameof(model.Saat),
                    "Seçilen randevu klinik çalışma saatlerine uygun değildir.");
            }

            // 6. Veteriner müsaitlik kontrolü
            bool veterinerMusait =
                await _context.VeterinerMusaitlikleri
                    .AnyAsync(x =>
                        x.VeterinerId == veteriner.Id &&
                        x.Gun == gun &&
                        x.AktifMi &&
                        x.BaslangicSaati <= baslangicSaati &&
                        x.BitisSaati >= bitisSaati);

            if (!veterinerMusait)
            {
                ModelState.AddModelError(
                    nameof(model.Saat),
                    "Veteriner seçilen saat aralığında müsait değildir.");
            }

            // 7. Veteriner randevu çakışması kontrolü
            bool veterinerCakismasi = await _context.Randevular
                .AnyAsync(x =>
                    x.VeterinerId == veteriner.Id &&
                    (x.Durum == RandevuDurumu.Bekliyor ||
                     x.Durum == RandevuDurumu.Onaylandi ||
                     x.Durum == RandevuDurumu.Tamamlandi) &&
                    x.BaslangicZamani < bitis &&
                    x.BitisZamani > baslangic);

            if (veterinerCakismasi)
            {
                ModelState.AddModelError(
                    nameof(model.Saat),
                    "Veterinerin bu saat aralığında başka bir randevusu vardır.");
            }

            // 8. Evcil hayvan randevu çakışması kontrolü
            bool hayvanCakismasi = await _context.Randevular
                .AnyAsync(x =>
                    x.EvcilHayvanId == model.EvcilHayvanId &&
                    (x.Durum == RandevuDurumu.Bekliyor ||
                     x.Durum == RandevuDurumu.Onaylandi ||
                     x.Durum == RandevuDurumu.Tamamlandi) &&
                    x.BaslangicZamani < bitis &&
                    x.BitisZamani > baslangic);

            if (hayvanCakismasi)
            {
                ModelState.AddModelError(
                    nameof(model.Saat),
                    "Evcil hayvanınızın bu saat aralığında başka bir randevusu vardır.");
            }

            if (!ModelState.IsValid)
            {
                await transaction.RollbackAsync();
                await ListeleriDoldur(kullaniciId, model);
                return View(model);
            }

            // 9. Randevuyu oluştur
            var randevu = new Randevu
            {
                EvcilHayvanId = model.EvcilHayvanId,
                HizmetId = hizmet.Id,
                VeterinerId = veteriner.Id,

                BaslangicZamani = baslangic,
                BitisZamani = bitis,

                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,

                Durum = RandevuDurumu.Bekliyor,
                Not = model.Not,
                OlusturulmaTarihi = DateTime.UtcNow
            };

            _context.Randevular.Add(randevu);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Basarili"] =
                "Randevunuz başarıyla oluşturuldu. Yönetici onayı bekleniyor.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            Console.Error.WriteLine(ex);

            ModelState.AddModelError(
                string.Empty,
                "Randevu kaydedilemedi. Lütfen tekrar deneyiniz.");
        }
        catch (SqliteException ex)
            when (ex.SqliteErrorCode == 5 ||
                  ex.SqliteErrorCode == 6)
        {
            ModelState.AddModelError(
                string.Empty,
                "Sistem şu anda başka bir işlem gerçekleştiriyor. Lütfen tekrar deneyiniz.");
        }

        await ListeleriDoldur(kullaniciId, model);

        return View(model);
    }
    // Üyenin kendi randevusunu iptal etmesi
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> IptalEt(int id)
{
    var kullaniciId = _userManager.GetUserId(User);

    if (kullaniciId == null)
    {
        return Challenge();
    }

    var simdi = DateTime.Now;

    var randevu = await _context.Randevular
        .AsNoTracking()
        .FirstOrDefaultAsync(x =>
            x.Id == id &&
            x.EvcilHayvan.SahipId == kullaniciId);

    if (randevu == null)
    {
        return NotFound();
    }

    if (randevu.Durum != RandevuDurumu.Bekliyor &&
        randevu.Durum != RandevuDurumu.Onaylandi)
    {
        TempData["Hata"] =
            "Bu randevu iptal edilemez.";

        return RedirectToAction(nameof(Index));
    }

    if (randevu.BaslangicZamani <= simdi)
    {
        TempData["Hata"] =
            "Başlangıç zamanı geçmiş randevular iptal edilemez.";

        return RedirectToAction(nameof(Index));
    }

    int etkilenen = await _context.Randevular
        .Where(x =>
            x.Id == id &&
            x.EvcilHayvan.SahipId == kullaniciId &&
            x.BaslangicZamani > simdi &&
            (x.Durum == RandevuDurumu.Bekliyor ||
             x.Durum == RandevuDurumu.Onaylandi))
        .ExecuteUpdateAsync(setters =>
            setters.SetProperty(
                x => x.Durum,
                RandevuDurumu.IptalEdildi));

    if (etkilenen == 0)
    {
        TempData["Hata"] =
            "Randevunun durumu değiştiği için iptal edilemedi.";

        return RedirectToAction(nameof(Index));
    }

    TempData["Basarili"] =
        "Randevunuz başarıyla iptal edildi.";

    return RedirectToAction(nameof(Index));
}
}