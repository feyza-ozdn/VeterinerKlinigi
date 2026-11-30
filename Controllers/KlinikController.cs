using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _context;

    public KlinikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Klinik listeleme
    public async Task<IActionResult> Index()
    {
        var klinikler = await _context.Klinikler
            .AsNoTracking()
            .ToListAsync();

        return View(klinikler);
    }

    // Klinik ekleme formu
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (await _context.Klinikler.AnyAsync())
        {
            TempData["Hata"] =
                "Sistemde zaten bir klinik bulunmaktadır.";

            return RedirectToAction(nameof(Index));
        }

        return View();
    }

    // Klinik kaydetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Adres,Telefon,Email,Aciklama")] Klinik klinik)
    {
        if (await _context.Klinikler.AnyAsync())
        {
            TempData["Hata"] =
                "Sistemde zaten bir klinik bulunmaktadır.";

            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        _context.Klinikler.Add(klinik);

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Klinik başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // Klinik düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await _context.Klinikler
            .FindAsync(id);

        if (klinik == null)
        {
            return NotFound();
        }

        return View(klinik);
    }

    // Klinik bilgilerinin güncellenmesi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Ad,Adres,Telefon,Email,Aciklama")] Klinik model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var klinik = await _context.Klinikler
            .FindAsync(id);

        if (klinik == null)
        {
            return NotFound();
        }

        klinik.Ad = model.Ad;
        klinik.Adres = model.Adres;
        klinik.Telefon = model.Telefon;
        klinik.Email = model.Email;
        klinik.Aciklama = model.Aciklama;

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Klinik bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Klinik silme onay sayfası
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await _context.Klinikler
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (klinik == null)
        {
            return NotFound();
        }

        return View(klinik);
    }

    // Klinik silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await _context.Klinikler
            .FindAsync(id);

        if (klinik == null)
        {
            return NotFound();
        }

        bool hizmetVar = await _context.Hizmetler
            .AnyAsync(x => x.KlinikId == id);

        bool veterinerVar = await _context.Veterinerler
            .AnyAsync(x => x.KlinikId == id);

        bool calismaSaatiVar = await _context.KlinikCalismaSaatleri
            .AnyAsync(x => x.KlinikId == id);

        if (hizmetVar || veterinerVar || calismaSaatiVar)
        {
            TempData["Hata"] =
                "Kliniğe bağlı kayıtlar bulunduğu için klinik silinemez.";

            return RedirectToAction(nameof(Index));
        }

        _context.Klinikler.Remove(klinik);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] =
                "Klinik silinemedi. Bağlı kayıtları kontrol ediniz.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Basarili"] =
            "Klinik başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }
}