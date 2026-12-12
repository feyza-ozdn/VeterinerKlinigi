using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var durumGruplari = await _context.Randevular
            .AsNoTracking()
            .GroupBy(x => x.Durum)
            .Select(g => new
            {
                Durum = g.Key,
                Adet = g.Count()
            })
            .ToListAsync();

        var durumSayilari = durumGruplari
            .ToDictionary(x => x.Durum, x => x.Adet);

        var tamamlananUcretler = await _context.Randevular
            .AsNoTracking()
            .Where(x => x.Durum == RandevuDurumu.Tamamlandi)
            .Select(x => x.Ucret)
            .ToListAsync();

        var model = new AdminPanelViewModel
        {
            ToplamKullanici =
                await _context.Users.CountAsync(),

            AktifVeteriner =
                await _context.Veterinerler
                    .CountAsync(x => x.AktifMi),

            ToplamEvcilHayvan =
                await _context.EvcilHayvanlar.CountAsync(),

            ToplamRandevu =
                durumGruplari.Sum(x => x.Adet),

            BekleyenRandevu =
                durumSayilari.GetValueOrDefault(
                    RandevuDurumu.Bekliyor),

            OnaylananRandevu =
                durumSayilari.GetValueOrDefault(
                    RandevuDurumu.Onaylandi),

            TamamlananRandevu =
                durumSayilari.GetValueOrDefault(
                    RandevuDurumu.Tamamlandi),

            ReddedilenRandevu =
                durumSayilari.GetValueOrDefault(
                    RandevuDurumu.Reddedildi),

            IptalEdilenRandevu =
                durumSayilari.GetValueOrDefault(
                    RandevuDurumu.IptalEdildi),

            TamamlananHizmetTutari =
                tamamlananUcretler.Sum(),

            SonRandevular = await _context.Randevular
                .AsNoTracking()
                .OrderByDescending(x => x.OlusturulmaTarihi)
                .ThenByDescending(x => x.Id)
                .Take(5)
                .Select(x => new AdminRandevuOzet
                {
                    Id = x.Id,

                    HayvanAdi = x.EvcilHayvan.Ad,

                    VeterinerAdi =
                        x.Veteriner.Ad + " " + x.Veteriner.Soyad,

                    HizmetAdi = x.Hizmet.Ad,

                    BaslangicZamani = x.BaslangicZamani,

                    Durum = x.Durum,

                    Ucret = x.Ucret
                })
                .ToListAsync()
        };

        return View(model);
    }
}