using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye")]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly MusaitlikService _musaitlik;
    private readonly RandevuService _randevuService;

    public RandevuController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        MusaitlikService musaitlik,
        RandevuService randevuService)
    {
        _context = context;
        _userManager = userManager;
        _musaitlik = musaitlik;
        _randevuService = randevuService;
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
        return _musaitlik.UygunVeterinerler(hizmetId);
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
            hayvanlar,
            "Id",
            "Ad",
            model.EvcilHayvanId);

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
            veterinerler,
            "Id",
            "Ad",
            model.VeterinerId);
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

    // Yeni randevuyu ortak servis üzerinden kaydet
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

        if (!model.Tarih.HasValue || !model.Saat.HasValue)
        {
            ModelState.AddModelError(
                string.Empty,
                "Tarih ve saat bilgileri zorunludur.");

            await ListeleriDoldur(kullaniciId, model);

            return View(model);
        }

        var sonuc = await _randevuService.RandevuOlusturAsync(
            kullaniciId,
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerId,
            model.Tarih.Value,
            model.Saat.Value,
            model.Not);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(
                sonuc.HataAlani,
                sonuc.Mesaj);

            await ListeleriDoldur(kullaniciId, model);

            return View(model);
        }

        TempData["Basarili"] = sonuc.Mesaj;

        return RedirectToAction(nameof(Index));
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