using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class AdminRandevuController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminRandevuController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // Bütün randevuları listele
    [HttpGet]
    public async Task<IActionResult> Index(
        RandevuDurumu? durum)
    {
        var sorgu = _context.Randevular
            .Include(x => x.EvcilHayvan)
                .ThenInclude(x => x.Sahip)
            .Include(x => x.Veteriner)
            .Include(x => x.Hizmet)
            .AsNoTracking();

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(x =>
                x.Durum == durum.Value);
        }

        var randevular = await sorgu
            .OrderBy(x =>
                x.Durum == RandevuDurumu.Bekliyor
                    ? 0 : 1)
            .ThenBy(x => x.BaslangicZamani)
            .ToListAsync();

        ViewBag.SeciliDurum = durum;

        return View(randevular);
    }

    // Bekleyen randevuyu onayla
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var simdi = DateTime.Now;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        var randevu = await _context.Randevular
            .Include(x => x.Veteriner)
            .Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (randevu == null)
        {
            return NotFound();
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor ||
            randevu.BaslangicZamani <= simdi)
        {
            TempData["Hata"] =
                "Yalnızca gelecekteki bekleyen randevular onaylanabilir.";

            return RedirectToAction(nameof(Index));
        }

        bool yetkinlikVar =
            await _context.VeterinerHizmetleri
                .AnyAsync(x =>
                    x.VeterinerId == randevu.VeterinerId &&
                    x.HizmetId == randevu.HizmetId);

        if (!randevu.Veteriner.AktifMi ||
            !randevu.Hizmet.AktifMi ||
            !yetkinlikVar ||
            randevu.Veteriner.KlinikId !=
                randevu.Hizmet.KlinikId)
        {
            TempData["Hata"] =
                "Veteriner veya hizmet artık uygun değildir.";

            return RedirectToAction(nameof(Index));
        }

        var gun = randevu.BaslangicZamani.DayOfWeek;

        var baslangic = TimeOnly.FromDateTime(
            randevu.BaslangicZamani);

        var bitis = TimeOnly.FromDateTime(
            randevu.BitisZamani);

        bool klinikUygun =
            await _context.KlinikCalismaSaatleri
                .AnyAsync(x =>
                    x.KlinikId == randevu.Hizmet.KlinikId &&
                    x.Gun == gun &&
                    x.AcikMi &&
                    x.AcilisSaati <= baslangic &&
                    x.KapanisSaati >= bitis);

        bool veterinerUygun =
            await _context.VeterinerMusaitlikleri
                .AnyAsync(x =>
                    x.VeterinerId == randevu.VeterinerId &&
                    x.Gun == gun &&
                    x.AktifMi &&
                    x.BaslangicSaati <= baslangic &&
                    x.BitisSaati >= bitis);

        if (!klinikUygun || !veterinerUygun)
        {
            TempData["Hata"] =
                "Çalışma saatleri değiştiği için randevu onaylanamadı.";

            return RedirectToAction(nameof(Index));
        }

        bool cakisma = await _context.Randevular
            .AnyAsync(x =>
                x.Id != randevu.Id &&
                (x.VeterinerId == randevu.VeterinerId ||
                 x.EvcilHayvanId == randevu.EvcilHayvanId) &&
                (x.Durum == RandevuDurumu.Bekliyor ||
                 x.Durum == RandevuDurumu.Onaylandi ||
                 x.Durum == RandevuDurumu.Tamamlandi) &&
                x.BaslangicZamani < randevu.BitisZamani &&
                x.BitisZamani > randevu.BaslangicZamani);

        if (cakisma)
        {
            TempData["Hata"] =
                "Randevu başka bir randevuyla çakışmaktadır.";

            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurumu.Onaylandi;

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        TempData["Basarili"] =
            "Randevu başarıyla onaylandı.";

        return RedirectToAction(nameof(Index));
    }

    // Bekleyen randevuyu reddet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        int etkilenen = await _context.Randevular
            .Where(x =>
                x.Id == id &&
                x.Durum == RandevuDurumu.Bekliyor)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    x => x.Durum,
                    RandevuDurumu.Reddedildi));

        if (etkilenen == 0)
        {
            TempData["Hata"] =
                "Bekleyen randevu bulunamadı.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Basarili"] =
            "Randevu başarıyla reddedildi.";

        return RedirectToAction(nameof(Index));
    }
}