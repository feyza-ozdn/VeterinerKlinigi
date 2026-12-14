// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace VeterinerKlinigi.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class ChangePasswordModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ILogger<ChangePasswordModel> _logger;

    public ChangePasswordModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ILogger<ChangePasswordModel> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; }

    [TempData]
    public string StatusMessage { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Mevcut şifrenizi giriniz.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifre")]
        public string OldPassword { get; set; }

        [Required(ErrorMessage = "Yeni şifrenizi giriniz.")]
        [StringLength(
            100,
            MinimumLength = 6,
            ErrorMessage =
                "Şifre en az {2}, en fazla {1} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Yeni şifrenizi tekrar giriniz.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre Tekrarı")]
        [Compare(
            "NewPassword",
            ErrorMessage = "Yeni şifreler eşleşmiyor.")]
        public string ConfirmPassword { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return NotFound("Kullanıcı hesabı bulunamadı.");
        }

        var hasPassword =
            await _userManager.HasPasswordAsync(user);

        if (!hasPassword)
        {
            return RedirectToPage("./SetPassword");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return NotFound("Kullanıcı hesabı bulunamadı.");
        }

        var result =
            await _userManager.ChangePasswordAsync(
                user,
                Input.OldPassword,
                Input.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var mesaj = error.Code switch
                {
                    "PasswordMismatch" =>
                        "Mevcut şifreniz hatalı.",

                    "PasswordTooShort" =>
                        "Yeni şifreniz çok kısa.",

                    "PasswordRequiresNonAlphanumeric" =>
                        "Şifreniz özel karakter içermelidir.",

                    "PasswordRequiresDigit" =>
                        "Şifreniz en az bir rakam içermelidir.",

                    "PasswordRequiresLower" =>
                        "Şifreniz en az bir küçük harf içermelidir.",

                    "PasswordRequiresUpper" =>
                        "Şifreniz en az bir büyük harf içermelidir.",

                    "PasswordRequiresUniqueChars" =>
                        "Şifreniz yeterli sayıda farklı karakter içermelidir.",

                    _ =>
                        "Şifre güncellenemedi. Bilgilerinizi kontrol ediniz."
                };

                ModelState.AddModelError(
                    string.Empty,
                    mesaj);
            }

            return Page();
        }

        await _signInManager.RefreshSignInAsync(user);

        _logger.LogInformation(
            "Kullanıcı şifresini başarıyla değiştirdi.");

        StatusMessage =
            "Şifreniz başarıyla güncellendi.";

        return RedirectToPage();
    }
}