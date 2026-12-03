using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Veteriner")]
public class VeterinerPanelController : Controller
{
    private readonly ApplicationDbContext _context;

    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerPanelController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kullaniciId = _userManager.GetUserId(User);

        if (kullaniciId == null)
        {
            return Challenge();
        }

        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.KullaniciId == kullaniciId &&
                x.AktifMi);

        if (veteriner == null)
        {
            return Forbid();
        }

        var model = new VeterinerPanelViewModel
        {
            VeterinerId = veteriner.Id,

            AdSoyad = veteriner.Ad + " " + veteriner.Soyad,

            Email = veteriner.Email,

            UzmanlikSayisi =
                await _context.VeterinerUzmanliklari
                    .CountAsync(x =>
                        x.VeterinerId == veteriner.Id),

            HizmetSayisi =
                await _context.VeterinerHizmetleri
                    .CountAsync(x =>
                        x.VeterinerId == veteriner.Id),

            CalismaGunuSayisi =
                await _context.VeterinerMusaitlikleri
                    .Where(x =>
                        x.VeterinerId == veteriner.Id &&
                        x.AktifMi)
                    .Select(x => x.Gun)
                    .Distinct()
                    .CountAsync(),

            RandevuSayisi =
                await _context.Randevular
                    .CountAsync(x =>
                        x.VeterinerId == veteriner.Id),

            MuayeneSayisi =
                await _context.MuayeneKayitlari
                    .CountAsync(x =>
                        x.Randevu.VeterinerId == veteriner.Id)
        };

        return View(model);
    }
}