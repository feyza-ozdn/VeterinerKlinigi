using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class MusaitlikService
{
    private readonly ApplicationDbContext _context;

    public MusaitlikService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Hizmeti verebilen aktif veterinerler
    public IQueryable<Veteriner> UygunVeterinerler(int hizmetId)
    {
        return _context.VeterinerHizmetleri
            .Where(x =>
                x.HizmetId == hizmetId &&
                x.Hizmet.AktifMi &&
                x.Veteriner.AktifMi &&
                x.Veteriner.KlinikId == x.Hizmet.KlinikId)
            .Select(x => x.Veteriner)
            .Distinct();
    }

    // Klinik çalışma saatleri kontrolü
    public async Task<bool> KlinikUygunMu(
        int klinikId,
        DateTime baslangic,
        DateTime bitis)
    {
        if (baslangic.Date != bitis.Date ||
            bitis <= baslangic)
        {
            return false;
        }

        var gun = baslangic.DayOfWeek;

        var baslangicSaati =
            TimeOnly.FromDateTime(baslangic);

        var bitisSaati =
            TimeOnly.FromDateTime(bitis);

        return await _context.KlinikCalismaSaatleri
            .AnyAsync(x =>
                x.KlinikId == klinikId &&
                x.Gun == gun &&
                x.AcikMi &&
                x.AcilisSaati <= baslangicSaati &&
                x.KapanisSaati >= bitisSaati);
    }

    // Veteriner çalışma saatleri kontrolü
    public async Task<bool> VeterinerMusaitMi(
        int veterinerId,
        DateTime baslangic,
        DateTime bitis)
    {
        if (baslangic.Date != bitis.Date ||
            bitis <= baslangic)
        {
            return false;
        }

        var gun = baslangic.DayOfWeek;

        var baslangicSaati =
            TimeOnly.FromDateTime(baslangic);

        var bitisSaati =
            TimeOnly.FromDateTime(bitis);

        return await _context.VeterinerMusaitlikleri
            .AnyAsync(x =>
                x.VeterinerId == veterinerId &&
                x.Gun == gun &&
                x.AktifMi &&
                x.BaslangicSaati <= baslangicSaati &&
                x.BitisSaati >= bitisSaati);
    }

    // Çakışmaya neden olan randevular
    private IQueryable<Randevu> CakisanRandevular(
        DateTime baslangic,
        DateTime bitis)
    {
        return _context.Randevular
            .Where(x =>
                (x.Durum == RandevuDurumu.Bekliyor ||
                 x.Durum == RandevuDurumu.Onaylandi ||
                 x.Durum == RandevuDurumu.Tamamlandi) &&
                x.BaslangicZamani < bitis &&
                x.BitisZamani > baslangic);
    }

    // Veteriner randevu çakışması
    public async Task<bool> VeterinerCakismasiVarMi(
        int veterinerId,
        DateTime baslangic,
        DateTime bitis)
    {
        return await CakisanRandevular(baslangic, bitis)
            .AnyAsync(x => x.VeterinerId == veterinerId);
    }

    // Evcil hayvan randevu çakışması
    public async Task<bool> HayvanCakismasiVarMi(
        int evcilHayvanId,
        DateTime baslangic,
        DateTime bitis)
    {
        return await CakisanRandevular(baslangic, bitis)
            .AnyAsync(x => x.EvcilHayvanId == evcilHayvanId);
    }

    // Belirli saat için müsait veterinerler
    public async Task<List<Veteriner>>
        MusaitVeterinerleriGetirAsync(
            int hizmetId,
            DateTime baslangic,
            DateTime bitis)
    {
        var sonuc = new List<Veteriner>();

        if (baslangic <= DateTime.Now ||
            bitis <= baslangic ||
            baslangic.Date != bitis.Date)
        {
            return sonuc;
        }

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == hizmetId &&
                x.AktifMi);

        if (hizmet == null)
        {
            return sonuc;
        }

        if (hizmet.SureDakika < 1 ||
            hizmet.SureDakika > 480 ||
            bitis - baslangic !=
                TimeSpan.FromMinutes(hizmet.SureDakika))
        {
            return sonuc;
        }

        if (!await KlinikUygunMu(
            hizmet.KlinikId,
            baslangic,
            bitis))
        {
            return sonuc;
        }

        var veterinerler = await UygunVeterinerler(hizmetId)
            .Include(x => x.Klinik)
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.Soyad)
            .ToListAsync();

        foreach (var veteriner in veterinerler)
        {
            bool musait = await VeterinerMusaitMi(
                veteriner.Id,
                baslangic,
                bitis);

            bool cakisma = await VeterinerCakismasiVarMi(
                veteriner.Id,
                baslangic,
                bitis);

            if (musait && !cakisma)
            {
                sonuc.Add(veteriner);
            }
        }

        return sonuc;
    }
}