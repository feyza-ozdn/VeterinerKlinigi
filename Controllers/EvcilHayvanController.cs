using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye")]
public class EvcilHayvanController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EvcilHayvanController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Üyenin kendi hayvanlarının listelenmesi
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var hayvanlar = await _context.EvcilHayvanlar
            .Where(x => x.SahipId == kullaniciId)
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ToListAsync();

        return View(hayvanlar);
    }

    // Hayvan ekleme formu
    [HttpGet]
    public IActionResult Create()
    {
        return View(new EvcilHayvan
        {
            DogumTarihi = DateTime.Today
        });
    }

    // Yeni hayvan kaydetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Tur,Irk,DogumTarihi,Kilo")]
        EvcilHayvan hayvan)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        hayvan.SahipId = kullaniciId;

        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        ModelState.Remove(nameof(EvcilHayvan.Sahip));

        if (hayvan.DogumTarihi.Date > DateTime.Today ||
            hayvan.DogumTarihi == DateTime.MinValue)
        {
            ModelState.AddModelError(
                nameof(EvcilHayvan.DogumTarihi),
                "Geçerli bir doğum tarihi giriniz.");
        }

        if (!ModelState.IsValid)
        {
            return View(hayvan);
        }

        _context.EvcilHayvanlar.Add(hayvan);

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Evcil hayvan başarıyla kaydedildi.";

        return RedirectToAction(nameof(Index));
    }

    // Hayvan düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.SahipId == kullaniciId);

        if (hayvan == null)
        {
            return NotFound();
        }

        return View(hayvan);
    }

    // Hayvan bilgilerini güncelleme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")]
        EvcilHayvan model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.SahipId == kullaniciId);

        if (hayvan == null)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        ModelState.Remove(nameof(EvcilHayvan.Sahip));

        if (model.DogumTarihi.Date > DateTime.Today ||
            model.DogumTarihi == DateTime.MinValue)
        {
            ModelState.AddModelError(
                nameof(EvcilHayvan.DogumTarihi),
                "Geçerli bir doğum tarihi giriniz.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Evcil hayvan bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Hayvan silme onay ekranı
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.SahipId == kullaniciId);

        if (hayvan == null)
        {
            return NotFound();
        }

        return View(hayvan);
    }

    // Hayvan silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.SahipId == kullaniciId);

        if (hayvan == null)
        {
            return NotFound();
        }

        bool randevuVar = await _context.Randevular
            .AnyAsync(x => x.EvcilHayvanId == id);

        bool asiKaydiVar = await _context.AsiKayitlari
            .AnyAsync(x => x.EvcilHayvanId == id);

        if (randevuVar || asiKaydiVar)
        {
            TempData["Hata"] =
                "Bu hayvana ait randevu veya sağlık kayıtları " +
                "bulunduğu için silme işlemi yapılamaz.";

            return RedirectToAction(nameof(Index));
        }

        _context.EvcilHayvanlar.Remove(hayvan);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] =
                "Hayvan silinemedi. Bağlı kayıtlar bulunmaktadır.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Basarili"] =
            "Evcil hayvan başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }
}