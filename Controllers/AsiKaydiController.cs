using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Veteriner")]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AsiKaydiController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Giriş yapan aktif veterineri bul
    private async Task<Veteriner?> AktifVeterineriGetir()
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return null;
        }

        return await _context.Veterinerler
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.KullaniciId == kullaniciId &&
                x.AktifMi);
    }

    // Veterinerin muayene ettiği hayvanları belirle
    private IQueryable<int> YetkiliHayvanIds(int veterinerId)
    {
        return _context.Randevular
            .Where(x =>
                x.VeterinerId == veterinerId &&
                x.Durum == RandevuDurumu.Tamamlandi)
            .Select(x => x.EvcilHayvanId)
            .Distinct();
    }

    // Hayvan seçim listesini hazırla
    private async Task HayvanlariDoldur(
        int veterinerId,
        int? seciliId = null)
    {
        var yetkiliIds = YetkiliHayvanIds(veterinerId);

        var hayvanlar = await _context.EvcilHayvanlar
            .Where(x => yetkiliIds.Contains(x.Id))
            .OrderBy(x => x.Ad)
            .Select(x => new
            {
                x.Id,
                Ad = x.Ad + " - " + x.Tur +
                     " (" + x.Sahip.Email + ")"
            })
            .ToListAsync();

        ViewBag.Hayvanlar = new SelectList(
            hayvanlar, "Id", "Ad", seciliId);
    }

    // Aşı kayıtlarını listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        var yetkiliIds = YetkiliHayvanIds(veteriner.Id);

        var kayitlar = await _context.AsiKayitlari
            .Include(x => x.EvcilHayvan)
            .Where(x =>
                yetkiliIds.Contains(x.EvcilHayvanId))
            .AsNoTracking()
            .OrderByDescending(x => x.AsiTarihi)
            .ToListAsync();

        ViewBag.HastaVar = await yetkiliIds.AnyAsync();

        return View(kayitlar);
    }

    // Aşı ekleme formu
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        if (!await YetkiliHayvanIds(veteriner.Id).AnyAsync())
        {
            TempData["Hata"] =
                "Henüz tamamlanmış randevunuza ait hasta bulunmamaktadır.";

            return RedirectToAction(nameof(Index));
        }

        await HayvanlariDoldur(veteriner.Id);

        return View(new AsiKaydi
        {
            AsiTarihi = DateTime.Today
        });
    }

    // Aşı tarihlerini doğrula
    private void TarihleriDogrula(AsiKaydi model)
    {
        if (model.AsiTarihi == DateTime.MinValue ||
            model.AsiTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.AsiTarihi),
                "Geçerli bir aşı tarihi giriniz.");
        }

        if (model.SonrakiDozTarihi.HasValue &&
            model.SonrakiDozTarihi.Value.Date <=
                model.AsiTarihi.Date)
        {
            ModelState.AddModelError(
                nameof(model.SonrakiDozTarihi),
                "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.");
        }
    }

    // Yeni aşı kaydını kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,AsiTarihi,SonrakiDozTarihi,Aciklama")]
        AsiKaydi model)
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        ModelState.Remove(nameof(AsiKaydi.EvcilHayvan));

        bool yetkili = await YetkiliHayvanIds(veteriner.Id)
            .AnyAsync(x => x == model.EvcilHayvanId);

        if (!yetkili)
        {
            ModelState.AddModelError(
                nameof(model.EvcilHayvanId),
                "Bu hasta için işlem yapma yetkiniz bulunmamaktadır.");
        }

        TarihleriDogrula(model);

        if (!ModelState.IsValid)
        {
            await HayvanlariDoldur(
                veteriner.Id, model.EvcilHayvanId);

            return View(model);
        }

        _context.AsiKayitlari.Add(model);

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Aşı kaydı başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // Aşı düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        var yetkiliIds = YetkiliHayvanIds(veteriner.Id);

        var kayit = await _context.AsiKayitlari
            .Include(x => x.EvcilHayvan)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                yetkiliIds.Contains(x.EvcilHayvanId));

        if (kayit == null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    // Aşı kaydını güncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,AsiAdi,AsiTarihi,SonrakiDozTarihi,Aciklama")]
        AsiKaydi model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        var yetkiliIds = YetkiliHayvanIds(veteriner.Id);

        var kayit = await _context.AsiKayitlari
            .Include(x => x.EvcilHayvan)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                yetkiliIds.Contains(x.EvcilHayvanId));

        if (kayit == null)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(AsiKaydi.EvcilHayvan));

        model.EvcilHayvanId = kayit.EvcilHayvanId;
        model.EvcilHayvan = kayit.EvcilHayvan;

        TarihleriDogrula(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        kayit.AsiAdi = model.AsiAdi;
        kayit.AsiTarihi = model.AsiTarihi;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
        kayit.Aciklama = model.Aciklama;

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Aşı kaydı başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }
}