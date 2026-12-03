using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye")]
public class UyeController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}