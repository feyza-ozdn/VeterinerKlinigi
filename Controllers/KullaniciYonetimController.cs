using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class KullaniciYonetimController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public KullaniciYonetimController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // Kullanıcıları listele ve filtrele
    [HttpGet]
    public async Task<IActionResult> Index(
        string? arama,
        string? rol)
    {
        var sorgu = _userManager.Users
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            arama = arama.Trim().ToUpperInvariant();

            sorgu = sorgu.Where(x =>
                (x.NormalizedEmail != null &&
                 x.NormalizedEmail.Contains(arama)) ||
                (x.NormalizedUserName != null &&
                 x.NormalizedUserName.Contains(arama)));
        }

        if (!string.IsNullOrWhiteSpace(rol))
        {
            var seciliRol = await _roleManager
                .FindByNameAsync(rol);

            if (seciliRol == null)
            {
                return BadRequest("Geçersiz rol.");
            }

            sorgu = sorgu.Where(x =>
                _context.UserRoles.Any(ur =>
                    ur.UserId == x.Id &&
                    ur.RoleId == seciliRol.Id));
        }

        var kullanicilar = await sorgu
            .OrderBy(x => x.Email)
            .ToListAsync();

        var sonuc =
            new List<KullaniciYonetimViewModel>();

        foreach (var kullanici in kullanicilar)
        {
            var roller = await _userManager
                .GetRolesAsync(kullanici);

            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.KullaniciId == kullanici.Id);

            int hayvanSayisi =
                await _context.EvcilHayvanlar
                    .CountAsync(x =>
                        x.SahipId == kullanici.Id);

            sonuc.Add(new KullaniciYonetimViewModel
            {
                Id = kullanici.Id,

                Email = kullanici.Email ?? "-",

                KullaniciAdi =
                    kullanici.UserName ?? "-",

                EmailOnayliMi =
                    kullanici.EmailConfirmed,

                KilitliMi =
                    await _userManager
                        .IsLockedOutAsync(kullanici),

                Roller = roller.ToList(),

                HayvanSayisi = hayvanSayisi,

                VeterinerHesabiVarMi =
                    veteriner != null,

                VeterinerAktifMi =
                    veteriner?.AktifMi ?? false,

                VeterinerAdi = veteriner != null
                    ? veteriner.Ad + " " + veteriner.Soyad
                    : null
            });
        }

        ViewBag.Arama = arama;
        ViewBag.Rol = rol;

        return View(sonuc);
    }

    // Kullanıcı rolünü güvenli şekilde düzenle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RolGuncelle(
        string id,
        string yeniRol)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest();
        }

        if (yeniRol != "Uye" &&
            yeniRol != "Veteriner")
        {
            TempData["Hata"] =
                "Geçersiz veya izin verilmeyen rol.";

            return RedirectToAction(nameof(Index));
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var kullanici = await _userManager
            .FindByIdAsync(id);

        if (kullanici == null)
        {
            return NotFound();
        }

        var mevcutRoller = await _userManager
            .GetRolesAsync(kullanici);

        // Admin hesaplarının rollerini koru
        if (await _userManager
            .IsInRoleAsync(kullanici, "Admin"))
        {
            TempData["Hata"] =
                "Admin hesaplarının rolleri değiştirilemez.";

            return RedirectToAction(nameof(Index));
        }

        var veteriner = await _context.Veterinerler
            .FirstOrDefaultAsync(x =>
                x.KullaniciId == kullanici.Id);

        // Veteriner rolü için aktif veteriner kaydı gerekli
        if (yeniRol == "Veteriner" &&
            (veteriner == null || !veteriner.AktifMi))
        {
            TempData["Hata"] =
                "Veteriner rolü için aktif bir veteriner hesabı bulunmalıdır.";

            return RedirectToAction(nameof(Index));
        }

        // Bağlı veteriner hesabının bütünlüğünü koru
        if (yeniRol == "Uye" && veteriner != null)
        {
            TempData["Hata"] =
                "Önce veteriner yönetimindeki hesap bağlantısı düzenlenmelidir.";

            return RedirectToAction(nameof(Index));
        }

        if (!await _roleManager.RoleExistsAsync(yeniRol))
        {
            TempData["Hata"] =
                "Seçilen rol sistemde bulunamadı.";

            return RedirectToAction(nameof(Index));
        }

        var silinecekRoller = mevcutRoller
            .Where(x =>
                (x == "Uye" || x == "Veteriner") &&
                x != yeniRol)
            .ToList();

        if (silinecekRoller.Any())
        {
            var silmeSonucu =
                await _userManager.RemoveFromRolesAsync(
                    kullanici,
                    silinecekRoller);

            if (!silmeSonucu.Succeeded)
            {
                await transaction.RollbackAsync();

                TempData["Hata"] =
                    "Mevcut rol güncellenemedi.";

                return RedirectToAction(nameof(Index));
            }
        }

        if (!await _userManager
            .IsInRoleAsync(kullanici, yeniRol))
        {
            var eklemeSonucu =
                await _userManager.AddToRoleAsync(
                    kullanici,
                    yeniRol);

            if (!eklemeSonucu.Succeeded)
            {
                await transaction.RollbackAsync();

                TempData["Hata"] =
                    "Yeni rol atanamadı.";

                return RedirectToAction(nameof(Index));
            }
        }

        var guvenlikSonucu =
            await _userManager
                .UpdateSecurityStampAsync(kullanici);

        if (!guvenlikSonucu.Succeeded)
        {
            await transaction.RollbackAsync();

            TempData["Hata"] =
                "Güvenlik bilgileri güncellenemedi.";

            return RedirectToAction(nameof(Index));
        }

        await transaction.CommitAsync();

        TempData["Basarili"] =
            "Kullanıcı rolü başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }
}