using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

[McpServerToolType]
public class VeterinerMcpTools
{
    private readonly ApplicationDbContext _context;
    private readonly MusaitlikService _musaitlik;
    private readonly RandevuService _randevuService;
    private readonly AsiTakvimiService _asiTakvimi;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerMcpTools(
        ApplicationDbContext context,
        MusaitlikService musaitlik,
        RandevuService randevuService,
        AsiTakvimiService asiTakvimi,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _musaitlik = musaitlik;
        _randevuService = randevuService;
        _asiTakvimi = asiTakvimi;
        _userManager = userManager;
    }

    private static string Json(object veri)
    {
        return JsonSerializer.Serialize(
            veri,
            new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase
            });
    }

    private static string Hata(string mesaj)
    {
        return Json(new
        {
            basarili = false,
            mesaj
        });
    }

    // Kullanıcı kimliği MCP parametresinden alınmaz.
    private async Task<string?> KullaniciIdGetir(
        ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true ||
            !user.IsInRole("Uye"))
        {
            return null;
        }

        var kullanici =
            await _userManager.GetUserAsync(user);

        if (kullanici == null ||
            !await _userManager.IsInRoleAsync(
                kullanici, "Uye") ||
            await _userManager.IsLockedOutAsync(kullanici))
        {
            return null;
        }

        var mevcutStamp = await _userManager
            .GetSecurityStampAsync(kullanici);

        var tokenStamp = user.FindFirst(
            _userManager.Options.ClaimsIdentity
                .SecurityStampClaimType)?.Value;

        if (string.IsNullOrEmpty(tokenStamp) ||
            tokenStamp != mevcutStamp)
        {
            return null;
        }

        return kullanici.Id;
    }

    // MCP ARACI 1: Uygun saatleri getir
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description(
        "Belirtilen hizmet ve tarihte uygun randevu saatlerini " +
        "ve müsait veterinerleri listeler.")]
    public async Task<string> UygunSaatler(
        ClaimsPrincipal? user,

        [Description("Hizmetin veri tabanı ID değeri.")]
        int hizmetId,

        [Description("Randevu tarihi. YYYY-MM-DD biçiminde.")]
        string tarih)
    {
        var kullaniciId =
            await KullaniciIdGetir(user);

        if (kullaniciId == null)
        {
            return Hata("Yetkisiz erişim.");
        }

        if (!DateTime.TryParseExact(
            tarih,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var secilenTarih))
        {
            return Hata(
                "Tarih YYYY-MM-DD biçiminde olmalıdır.");
        }

        if (secilenTarih.Date < DateTime.Today ||
            secilenTarih.Date >
                DateTime.Today.AddDays(90))
        {
            return Hata(
                "Bugünden itibaren en fazla 90 gün sorgulanabilir.");
        }

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == hizmetId && x.AktifMi);

        if (hizmet == null)
        {
            return Hata("Aktif hizmet bulunamadı.");
        }

        if (hizmet.SureDakika < 1 ||
            hizmet.SureDakika > 480 ||
            hizmet.Ucret < 0 ||
            hizmet.Ucret > 1000000)
        {
            return Hata(
                "Hizmetin süre veya ücret bilgisi geçersiz.");
        }

        var gun = secilenTarih.DayOfWeek;

        var klinikSaatleri =
            await _context.KlinikCalismaSaatleri
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.KlinikId == hizmet.KlinikId &&
                    x.Gun == gun &&
                    x.AcikMi);

        if (klinikSaatleri == null)
        {
            return Json(new
            {
                basarili = true,
                mesaj = "Klinik seçilen tarihte kapalıdır.",
                uygunSaatler = Array.Empty<object>()
            });
        }

        var uygunSaatler = new List<object>();

        var ilkSaat = secilenTarih.Date.Add(
            klinikSaatleri.AcilisSaati.ToTimeSpan());

        var sonSaat = secilenTarih.Date.Add(
            klinikSaatleri.KapanisSaati.ToTimeSpan());

        for (var baslangic = ilkSaat;
             baslangic.AddMinutes(hizmet.SureDakika)
                 <= sonSaat;
             baslangic = baslangic.AddMinutes(30))
        {
            if (baslangic <= DateTime.Now)
            {
                continue;
            }

            var bitis = baslangic.AddMinutes(
                hizmet.SureDakika);

            var veterinerler = await _musaitlik
                .MusaitVeterinerleriGetirAsync(
                    hizmetId,
                    baslangic,
                    bitis);

            if (veterinerler.Count == 0)
            {
                continue;
            }

            uygunSaatler.Add(new
            {
                baslangic =
                    baslangic.ToString("HH:mm"),

                bitis =
                    bitis.ToString("HH:mm"),

                veterinerler = veterinerler
                    .Select(v => new
                    {
                        id = v.Id,
                        ad = v.Ad + " " + v.Soyad
                    })
                    .ToList()
            });
        }

        return Json(new
        {
            basarili = true,
            hizmetId = hizmet.Id,
            hizmetAdi = hizmet.Ad,
            tarih,
            sureDakika = hizmet.SureDakika,
            ucret = hizmet.Ucret,
            uygunSaatSayisi = uygunSaatler.Count,
            uygunSaatler
        });
    }

    // MCP ARACI 2: Aşı takvimini getir
    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description(
        "Giriş yapan üyeye ait evcil hayvanın " +
        "aşı geçmişini ve sonraki doz tarihlerini getirir.")]
    public async Task<string> AsiTakvimi(
        ClaimsPrincipal? user,

        [Description("Üyenin kendi evcil hayvanının adı.")]
        string hayvanAdi)
    {
        var kullaniciId =
            await KullaniciIdGetir(user);

        if (kullaniciId == null)
        {
            return Hata("Yetkisiz erişim.");
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return Hata("Hayvan adı zorunludur.");
        }

        var hayvanlar = await _asiTakvimi
            .IsmeGoreHayvanlariGetirAsync(
                kullaniciId,
                hayvanAdi);

        if (hayvanlar.Count == 0)
        {
            return Hata(
                "Hesabınıza ait bu isimde bir hayvan bulunamadı.");
        }

        if (hayvanlar.Count > 1)
        {
            return Hata(
                "Aynı isimde birden fazla hayvan bulundu. " +
                "Web panelinden hayvan kayıtlarını kontrol ediniz.");
        }

        var hayvan = hayvanlar[0];

        var kayitlar = await _asiTakvimi
            .AsiKayitlariniGetirAsync(
                kullaniciId,
                hayvan.Id);

        var sonuc = kayitlar.Select(x => new
        {
            asiAdi = x.AsiAdi,

            asiTarihi =
                x.AsiTarihi.ToString("yyyy-MM-dd"),

            sonrakiDozTarihi =
                x.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),

            aciklama = x.Aciklama
        });

        return Json(new
        {
            basarili = true,
            hayvanId = hayvan.Id,
            hayvanAdi = hayvan.Ad,
            kayitSayisi = kayitlar.Count,
            asiKayitlari = sonuc
        });
    }

    // MCP ARACI 3: Veri tabanına randevu ekle
    [McpServerTool(Name = "randevu_olustur",
        ReadOnly = false,
        Destructive = false,
        Idempotent = false)]
    [Description(
        "Üyenin kendi evcil hayvanı için randevu oluşturur. " +
        "İşlemden önce kullanıcıdan açık onay alınmalıdır. " +
        "Randevu yönetici onayı bekler.")]
    public async Task<string> RandevuOlustur(
        ClaimsPrincipal? user,

        [Description("Evcil hayvanın ID değeri.")]
        int evcilHayvanId,

        [Description("Seçilen hizmetin ID değeri.")]
        int hizmetId,

        [Description("Seçilen veterinerin ID değeri.")]
        int veterinerId,

        [Description("Randevu tarihi. YYYY-MM-DD biçiminde.")]
        string tarih,

        [Description("Başlangıç saati. HH:mm biçiminde.")]
        string saat,

        [Description("Kullanıcı randevuyu açıkça onayladı mı?")]
        bool onay,

        [Description("İsteğe bağlı randevu notu.")]
        string? not = null)
    {
        var kullaniciId =
            await KullaniciIdGetir(user);

        if (kullaniciId == null)
        {
            return Hata("Yetkisiz erişim.");
        }

        if (!onay)
        {
            return Hata(
                "Randevu oluşturmadan önce kullanıcı onayı gereklidir.");
        }

        if (!DateTime.TryParseExact(
            tarih,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var secilenTarih))
        {
            return Hata(
                "Tarih YYYY-MM-DD biçiminde olmalıdır.");
        }

        if (!TimeOnly.TryParseExact(
            saat,
            "HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var secilenSaat))
        {
            return Hata(
                "Saat HH:mm biçiminde olmalıdır.");
        }

        var sonuc = await _randevuService
            .RandevuOlusturAsync(
                kullaniciId,
                evcilHayvanId,
                hizmetId,
                veterinerId,
                secilenTarih,
                secilenSaat,
                not);

        return Json(new
        {
            basarili = sonuc.Basarili,
            randevuId = sonuc.RandevuId,
            durum = sonuc.Basarili
                ? "Bekliyor"
                : null,
            mesaj = sonuc.Mesaj
        });
    }
}