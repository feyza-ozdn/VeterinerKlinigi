using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Hizmetlerin listelenmesi
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .Include(x => x.Klinik)
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    // Hizmet ekleme formu
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync();

        if (klinik == null)
        {
            return RedirectToAction("Index", "Klinik");
        }

        return View(new Hizmet
        {
            KlinikId = klinik.Id,
            AktifMi = true,
            SureDakika = 30
        });
    }

    // Yeni hizmeti kaydetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Aciklama,SureDakika,Ucret,AktifMi")]
        Hizmet hizmet)
    {
        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync();

        if (klinik == null)
        {
            return RedirectToAction("Index", "Klinik");
        }

        hizmet.KlinikId = klinik.Id;
        hizmet.Klinik = klinik;

        ModelState.Remove(nameof(Hizmet.Klinik));

        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        bool mevcut = await _context.Hizmetler
            .AnyAsync(x => x.KlinikId == klinik.Id &&
                           x.Ad == hizmet.Ad);

        if (mevcut)
        {
            ModelState.AddModelError(
                "Ad", "Bu isimde bir hizmet zaten bulunmaktadır.");

            return View(hizmet);
        }

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Hizmet başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // Hizmet düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _context.Hizmetler
            .FindAsync(id);

        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // Hizmet güncelleme işlemi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Ad,Aciklama,SureDakika,Ucret,AktifMi")]
        Hizmet model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var hizmet = await _context.Hizmetler
            .FindAsync(id);

        if (hizmet == null)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Hizmet.Klinik));

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool mevcut = await _context.Hizmetler
            .AnyAsync(x => x.KlinikId == hizmet.KlinikId &&
                           x.Ad == model.Ad &&
                           x.Id != id);

        if (mevcut)
        {
            ModelState.AddModelError(
                "Ad", "Bu isimde başka bir hizmet bulunmaktadır.");

            return View(model);
        }

        hizmet.Ad = model.Ad;
        hizmet.Aciklama = model.Aciklama;
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        hizmet.AktifMi = model.AktifMi;

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Hizmet başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Hizmet silme onay ekranı
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // Hizmet silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler
            .FindAsync(id);

        if (hizmet == null)
        {
            return NotFound();
        }

        bool randevuVar = await _context.Randevular
            .AnyAsync(x => x.HizmetId == id);

        bool veterinerVar = await _context.VeterinerHizmetleri
            .AnyAsync(x => x.HizmetId == id);

        if (randevuVar || veterinerVar)
        {
            TempData["Hata"] =
                "Hizmete bağlı kayıtlar bulunmaktadır. " +
                "Silmek yerine hizmeti pasif hale getirebilirsiniz.";

            return RedirectToAction(nameof(Index));
        }

        _context.Hizmetler.Remove(hizmet);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] =
                "Hizmet silinemedi. Bağlı kayıtları kontrol ediniz.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Basarili"] =
            "Hizmet başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }
}