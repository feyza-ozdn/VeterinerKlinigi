using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye")]
public class UyeController : Controller
{
    private readonly ApplicationDbContext _context;

    private readonly UserManager<IdentityUser> _userManager;

    public UyeController(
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

        var simdi = DateTime.Now;

        var bugun = DateTime.Today;

        var asiSinirTarihi = bugun.AddDays(31);

        // Sadece giriş yapan üyeye ait hayvanlar
        var hayvanlar = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Where(x => x.SahipId == kullaniciId)
            .OrderBy(x => x.Ad)
            .Select(x => new UyeHayvanOzet
            {
                Id = x.Id,
                Ad = x.Ad,
                Tur = x.Tur,
                Irk = x.Irk,
                DogumTarihi = x.DogumTarihi,
                Kilo = x.Kilo
            })
            .ToListAsync();

        // Üyeye ait bütün randevular
        var randevuSorgusu = _context.Randevular
            .AsNoTracking()
            .Where(x =>
                x.EvcilHayvan.SahipId == kullaniciId);

        // Sadece gelecekteki aktif randevular
        var yaklasanRandevuSorgusu = randevuSorgusu
            .Where(x =>
                x.BaslangicZamani >= simdi &&
                (x.Durum == RandevuDurumu.Bekliyor ||
                 x.Durum == RandevuDurumu.Onaylandi));

        int yaklasanRandevuSayisi =
            await yaklasanRandevuSorgusu.CountAsync();

        var yaklasanRandevular =
            await yaklasanRandevuSorgusu
                .OrderBy(x => x.BaslangicZamani)
                .Take(5)
                .Select(x => new UyeRandevuOzet
                {
                    Id = x.Id,

                    HayvanAdi = x.EvcilHayvan.Ad,

                    VeterinerAdi =
                        x.Veteriner.Ad + " " + x.Veteriner.Soyad,

                    HizmetAdi = x.Hizmet.Ad,

                    BaslangicZamani = x.BaslangicZamani,

                    BitisZamani = x.BitisZamani,

                    Durum = x.Durum,

                    Ucret = x.Ucret
                })
                .ToListAsync();

        // Yalnızca üyeye ait aşı kayıtları
        var asiKayitlari = await _context.AsiKayitlari
            .AsNoTracking()
            .Where(x =>
                x.EvcilHayvan.SahipId == kullaniciId)
            .Select(x => new
            {
                x.Id,
                x.EvcilHayvanId,
                HayvanAdi = x.EvcilHayvan.Ad,
                x.AsiAdi,
                x.AsiTarihi,
                x.SonrakiDozTarihi
            })
            .ToListAsync();

        // Aynı hayvan ve aşı türü için en son kayıt
        var sonAsiKayitlari = asiKayitlari
            .GroupBy(x => new
            {
                x.EvcilHayvanId,
                AsiAdi = x.AsiAdi.Trim().ToUpperInvariant()
            })
            .Select(g => g
                .OrderByDescending(x => x.AsiTarihi)
                .ThenByDescending(x => x.Id)
                .First())
            .Where(x => x.SonrakiDozTarihi.HasValue)
            .Select(x => new UyeAsiOzet
            {
                HayvanId = x.EvcilHayvanId,
                HayvanAdi = x.HayvanAdi,
                AsiAdi = x.AsiAdi,
                SonrakiDozTarihi =
                    x.SonrakiDozTarihi!.Value
            })
            .ToList();

        var yaklasanAsilar = sonAsiKayitlari
            .Where(x =>
                x.SonrakiDozTarihi.Date >= bugun &&
                x.SonrakiDozTarihi.Date < asiSinirTarihi)
            .ToList();

        var gecmisAsiPlanlari = sonAsiKayitlari
            .Where(x =>
                x.SonrakiDozTarihi.Date < bugun)
            .ToList();

        var asiHatirlatmalari = gecmisAsiPlanlari
            .Concat(yaklasanAsilar)
            .OrderBy(x => x.SonrakiDozTarihi)
            .Take(10)
            .ToList();

        var model = new UyePanelViewModel
        {
            ToplamHayvan = hayvanlar.Count,

            ToplamRandevu =
                await randevuSorgusu.CountAsync(),

            YaklasanRandevuSayisi =
                yaklasanRandevuSayisi,

            YaklasanAsiSayisi =
                yaklasanAsilar.Count,

            GecmisAsiPlaniSayisi =
                gecmisAsiPlanlari.Count,

            Hayvanlar = hayvanlar,

            YaklasanRandevular = yaklasanRandevular,

            AsiHatirlatmalari = asiHatirlatmalari
        };

        return View(model);
    }
}