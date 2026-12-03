using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye")]
public class SaglikGecmisiController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public SaglikGecmisiController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Üyenin aşı geçmişini görüntüle
    [HttpGet]
    public async Task<IActionResult> AsiGecmisi(int? id)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id.HasValue)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == id.Value &&
                    x.SahipId == kullaniciId);

            if (hayvan == null)
            {
                return NotFound();
            }

            ViewBag.HayvanAdi = hayvan.Ad;
        }

        var sorgu = _context.AsiKayitlari
            .Include(x => x.EvcilHayvan)
            .Where(x =>
                x.EvcilHayvan.SahipId == kullaniciId);

        if (id.HasValue)
        {
            sorgu = sorgu.Where(x =>
                x.EvcilHayvanId == id.Value);
        }

        var kayitlar = await sorgu
            .AsNoTracking()
            .OrderByDescending(x => x.AsiTarihi)
            .ToListAsync();

        return View(kayitlar);
    }

    // Üyenin muayene geçmişini görüntüle
    [HttpGet]
    public async Task<IActionResult> MuayeneGecmisi(int? id)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id.HasValue)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == id.Value &&
                    x.SahipId == kullaniciId);

            if (hayvan == null)
            {
                return NotFound();
            }

            ViewBag.HayvanAdi = hayvan.Ad;
        }

        var sorgu = _context.MuayeneKayitlari
            .Include(x => x.Randevu)
                .ThenInclude(x => x.EvcilHayvan)
            .Include(x => x.Randevu)
                .ThenInclude(x => x.Veteriner)
            .Include(x => x.Randevu)
                .ThenInclude(x => x.Hizmet)
            .Where(x =>
                x.Randevu.EvcilHayvan.SahipId == kullaniciId);

        if (id.HasValue)
        {
            sorgu = sorgu.Where(x =>
                x.Randevu.EvcilHayvanId == id.Value);
        }

        var kayitlar = await sorgu
            .AsNoTracking()
            .OrderByDescending(x => x.Randevu.BaslangicZamani)
            .ToListAsync();

        return View(kayitlar);
    }

    // Üyeye ait muayene kaydının detayları
    [HttpGet]
    public async Task<IActionResult> MuayeneDetay(int id)
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var kayit = await _context.MuayeneKayitlari
            .Include(x => x.Randevu)
                .ThenInclude(x => x.EvcilHayvan)
            .Include(x => x.Randevu)
                .ThenInclude(x => x.Veteriner)
            .Include(x => x.Randevu)
                .ThenInclude(x => x.Hizmet)
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Randevu.EvcilHayvan.SahipId == kullaniciId);

        if (kayit == null)
        {
            return NotFound();
        }

        return View(kayit);
    }
}