using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerYetkinlikController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinerYetkinlikController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // Uzmanlık ve hizmet seçeneklerini hazırlama
    private async Task SecenekleriDoldur(
        VeterinerYetkinlikViewModel model,
        Veteriner veteriner)
    {
        model.AdSoyad =
            veteriner.Ad + " " + veteriner.Soyad;

        model.Uzmanliklar = await _context.Uzmanliklar
            .OrderBy(x => x.Ad)
            .Select(x => new YetkinlikSecenekViewModel
            {
                Id = x.Id,
                Ad = x.Ad
            })
            .ToListAsync();

        model.Hizmetler = await _context.Hizmetler
            .Where(x => x.KlinikId == veteriner.KlinikId)
            .OrderBy(x => x.Ad)
            .Select(x => new YetkinlikSecenekViewModel
            {
                Id = x.Id,
                Ad = x.Ad + (x.AktifMi ? "" : " (Pasif)")
            })
            .ToListAsync();
    }

    // Mevcut uzmanlık ve hizmetleri gösterme
    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var veteriner = await _context.Veterinerler
            .FindAsync(id);

        if (veteriner == null)
        {
            return NotFound();
        }

        var model = new VeterinerYetkinlikViewModel
        {
            VeterinerId = veteriner.Id
        };

        model.SeciliUzmanlikIds =
            await _context.VeterinerUzmanliklari
                .Where(x => x.VeterinerId == id)
                .Select(x => x.UzmanlikId)
                .ToListAsync();

        model.SeciliHizmetIds =
            await _context.VeterinerHizmetleri
                .Where(x => x.VeterinerId == id)
                .Select(x => x.HizmetId)
                .ToListAsync();

        await SecenekleriDoldur(model, veteriner);

        return View(model);
    }

    // Uzmanlık ve hizmet atamalarını kaydetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        VeterinerYetkinlikViewModel model)
    {
        var veteriner = await _context.Veterinerler
            .FindAsync(model.VeterinerId);

        if (veteriner == null)
        {
            return NotFound();
        }

        model.SeciliUzmanlikIds =
            model.SeciliUzmanlikIds.Distinct().ToList();

        model.SeciliHizmetIds =
            model.SeciliHizmetIds.Distinct().ToList();

        // Geçerli seçenekleri veri tabanından al
        var gecerliUzmanlikIds =
            await _context.Uzmanliklar
                .Select(x => x.Id)
                .ToListAsync();

        var gecerliHizmetIds =
            await _context.Hizmetler
                .Where(x => x.KlinikId == veteriner.KlinikId)
                .Select(x => x.Id)
                .ToListAsync();

        if (model.SeciliUzmanlikIds
            .Any(x => !gecerliUzmanlikIds.Contains(x)))
        {
            ModelState.AddModelError(
                string.Empty,
                "Geçersiz uzmanlık seçimi.");
        }

        if (model.SeciliHizmetIds
            .Any(x => !gecerliHizmetIds.Contains(x)))
        {
            ModelState.AddModelError(
                string.Empty,
                "Geçersiz hizmet seçimi.");
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldur(model, veteriner);

            return View(model);
        }

        // Mevcut uzmanlık ilişkilerini getir
        var mevcutUzmanliklar =
            await _context.VeterinerUzmanliklari
                .Where(x => x.VeterinerId == veteriner.Id)
                .ToListAsync();

        // İşareti kaldırılan uzmanlıkları sil
        var silinecekUzmanliklar = mevcutUzmanliklar
            .Where(x => !model.SeciliUzmanlikIds
                .Contains(x.UzmanlikId))
            .ToList();

        _context.VeterinerUzmanliklari
            .RemoveRange(silinecekUzmanliklar);

        // Yeni seçilen uzmanlıkları ekle
        foreach (var uzmanlikId in model.SeciliUzmanlikIds)
        {
            if (!mevcutUzmanliklar
                .Any(x => x.UzmanlikId == uzmanlikId))
            {
                _context.VeterinerUzmanliklari.Add(
                    new VeterinerUzmanlik
                    {
                        VeterinerId = veteriner.Id,
                        UzmanlikId = uzmanlikId
                    });
            }
        }

        // Mevcut hizmet ilişkilerini getir
        var mevcutHizmetler =
            await _context.VeterinerHizmetleri
                .Where(x => x.VeterinerId == veteriner.Id)
                .ToListAsync();

        // İşareti kaldırılan hizmetleri sil
        var silinecekHizmetler = mevcutHizmetler
            .Where(x => !model.SeciliHizmetIds
                .Contains(x.HizmetId))
            .ToList();

        _context.VeterinerHizmetleri
            .RemoveRange(silinecekHizmetler);

        // Yeni seçilen hizmetleri ekle
        foreach (var hizmetId in model.SeciliHizmetIds)
        {
            if (!mevcutHizmetler
                .Any(x => x.HizmetId == hizmetId))
            {
                _context.VeterinerHizmetleri.Add(
                    new VeterinerHizmet
                    {
                        VeterinerId = veteriner.Id,
                        HizmetId = hizmetId
                    });
            }
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Atamalar kaydedilemedi. Tekrar deneyiniz.");

            await SecenekleriDoldur(model, veteriner);

            return View(model);
        }

        TempData["Basarili"] =
            "Uzmanlık ve hizmet atamaları başarıyla kaydedildi.";

        return RedirectToAction(
            nameof(Index),
            new { id = veteriner.Id });
    }
}