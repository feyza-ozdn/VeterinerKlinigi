using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class UzmanlikController : Controller
{
    private readonly ApplicationDbContext _context;

    public UzmanlikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Uzmanlıkların listelenmesi
    public async Task<IActionResult> Index()
    {
        var uzmanliklar = await _context.Uzmanliklar
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ToListAsync();

        return View(uzmanliklar);
    }

    // Uzmanlık ekleme formu
    [HttpGet]
    public IActionResult Create()
    {
        return View(new Uzmanlik());
    }

    // Yeni uzmanlık kaydetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad")] Uzmanlik uzmanlik)
    {
        uzmanlik.Ad = uzmanlik.Ad?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(uzmanlik.Ad))
        {
            ModelState.AddModelError(
                "Ad", "Uzmanlık adı boş bırakılamaz.");
        }

        if (!ModelState.IsValid)
        {
            return View(uzmanlik);
        }

        bool mevcut = await _context.Uzmanliklar
            .AnyAsync(x => x.Ad == uzmanlik.Ad);

        if (mevcut)
        {
            ModelState.AddModelError(
                "Ad", "Bu uzmanlık zaten bulunmaktadır.");

            return View(uzmanlik);
        }

        _context.Uzmanliklar.Add(uzmanlik);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty, "Uzmanlık kaydedilemedi.");

            return View(uzmanlik);
        }

        TempData["Basarili"] =
            "Uzmanlık başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // Uzmanlık düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var uzmanlik = await _context.Uzmanliklar
            .FindAsync(id);

        if (uzmanlik == null)
        {
            return NotFound();
        }

        return View(uzmanlik);
    }

    // Uzmanlık güncelleme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Ad")] Uzmanlik model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        model.Ad = model.Ad?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(model.Ad))
        {
            ModelState.AddModelError(
                "Ad", "Uzmanlık adı boş bırakılamaz.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var uzmanlik = await _context.Uzmanliklar
            .FindAsync(id);

        if (uzmanlik == null)
        {
            return NotFound();
        }

        bool mevcut = await _context.Uzmanliklar
            .AnyAsync(x => x.Ad == model.Ad &&
                           x.Id != id);

        if (mevcut)
        {
            ModelState.AddModelError(
                "Ad", "Bu isimde başka bir uzmanlık bulunmaktadır.");

            return View(model);
        }

        uzmanlik.Ad = model.Ad;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty, "Uzmanlık güncellenemedi.");

            return View(model);
        }

        TempData["Basarili"] =
            "Uzmanlık başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Uzmanlık silme onay ekranı
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var uzmanlik = await _context.Uzmanliklar
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (uzmanlik == null)
        {
            return NotFound();
        }

        return View(uzmanlik);
    }

    // Uzmanlık silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var uzmanlik = await _context.Uzmanliklar
            .FindAsync(id);

        if (uzmanlik == null)
        {
            return NotFound();
        }

        bool veterinerVar = await _context.VeterinerUzmanliklari
            .AnyAsync(x => x.UzmanlikId == id);

        if (veterinerVar)
        {
            TempData["Hata"] =
                "Bu uzmanlık bir veterinere atanmış olduğu için silinemez.";

            return RedirectToAction(nameof(Index));
        }

        _context.Uzmanliklar.Remove(uzmanlik);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = "Uzmanlık silinemedi.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Basarili"] =
            "Uzmanlık başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }
}