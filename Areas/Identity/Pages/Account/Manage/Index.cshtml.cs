// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VeterinerKlinigi.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class IndexModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public IndexModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public string Username { get; set; }

    [TempData]
    public string StatusMessage { get; set; }

    [BindProperty]
    public InputModel Input { get; set; }

    public class InputModel
    {
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon Numarası")]
        public string PhoneNumber { get; set; }
    }

    private async Task LoadAsync(IdentityUser user)
    {
        Username = await _userManager.GetUserNameAsync(user);

        Input = new InputModel
        {
            PhoneNumber =
                await _userManager.GetPhoneNumberAsync(user)
        };
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return NotFound("Kullanıcı hesabı bulunamadı.");
        }

        await LoadAsync(user);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return NotFound("Kullanıcı hesabı bulunamadı.");
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(user);

            return Page();
        }

        var phoneNumber =
            await _userManager.GetPhoneNumberAsync(user);

        if (Input.PhoneNumber != phoneNumber)
        {
            var setPhoneResult =
                await _userManager.SetPhoneNumberAsync(
                    user,
                    Input.PhoneNumber);

            if (!setPhoneResult.Succeeded)
            {
                StatusMessage =
                    "Error: Telefon numarası güncellenemedi.";

                return RedirectToPage();
            }
        }

        await _signInManager.RefreshSignInAsync(user);

        StatusMessage =
            "Profil bilgileriniz başarıyla güncellendi.";

        return RedirectToPage();
    }
}