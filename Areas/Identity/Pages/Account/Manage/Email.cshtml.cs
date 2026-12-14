// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace VeterinerKlinigi.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class EmailModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IEmailSender _emailSender;

    public EmailModel(
        UserManager<IdentityUser> userManager,
        IEmailSender emailSender)
    {
        _userManager = userManager;
        _emailSender = emailSender;
    }

    public string Email { get; set; }

    public bool IsEmailConfirmed { get; set; }

    [TempData]
    public string StatusMessage { get; set; }

    [BindProperty]
    public InputModel Input { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "Yeni E-posta Adresi")]
        public string NewEmail { get; set; }
    }

    private async Task LoadAsync(IdentityUser user)
    {
        Email = await _userManager.GetEmailAsync(user);

        Input = new InputModel
        {
            NewEmail = Email
        };

        IsEmailConfirmed =
            await _userManager.IsEmailConfirmedAsync(user);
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

    public async Task<IActionResult> OnPostChangeEmailAsync()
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

        var email = await _userManager.GetEmailAsync(user);

        if (Input.NewEmail == email)
        {
            StatusMessage =
                "E-posta adresiniz değişmedi.";

            return RedirectToPage();
        }

        var userId = await _userManager.GetUserIdAsync(user);

        var code = await _userManager
            .GenerateChangeEmailTokenAsync(
                user,
                Input.NewEmail);

        code = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(code));

        var callbackUrl = Url.Page(
            "/Account/ConfirmEmailChange",
            pageHandler: null,
            values: new
            {
                area = "Identity",
                userId = userId,
                email = Input.NewEmail,
                code = code
            },
            protocol: Request.Scheme);

        await _emailSender.SendEmailAsync(
            Input.NewEmail,
            "E-posta değişikliğini doğrulayın",
            $"E-posta değişikliğini onaylamak için " +
            $"<a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>" +
            $"buraya tıklayın</a>.");

        StatusMessage =
            "E-posta değişikliği talebiniz işlendi. " +
            "Değişiklik için doğrulama bağlantısını kullanmanız gerekir.";

        return RedirectToPage();
    }

    public async Task<IActionResult>
        OnPostSendVerificationEmailAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return NotFound("Kullanıcı hesabı bulunamadı.");
        }

        var userId = await _userManager.GetUserIdAsync(user);

        var email = await _userManager.GetEmailAsync(user);

        if (string.IsNullOrWhiteSpace(email))
        {
            StatusMessage =
                "Error: Hesabınıza bağlı e-posta adresi bulunamadı.";

            return RedirectToPage();
        }

        var code = await _userManager
            .GenerateEmailConfirmationTokenAsync(user);

        code = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(code));

        var callbackUrl = Url.Page(
            "/Account/ConfirmEmail",
            pageHandler: null,
            values: new
            {
                area = "Identity",
                userId = userId,
                code = code
            },
            protocol: Request.Scheme);

        await _emailSender.SendEmailAsync(
            email,
            "E-posta adresinizi doğrulayın",
            $"Hesabınızı doğrulamak için " +
            $"<a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>" +
            $"buraya tıklayın</a>.");

        StatusMessage =
            "E-posta doğrulama talebiniz işlendi.";

        return RedirectToPage();
    }
}