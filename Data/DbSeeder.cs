using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        var environment = scope.ServiceProvider
            .GetRequiredService<IWebHostEnvironment>();

        // 1. Roller oluşturulur.
        string[] roller = { "Admin", "Veteriner", "Uye" };

        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                var sonuc = await roleManager.CreateAsync(
                    new IdentityRole(rol));

                if (!sonuc.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Rol oluşturulamadı: {rol}");
                }
            }
        }

        // 2. Test hesapları yalnızca geliştirme ortamında hazırlanır.
        if (!environment.IsDevelopment())
        {
            return;
        }

        var adminEmail = configuration["Admin:Email"];
        var adminPassword = configuration["Admin:Password"];

        if (!string.IsNullOrWhiteSpace(adminEmail) &&
            !string.IsNullOrWhiteSpace(adminPassword))
        {
            var admin = await userManager
                .FindByEmailAsync(adminEmail);

            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                // Ödeve özel yerel admin parolası
                admin.PasswordHash = userManager.PasswordHasher
                    .HashPassword(admin, adminPassword);

                var sonuc = await userManager.CreateAsync(admin);

                if (!sonuc.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ",
                            sonuc.Errors.Select(e => e.Description)));
                }

                var rolSonucu = await userManager
                    .AddToRoleAsync(admin, "Admin");

                if (!rolSonucu.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ",
                            rolSonucu.Errors.Select(e => e.Description)));
                }
            }
            else if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                throw new InvalidOperationException(
                    "Admin e-postası mevcut başka bir hesaba ait.");
            }
        }

        // 3. Önceden oluşturduğumuz test kullanıcısına rol atama
        var testUye = await userManager
            .FindByEmailAsync("test@example.com");

        if (testUye != null)
        {
            var mevcutRoller = await userManager
                .GetRolesAsync(testUye);

            if (mevcutRoller.Count == 0)
            {
                var sonuc = await userManager
                    .AddToRoleAsync(testUye, "Uye");

                if (!sonuc.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Test kullanıcısına rol atanamadı.");
                }
            }
        }
    }
}