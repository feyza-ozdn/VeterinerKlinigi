using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using ModelContextProtocol.AspNetCore;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount =
        !builder.Environment.IsDevelopment();
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
    
builder.Services.AddControllersWithViews();

// Ortak servis katmanı
builder.Services.AddScoped<MusaitlikService>();
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<AsiTakvimiService>();

// MCP kimlik doğrulama
builder.Services.AddAuthentication()
    .AddBearerToken("McpBearer", options =>
    {
        options.BearerTokenExpiration =
            TimeSpan.FromMinutes(30);
    });

// MCP yetkilendirme politikası
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpUye", policy =>
    {
        policy.AddAuthenticationSchemes("McpBearer");
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Uye");
    });
});

// MCP sunucusu
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.SessionMode =
            HttpServerSessionMode.Stateless;
    })
    .WithToolsFromAssembly();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllers();
app.MapMcp("/mcp")
    .RequireAuthorization("McpUye");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

await DbSeeder.SeedAsync(app.Services);
app.Run();
