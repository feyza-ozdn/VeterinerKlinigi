using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class KlinikCalismaSaatiController : Controller
{
    private readonly ApplicationDbContext _context;

    public KlinikCalismaSaatiController(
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

    [HttpGet]
    public async Task<IActionResult> Index(int klinikId)
    {
        var klinik = await _context.Klinikler
            .FindAsync(klinikId);

        if (klinik == null)
        {
            return NotFound();
        }

        var mevcutSaatler = await _context.KlinikCalismaSaatleri
            .Where(x => x.KlinikId == klinikId)
            .ToListAsync();

        var model = new KlinikCalismaSaatiViewModel
        {
            KlinikId = klinik.Id,
            KlinikAdi = klinik.Ad
        };

        foreach (var gun in GunSirasi)
        {
            var kayit = mevcutSaatler
                .FirstOrDefault(x => x.Gun == gun);

            model.Gunler.Add(new CalismaGunuViewModel
            {
                Gun = gun,

                AcikMi = kayit?.AcikMi
                    ?? (gun != DayOfWeek.Sunday),

                AcilisSaati = kayit?.AcilisSaati
                    ?? new TimeOnly(9, 0),

                KapanisSaati = kayit?.KapanisSaati
                    ?? new TimeOnly(18, 0)
            });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        KlinikCalismaSaatiViewModel model)
    {
        var klinik = await _context.Klinikler
            .FindAsync(model.KlinikId);

        if (klinik == null)
        {
            return NotFound();
        }

        model.KlinikAdi = klinik.Ad;

        // Haftanın bütün günleri bir kez gönderilmeli.
        if (model.Gunler.Count != 7 ||
            !model.Gunler.Select(x => x.Gun)
                .ToHashSet().SetEquals(GunSirasi))
        {
            return BadRequest("Geçersiz gün bilgileri.");
        }

        // Açılış ve kapanış saatlerinin doğrulanması
        for (int i = 0; i < model.Gunler.Count; i++)
        {
            var gun = model.Gunler[i];

            if (gun.AcikMi &&
                gun.AcilisSaati >= gun.KapanisSaati)
            {
                ModelState.AddModelError(
                    $"Gunler[{i}].KapanisSaati",
                    "Kapanış saati açılış saatinden sonra olmalıdır.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var mevcutSaatler = await _context.KlinikCalismaSaatleri
            .Where(x => x.KlinikId == model.KlinikId)
            .ToListAsync();

        foreach (var gun in model.Gunler)
        {
            var kayit = mevcutSaatler
                .FirstOrDefault(x => x.Gun == gun.Gun);

            if (kayit == null)
            {
                kayit = new KlinikCalismaSaati
                {
                    KlinikId = model.KlinikId,
                    Gun = gun.Gun
                };

                _context.KlinikCalismaSaatleri.Add(kayit);
            }

            kayit.AcikMi = gun.AcikMi;
            kayit.AcilisSaati = gun.AcilisSaati;
            kayit.KapanisSaati = gun.KapanisSaati;
        }

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Klinik çalışma saatleri başarıyla kaydedildi.";

        return RedirectToAction(
            nameof(Index),
            new { klinikId = model.KlinikId });
    }
}