using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye")]
public class McpBaglantiController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public McpBaglantiController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TokenOlustur()
    {
        var kullanici =
            await _userManager.GetUserAsync(User);

        if (kullanici == null)
        {
            return Challenge();
        }

        if (!await _userManager.IsInRoleAsync(
            kullanici, "Uye"))
        {
            return Forbid();
        }

        if (await _userManager.IsLockedOutAsync(kullanici))
        {
            return Forbid();
        }

        var principal = await _signInManager
            .CreateUserPrincipalAsync(kullanici);

        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";

        return SignIn(principal, "McpBearer");
    }
}