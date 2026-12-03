using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Veteriner")]
public class MuayeneKaydiController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public MuayeneKaydiController(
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

    // Muayene kaydı oluşturulabilecek randevular
    private IQueryable<Randevu> UygunRandevular(
        int veterinerId)
    {
        return _context.Randevular
            .Where(x =>
                x.VeterinerId == veterinerId &&
                x.Durum == RandevuDurumu.Tamamlandi &&
                !_context.MuayeneKayitlari
                    .Any(m => m.RandevuId == x.Id));
    }

    // Randevu seçim listesini hazırla
    private async Task RandevulariDoldur(
        int veterinerId,
        int? seciliId = null)
    {
        var randevular = await UygunRandevular(veterinerId)
            .Include(x => x.EvcilHayvan)
            .Include(x => x.Hizmet)
            .AsNoTracking()
            .OrderByDescending(x => x.BaslangicZamani)
            .ToListAsync();

        var secenekler = randevular.Select(x => new
        {
            x.Id,
            Ad = x.EvcilHayvan.Ad + " - " +
                 x.Hizmet.Ad + " - " +
                 x.BaslangicZamani.ToString("dd.MM.yyyy HH:mm")
        });

        ViewBag.Randevular = new SelectList(
            secenekler, "Id", "Ad", seciliId);
    }

    // Muayene kayıtlarını listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        var kayitlar = await _context.MuayeneKayitlari
            .Include(x => x.Randevu)
                .ThenInclude(x => x.EvcilHayvan)
            .Include(x => x.Randevu)
                .ThenInclude(x => x.Hizmet)
            .Where(x =>
                x.Randevu.VeterinerId == veteriner.Id)
            .AsNoTracking()
            .OrderByDescending(x => x.KayitTarihi)
            .ToListAsync();

        ViewBag.UygunRandevuVar =
            await UygunRandevular(veteriner.Id).AnyAsync();

        return View(kayitlar);
    }

    // Yeni muayene kaydı formu
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        if (!await UygunRandevular(veteriner.Id).AnyAsync())
        {
            TempData["Hata"] =
                "Muayene kaydı oluşturulabilecek randevu bulunmamaktadır.";

            return RedirectToAction(nameof(Index));
        }

        await RandevulariDoldur(veteriner.Id);

        return View(new MuayeneKaydi());
    }

    // Yeni muayene kaydını kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("RandevuId,MuayeneNotu,Teshis,Tedavi,Oneriler")]
        MuayeneKaydi model)
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        ModelState.Remove(nameof(MuayeneKaydi.Randevu));

        bool uygunRandevu =
            await UygunRandevular(veteriner.Id)
                .AnyAsync(x => x.Id == model.RandevuId);

        if (!uygunRandevu)
        {
            ModelState.AddModelError(
                nameof(model.RandevuId),
                "Bu randevu için muayene kaydı oluşturamazsınız.");
        }

        if (!ModelState.IsValid)
        {
            await RandevulariDoldur(
                veteriner.Id, model.RandevuId);

            return View(model);
        }

        model.KayitTarihi = DateTime.UtcNow;

        _context.MuayeneKayitlari.Add(model);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Muayene kaydı oluşturulamadı. " +
                "Randevuya ait mevcut kayıtları kontrol ediniz.");

            await RandevulariDoldur(
                veteriner.Id, model.RandevuId);

            return View(model);
        }

        TempData["Basarili"] =
            "Muayene kaydı başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // Muayene kaydının detaylarını görüntüle
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        var kayit = await _context.MuayeneKayitlari
            .Include(x => x.Randevu)
                .ThenInclude(x => x.EvcilHayvan)
            .Include(x => x.Randevu)
                .ThenInclude(x => x.Hizmet)
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Randevu.VeterinerId == veteriner.Id);

        if (kayit == null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    // Muayene düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await AktifVeterineriGetir();

        if (veteriner == null)
        {
            return Forbid();
        }

        var kayit = await _context.MuayeneKayitlari
            .Include(x => x.Randevu)
                .ThenInclude(x => x.EvcilHayvan)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Randevu.VeterinerId == veteriner.Id &&
                x.Randevu.Durum == RandevuDurumu.Tamamlandi);

        if (kayit == null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    // Muayene kaydını güncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,MuayeneNotu,Teshis,Tedavi,Oneriler")]
        MuayeneKaydi model)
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

        var kayit = await _context.MuayeneKayitlari
            .Include(x => x.Randevu)
                .ThenInclude(x => x.EvcilHayvan)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Randevu.VeterinerId == veteriner.Id &&
                x.Randevu.Durum == RandevuDurumu.Tamamlandi);

        if (kayit == null)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(MuayeneKaydi.Randevu));

        model.RandevuId = kayit.RandevuId;
        model.Randevu = kayit.Randevu;
        model.KayitTarihi = kayit.KayitTarihi;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        kayit.MuayeneNotu = model.MuayeneNotu;
        kayit.Teshis = model.Teshis;
        kayit.Tedavi = model.Tedavi;
        kayit.Oneriler = model.Oneriler;

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Muayene kaydı başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }
}