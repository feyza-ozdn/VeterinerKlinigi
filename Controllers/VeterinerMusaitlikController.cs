using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerMusaitlikController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinerMusaitlikController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    private static readonly DayOfWeek[] GunSirasi =
    {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    };

    // Müsaitlik ekranının açılması
    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var veteriner = await _context.Veterinerler
            .FindAsync(id);

        if (veteriner == null)
        {
            return NotFound();
        }

        var klinikSaatleri = await _context.KlinikCalismaSaatleri
            .Where(x => x.KlinikId == veteriner.KlinikId)
            .ToListAsync();

        var mevcutMusaitlikler =
            await _context.VeterinerMusaitlikleri
                .Where(x => x.VeterinerId == id)
                .ToListAsync();

        var model = new VeterinerMusaitlikViewModel
        {
            VeterinerId = veteriner.Id,
            AdSoyad = veteriner.Ad + " " + veteriner.Soyad
        };

        foreach (var gun in GunSirasi)
        {
            var klinikSaati = klinikSaatleri
                .FirstOrDefault(x => x.Gun == gun);

            var musaitlik = mevcutMusaitlikler
                .FirstOrDefault(x => x.Gun == gun);

            model.Gunler.Add(
                new VeterinerMusaitlikGunuViewModel
                {
                    Gun = gun,

                    KlinikAcikMi =
                        klinikSaati?.AcikMi ?? false,

                    KlinikAcilisSaati =
                        klinikSaati?.AcilisSaati
                        ?? new TimeOnly(9, 0),

                    KlinikKapanisSaati =
                        klinikSaati?.KapanisSaati
                        ?? new TimeOnly(18, 0),

                    AktifMi =
                        (klinikSaati?.AcikMi ?? false) &&
                        (musaitlik?.AktifMi ?? true),

                    BaslangicSaati =
                        musaitlik?.BaslangicSaati
                        ?? klinikSaati?.AcilisSaati
                        ?? new TimeOnly(9, 0),

                    BitisSaati =
                        musaitlik?.BitisSaati
                        ?? klinikSaati?.KapanisSaati
                        ?? new TimeOnly(18, 0)
                });
        }

        return View(model);
    }

    // Müsaitlik bilgilerinin kaydedilmesi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        VeterinerMusaitlikViewModel model)
    {
        var veteriner = await _context.Veterinerler
            .FindAsync(model.VeterinerId);

        if (veteriner == null)
        {
            return NotFound();
        }

        model.AdSoyad =
            veteriner.Ad + " " + veteriner.Soyad;

        ModelState.Remove(nameof(model.AdSoyad));

        // Haftanın yedi günü tam olarak bir kez bulunmalı
        if (model.Gunler.Count != 7 ||
            !model.Gunler.Select(x => x.Gun)
                .ToHashSet().SetEquals(GunSirasi))
        {
            return BadRequest("Geçersiz gün bilgileri.");
        }

        var klinikSaatleri = await _context.KlinikCalismaSaatleri
            .Where(x => x.KlinikId == veteriner.KlinikId)
            .ToListAsync();

        // Saat doğrulamaları
        for (int i = 0; i < model.Gunler.Count; i++)
        {
            var gun = model.Gunler[i];

            var klinikSaati = klinikSaatleri
                .FirstOrDefault(x => x.Gun == gun.Gun);

            gun.KlinikAcikMi =
                klinikSaati?.AcikMi ?? false;

            gun.KlinikAcilisSaati =
                klinikSaati?.AcilisSaati
                ?? new TimeOnly(9, 0);

            gun.KlinikKapanisSaati =
                klinikSaati?.KapanisSaati
                ?? new TimeOnly(18, 0);

            if (!gun.AktifMi)
            {
                continue;
            }

            if (!gun.KlinikAcikMi)
            {
                ModelState.AddModelError(
                    $"Gunler[{i}].AktifMi",
                    "Klinik kapalı olduğu için veteriner çalışamaz.");

                continue;
            }

            if (gun.BaslangicSaati >= gun.BitisSaati)
            {
                ModelState.AddModelError(
                    $"Gunler[{i}].BitisSaati",
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            if (gun.BaslangicSaati < gun.KlinikAcilisSaati ||
                gun.BitisSaati > gun.KlinikKapanisSaati)
            {
                ModelState.AddModelError(
                    $"Gunler[{i}].BaslangicSaati",
                    "Veteriner saatleri klinik çalışma saatleri dışında olamaz.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var mevcutMusaitlikler =
            await _context.VeterinerMusaitlikleri
                .Where(x => x.VeterinerId == veteriner.Id)
                .ToListAsync();

        foreach (var gun in model.Gunler)
        {
            var gunKayitlari = mevcutMusaitlikler
                .Where(x => x.Gun == gun.Gun)
                .OrderBy(x => x.Id)
                .ToList();

            var kayit = gunKayitlari.FirstOrDefault();

            if (kayit == null)
            {
                kayit = new VeterinerMusaitlik
                {
                    VeterinerId = veteriner.Id,
                    Gun = gun.Gun
                };

                _context.VeterinerMusaitlikleri.Add(kayit);
            }
            else if (gunKayitlari.Count > 1)
            {
                _context.VeterinerMusaitlikleri
                    .RemoveRange(gunKayitlari.Skip(1));
            }

            kayit.AktifMi = gun.AktifMi;
            kayit.BaslangicSaati = gun.BaslangicSaati;
            kayit.BitisSaati = gun.BitisSaati;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Müsaitlik bilgileri kaydedilemedi.");

            return View(model);
        }

        TempData["Basarili"] =
            "Veteriner müsaitlik saatleri başarıyla kaydedildi.";

        return RedirectToAction(
            nameof(Index),
            new { id = veteriner.Id });
    }
}