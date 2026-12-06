using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class RandevuOlusturmaSonucu
{
    public bool Basarili { get; set; }

    public int? RandevuId { get; set; }

    public string Mesaj { get; set; } = string.Empty;

    public string HataAlani { get; set; } = string.Empty;
}

public class RandevuService
{
    private readonly ApplicationDbContext _context;
    private readonly MusaitlikService _musaitlik;

    public RandevuService(
        ApplicationDbContext context,
        MusaitlikService musaitlik)
    {
        _context = context;
        _musaitlik = musaitlik;
    }

    private static RandevuOlusturmaSonucu Hata(
        string mesaj,
        string alan = "")
    {
        return new RandevuOlusturmaSonucu
        {
            Basarili = false,
            Mesaj = mesaj,
            HataAlani = alan
        };
    }

    public async Task<RandevuOlusturmaSonucu>
        RandevuOlusturAsync(
            string kullaniciId,
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime tarih,
            TimeOnly saat,
            string? not = null)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Hata("Kullanıcı doğrulanamadı.");
        }

        if (not != null && not.Length > 500)
        {
            return Hata(
                "Randevu notu en fazla 500 karakter olabilir.",
                "Not");
        }

        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // Hayvan sahipliği
            bool hayvanYetkili =
                await _context.EvcilHayvanlar.AnyAsync(x =>
                    x.Id == evcilHayvanId &&
                    x.SahipId == kullaniciId);

            if (!hayvanYetkili)
            {
                return Hata(
                    "Seçilen evcil hayvan size ait değildir.",
                    "EvcilHayvanId");
            }

            // Hizmet kontrolü
            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(x =>
                    x.Id == hizmetId &&
                    x.AktifMi);

            if (hizmet == null)
            {
                return Hata(
                    "Seçilen hizmet geçerli veya aktif değildir.",
                    "HizmetId");
            }

            if (hizmet.SureDakika < 1 ||
                hizmet.SureDakika > 480 ||
                hizmet.Ucret < 0 ||
                hizmet.Ucret > 1000000)
            {
                return Hata(
                    "Hizmetin süre veya ücret bilgisi geçersizdir.",
                    "HizmetId");
            }

            // Veteriner yetkinliği
            var veteriner = await _musaitlik
                .UygunVeterinerler(hizmetId)
                .FirstOrDefaultAsync(x =>
                    x.Id == veterinerId);

            if (veteriner == null)
            {
                return Hata(
                    "Seçilen veteriner bu hizmet için uygun değildir.",
                    "VeterinerId");
            }

            // Tarih ve saat
            var baslangic = tarih.Date
                .Add(saat.ToTimeSpan());

            if (baslangic <= DateTime.Now)
            {
                return Hata(
                    "Geçmiş bir tarih veya saate randevu alınamaz.",
                    "Tarih");
            }

            if (baslangic >
                DateTime.MaxValue.AddMinutes(-480))
            {
                return Hata(
                    "Geçerli bir randevu tarihi seçiniz.",
                    "Tarih");
            }

            var bitis = baslangic
                .AddMinutes(hizmet.SureDakika);

            if (baslangic.Date != bitis.Date)
            {
                return Hata(
                    "Randevu aynı gün içerisinde tamamlanmalıdır.",
                    "Saat");
            }

            // Klinik çalışma saatleri
            if (!await _musaitlik.KlinikUygunMu(
                hizmet.KlinikId,
                baslangic,
                bitis))
            {
                return Hata(
                    "Seçilen randevu klinik çalışma saatlerine uygun değildir.",
                    "Saat");
            }

            // Veteriner müsaitliği
            if (!await _musaitlik.VeterinerMusaitMi(
                veterinerId,
                baslangic,
                bitis))
            {
                return Hata(
                    "Veteriner seçilen saat aralığında müsait değildir.",
                    "Saat");
            }

            // Veteriner çakışması
            if (await _musaitlik.VeterinerCakismasiVarMi(
                veterinerId,
                baslangic,
                bitis))
            {
                return Hata(
                    "Veterinerin bu saat aralığında başka bir randevusu vardır.",
                    "Saat");
            }

            // Hayvan çakışması
            if (await _musaitlik.HayvanCakismasiVarMi(
                evcilHayvanId,
                baslangic,
                bitis))
            {
                return Hata(
                    "Evcil hayvanınızın bu saat aralığında başka bir randevusu vardır.",
                    "Saat");
            }

            // Randevuyu kaydet
            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,

                BaslangicZamani = baslangic,
                BitisZamani = bitis,

                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,

                Durum = RandevuDurumu.Bekliyor,
                Not = not,
                OlusturulmaTarihi = DateTime.UtcNow
            };

            _context.Randevular.Add(randevu);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return new RandevuOlusturmaSonucu
            {
                Basarili = true,
                RandevuId = randevu.Id,
                Mesaj =
                    "Randevunuz başarıyla oluşturuldu. Yönetici onayı bekleniyor."
            };
        }
        catch (DbUpdateException ex)
        {
            Console.Error.WriteLine(ex);

            return Hata(
                "Randevu kaydedilemedi. Lütfen tekrar deneyiniz.");
        }
        catch (SqliteException ex)
            when (ex.SqliteErrorCode == 5 ||
                  ex.SqliteErrorCode == 6)
        {
            return Hata(
                "Sistem şu anda başka bir işlem gerçekleştiriyor. Lütfen tekrar deneyiniz.");
        }
    }
}