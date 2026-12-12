using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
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

        // Giris yapan aktif veterineri bul
        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .Include(x => x.Klinik)
            .FirstOrDefaultAsync(x =>
                x.KullaniciId == kullaniciId &&
                x.AktifMi);

        if (veteriner == null)
        {
            return Forbid();
        }

        var simdi = DateTime.Now;
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);

        // Sadece ilgili veterinere ait randevular
        var randevuSorgusu = _context.Randevular
            .AsNoTracking()
            .Where(x => x.VeterinerId == veteriner.Id);

        // Bugunun iptal edilmemis ve reddedilmemis randevulari
        var bugunkuRandevular = await randevuSorgusu
            .Where(x =>
                x.BaslangicZamani >= bugun &&
                x.BaslangicZamani < yarin &&
                x.Durum != RandevuDurumu.IptalEdildi &&
                x.Durum != RandevuDurumu.Reddedildi)
            .OrderBy(x => x.BaslangicZamani)
            .Select(x => new VeterinerRandevuOzet
            {
                Id = x.Id,

                HayvanAdi = x.EvcilHayvan.Ad,

                HayvanTuru = x.EvcilHayvan.Tur,

                HayvanIrki = x.EvcilHayvan.Irk,

                HizmetAdi = x.Hizmet.Ad,

                BaslangicZamani = x.BaslangicZamani,

                BitisZamani = x.BitisZamani,

                Durum = x.Durum
            })
            .ToListAsync();

        // Gelecekteki bekleyen ve onaylanan randevular
        var yaklasanRandevuSorgusu = randevuSorgusu
            .Where(x =>
                x.BaslangicZamani >= simdi &&
                (x.Durum == RandevuDurumu.Bekliyor ||
                 x.Durum == RandevuDurumu.Onaylandi));

        var yaklasanRandevular = await yaklasanRandevuSorgusu
            .OrderBy(x => x.BaslangicZamani)
            .Take(5)
            .Select(x => new VeterinerRandevuOzet
            {
                Id = x.Id,

                HayvanAdi = x.EvcilHayvan.Ad,

                HayvanTuru = x.EvcilHayvan.Tur,

                HayvanIrki = x.EvcilHayvan.Irk,

                HizmetAdi = x.Hizmet.Ad,

                BaslangicZamani = x.BaslangicZamani,

                BitisZamani = x.BitisZamani,

                Durum = x.Durum
            })
            .ToListAsync();

        // Veterinerin aktif haftalik musaitlikleri
        var calismaProgrami = await _context
            .VeterinerMusaitlikleri
            .AsNoTracking()
            .Where(x =>
                x.VeterinerId == veteriner.Id &&
                x.AktifMi)
            .Select(x => new VeterinerCalismaOzet
            {
                Gun = x.Gun,

                BaslangicSaati = x.BaslangicSaati,

                BitisSaati = x.BitisSaati
            })
            .ToListAsync();

        calismaProgrami = calismaProgrami
            .OrderBy(x => ((int)x.Gun + 6) % 7)
            .ThenBy(x => x.BaslangicSaati)
            .ToList();

        // Veterinere tanimlanan uzmanliklar
        var uzmanliklar = await _context
            .VeterinerUzmanliklari
            .AsNoTracking()
            .Where(x => x.VeterinerId == veteriner.Id)
            .OrderBy(x => x.Uzmanlik.Ad)
            .Select(x => x.Uzmanlik.Ad)
            .ToListAsync();

        // Veterinerin verebildigi aktif klinik hizmetleri
        var hizmetler = await _context
            .VeterinerHizmetleri
            .AsNoTracking()
            .Where(x =>
                x.VeterinerId == veteriner.Id &&
                x.Hizmet.AktifMi &&
                x.Hizmet.KlinikId == veteriner.KlinikId)
            .OrderBy(x => x.Hizmet.Ad)
            .Select(x => new VeterinerHizmetOzet
            {
                Ad = x.Hizmet.Ad,

                SureDakika = x.Hizmet.SureDakika,

                Ucret = x.Hizmet.Ucret
            })
            .ToListAsync();

        var model = new VeterinerPanelViewModel
        {
            AdSoyad =
                veteriner.Ad + " " + veteriner.Soyad,

            KlinikAdi = veteriner.Klinik.Ad,

            RandevuSayisi =
                await randevuSorgusu.CountAsync(),

            MuayeneSayisi = await _context.MuayeneKayitlari
                .CountAsync(x =>
                    x.Randevu.VeterinerId == veteriner.Id),

            CalismaGunuSayisi = calismaProgrami
                .Select(x => x.Gun)
                .Distinct()
                .Count(),

            UzmanlikSayisi = uzmanliklar.Count,

            HizmetSayisi = hizmetler.Count,

            BugunkuRandevuSayisi =
                bugunkuRandevular.Count,

            BekleyenRandevuSayisi =
                await randevuSorgusu.CountAsync(x =>
                    x.Durum == RandevuDurumu.Bekliyor),

            OnaylananRandevuSayisi =
                await randevuSorgusu.CountAsync(x =>
                    x.Durum == RandevuDurumu.Onaylandi),

            TamamlananRandevuSayisi =
                await randevuSorgusu.CountAsync(x =>
                    x.Durum == RandevuDurumu.Tamamlandi),

            YaklasanRandevuSayisi =
                await yaklasanRandevuSorgusu.CountAsync(),

            BugunkuRandevular = bugunkuRandevular,

            YaklasanRandevular = yaklasanRandevular,

            CalismaProgrami = calismaProgrami,

            Uzmanliklar = uzmanliklar,

            Hizmetler = hizmetler
        };

        return View(model);
    }
}