using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class AsiTakvimiService
{
    private readonly ApplicationDbContext _context;

    public AsiTakvimiService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Kullanıcının kendi hayvanını getir
    public async Task<EvcilHayvan?> HayvaniGetirAsync(
        string kullaniciId,
        int hayvanId)
    {
        return await _context.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == hayvanId &&
                x.SahipId == kullaniciId);
    }

    // Kullanıcının kendi hayvanlarının aşı geçmişi
    public async Task<List<AsiKaydi>> AsiKayitlariniGetirAsync(
        string kullaniciId,
        int? hayvanId = null)
    {
        var sorgu = _context.AsiKayitlari
            .Include(x => x.EvcilHayvan)
            .AsNoTracking()
            .Where(x =>
                x.EvcilHayvan.SahipId == kullaniciId);

        if (hayvanId.HasValue)
        {
            sorgu = sorgu.Where(x =>
                x.EvcilHayvanId == hayvanId.Value);
        }

        return await sorgu
            .OrderByDescending(x => x.AsiTarihi)
            .ToListAsync();
    }

    // İsme göre kullanıcının kendi hayvanlarını bul
    public async Task<List<EvcilHayvan>>
        IsmeGoreHayvanlariGetirAsync(
            string kullaniciId,
            string hayvanAdi)
    {
        var ad = hayvanAdi.Trim();

        return await _context.EvcilHayvanlar
            .AsNoTracking()
            .Where(x => x.SahipId == kullaniciId)
            .Where(x => x.Ad == ad)
            .ToListAsync();
    }
}