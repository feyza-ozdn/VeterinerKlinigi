using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.ViewModels;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _context;

private readonly UserManager<IdentityUser> _userManager;

public VeterinerController(
    ApplicationDbContext context,
    UserManager<IdentityUser> userManager)
{
    _context = context;
    _userManager = userManager;
}

    // Veterinerlerin listelenmesi
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.Soyad)
            .ToListAsync();

        return View(veterinerler);
    }

    // Veteriner ekleme formu
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync();

        if (klinik == null)
        {
            return RedirectToAction("Index", "Klinik");
        }

        return View(new Veteriner
        {
            KlinikId = klinik.Id,
            AktifMi = true
        });
    }

    // Yeni veteriner kaydetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Soyad,Telefon,Email,Ozgecmis,AktifMi")]
        Veteriner veteriner)
    {
        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync();

        if (klinik == null)
        {
            return RedirectToAction("Index", "Klinik");
        }

        veteriner.KlinikId = klinik.Id;
        veteriner.Klinik = klinik;

        ModelState.Remove(nameof(Veteriner.Klinik));

        if (!ModelState.IsValid)
        {
            return View(veteriner);
        }

        if (!string.IsNullOrWhiteSpace(veteriner.Email))
        {
            var email = veteriner.Email.Trim().ToUpperInvariant();

            bool emailVar = await _context.Veterinerler
                .AnyAsync(x => x.Email != null &&
                               x.Email.ToUpper() == email);

            if (emailVar)
            {
                ModelState.AddModelError(
                    "Email",
                    "Bu e-posta adresi başka bir veterinere aittir.");

                return View(veteriner);
            }
        }

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Veteriner başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // Veteriner düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _context.Veterinerler
            .FindAsync(id);

        if (veteriner == null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    // Veteriner güncelleme işlemi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Ad,Soyad,Telefon,Email,Ozgecmis,AktifMi")]
        Veteriner model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var veteriner = await _context.Veterinerler
            .FindAsync(id);

        if (veteriner == null)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Veteriner.Klinik));

        if (veteriner.KullaniciId != null &&
            !string.Equals(veteriner.Email, model.Email,
                StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                "Email",
                "Kullanıcı hesabı bağlı olan veterinerin " +
                "e-posta adresi bu ekrandan değiştirilemez.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var email = model.Email.Trim().ToUpperInvariant();

            bool emailVar = await _context.Veterinerler
                .AnyAsync(x => x.Email != null &&
                               x.Email.ToUpper() == email &&
                               x.Id != id);

            if (emailVar)
            {
                ModelState.AddModelError(
                    "Email",
                    "Bu e-posta adresi başka bir veterinere aittir.");

                return View(model);
            }
        }

        veteriner.Ad = model.Ad;
        veteriner.Soyad = model.Soyad;
        veteriner.Telefon = model.Telefon;
        veteriner.Email = model.Email;
        veteriner.Ozgecmis = model.Ozgecmis;
        veteriner.AktifMi = model.AktifMi;

        await _context.SaveChangesAsync();

        TempData["Basarili"] =
            "Veteriner başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Veteriner silme onay ekranı
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (veteriner == null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    // Veteriner silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler
            .FindAsync(id);

        if (veteriner == null)
        {
            return NotFound();
        }

        bool randevuVar = await _context.Randevular
            .AnyAsync(x => x.VeterinerId == id);

        bool uzmanlikVar = await _context.VeterinerUzmanliklari
            .AnyAsync(x => x.VeterinerId == id);

        bool hizmetVar = await _context.VeterinerHizmetleri
            .AnyAsync(x => x.VeterinerId == id);

        bool musaitlikVar = await _context.VeterinerMusaitlikleri
            .AnyAsync(x => x.VeterinerId == id);

        if (randevuVar || uzmanlikVar || hizmetVar ||
            musaitlikVar || veteriner.KullaniciId != null)
        {
            TempData["Hata"] =
                "Veterinere bağlı kayıtlar veya kullanıcı hesabı " +
                "bulunduğu için silme işlemi yapılamaz. " +
                "Veterineri pasif hale getirebilirsiniz.";

            return RedirectToAction(nameof(Index));
        }

        _context.Veterinerler.Remove(veteriner);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] =
                "Veteriner silinemedi. Bağlı kayıtları kontrol ediniz.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Basarili"] =
            "Veteriner başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }

    // Veteriner hesabı oluşturma formu
[HttpGet]
public async Task<IActionResult> HesapOlustur(int id)
{
    var veteriner = await _context.Veterinerler
        .FindAsync(id);

    if (veteriner == null)
    {
        return NotFound();
    }

    if (veteriner.KullaniciId != null)
    {
        TempData["Hata"] =
            "Bu veterinerin zaten bir kullanıcı hesabı var.";

        return RedirectToAction(nameof(Index));
    }

    if (string.IsNullOrWhiteSpace(veteriner.Email))
    {
        TempData["Hata"] =
            "Önce veterinerin e-posta adresini tanımlayınız.";

        return RedirectToAction(nameof(Index));
    }

    var model = new VeterinerHesapViewModel
    {
        VeterinerId = veteriner.Id,
        AdSoyad = veteriner.Ad + " " + veteriner.Soyad,
        Email = veteriner.Email
    };

    return View(model);
}

// Veteriner kullanıcı hesabının oluşturulması
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> HesapOlustur(
    VeterinerHesapViewModel model)
{
    var veteriner = await _context.Veterinerler
        .FindAsync(model.VeterinerId);

    if (veteriner == null)
    {
        return NotFound();
    }

    if (veteriner.KullaniciId != null)
    {
        TempData["Hata"] =
            "Bu veterinerin zaten bir kullanıcı hesabı var.";

        return RedirectToAction(nameof(Index));
    }

    if (string.IsNullOrWhiteSpace(veteriner.Email))
    {
        TempData["Hata"] =
            "Veterinerin e-posta adresi bulunmamaktadır.";

        return RedirectToAction(nameof(Index));
    }

    model.AdSoyad = veteriner.Ad + " " + veteriner.Soyad;
    model.Email = veteriner.Email;

    ModelState.Remove(nameof(model.AdSoyad));
    ModelState.Remove(nameof(model.Email));

    if (!ModelState.IsValid)
    {
        return View(model);
    }

    var mevcutKullanici = await _userManager
        .FindByEmailAsync(veteriner.Email);

    if (mevcutKullanici != null)
    {
        ModelState.AddModelError(
            string.Empty,
            "Bu e-posta adresiyle zaten bir kullanıcı hesabı bulunmaktadır.");

        return View(model);
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var kullanici = new IdentityUser
    {
        UserName = veteriner.Email,
        Email = veteriner.Email,
        EmailConfirmed = true
    };

    var sonuc = await _userManager.CreateAsync(
        kullanici, model.Sifre);

    if (!sonuc.Succeeded)
    {
        await transaction.RollbackAsync();

        foreach (var hata in sonuc.Errors)
        {
            ModelState.AddModelError(
                string.Empty, hata.Description);
        }

        return View(model);
    }

    var rolSonucu = await _userManager
        .AddToRoleAsync(kullanici, "Veteriner");

    if (!rolSonucu.Succeeded)
    {
        await transaction.RollbackAsync();

        foreach (var hata in rolSonucu.Errors)
        {
            ModelState.AddModelError(
                string.Empty, hata.Description);
        }

        return View(model);
    }

    veteriner.KullaniciId = kullanici.Id;

    await _context.SaveChangesAsync();

    await transaction.CommitAsync();

    TempData["Basarili"] =
        "Veteriner kullanıcı hesabı başarıyla oluşturuldu.";

    return RedirectToAction(nameof(Index));
}
}