using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;

namespace MediCare.Web.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly IRegistrationService _registrationService;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            IRegistrationService registrationService)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _registrationService = registrationService;
        }

        [BindProperty]
        public InputModel Input { get; set; } = default!;

        public IList<SelectListItem> SpecializationOptions { get; private set; } = new List<SelectListItem>();

        public string? ReturnUrl { get; set; }

        public IList<AuthenticationScheme>? ExternalLogins { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; } = default!;

            [Required]
            [Display(Name = "First name")]
            public string FirstName { get; set; } = default!;

            [Required]
            [Display(Name = "Last name")]
            public string LastName { get; set; } = default!;

            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = default!;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string? ConfirmPassword { get; set; }

            [Required]
            [StringLength(14, MinimumLength = 14, ErrorMessage = "National ID must be exactly 14 digits.")]
            [RegularExpression(@"^\d{14}$", ErrorMessage = "National ID must be exactly 14 digits.")]
            [Display(Name = "National ID")]
            public string NationalId { get; set; } = default!;

            [Required]
            [Display(Name = "Role")]
            public string Role { get; set; } = default!;

            [Display(Name = "Specialization")]
            public int? SpecializationId { get; set; }

            [Range(100, 5000)]
            [Display(Name = "Consultation Fee (EGP)")]
            public decimal ConsultationFee { get; set; } = 400;

            [Display(Name = "Start Time")]
            public TimeSpan StartTime { get; set; } = new(9, 0, 0);

            [Display(Name = "End Time")]
            public TimeSpan EndTime { get; set; } = new(17, 0, 0);

            public string[] AvailableDays { get; set; } = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday"];
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            await LoadSpecializationsAsync();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            await LoadSpecializationsAsync();

            var validation = await _registrationService.ValidateRegistrationAsync(
                Input.NationalId,
                Input.Role,
                Input.SpecializationId,
                Input.ConsultationFee,
                Input.StartTime,
                Input.EndTime,
                Input.AvailableDays);
            if (!validation.IsValid)
            {
                ModelState.AddModelError(validation.FieldName ?? string.Empty, validation.ErrorMessage!);
            }

            if (ModelState.IsValid)
            {
                var user = CreateUser();
                user.NationalId = Input.NationalId;
                await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);
                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User created a new account with password.");
                    await _userManager.AddToRoleAsync(user, Input.Role);
                    var userId = await _userManager.GetUserIdAsync(user);

                    await _registrationService.CreateProfileAsync(
                        userId,
                        Input.Role,
                        Input.FirstName,
                        Input.LastName,
                        Input.SpecializationId,
                        Input.ConsultationFee,
                        Input.StartTime,
                        Input.EndTime,
                        Input.AvailableDays);

                    var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                    var callbackUrl = Url.Page(
                        "/Account/ConfirmEmail",
                        pageHandler: null,
                        values: new { area = "Identity", userId = userId, code = code, returnUrl = returnUrl },
                        protocol: Request.Scheme)!;

                    await _emailSender.SendEmailAsync(Input.Email, "Confirm your email",
                        $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

                    if (_userManager.Options.SignIn.RequireConfirmedAccount)
                    {
                        return RedirectToPage("RegisterConfirmation", new { email = Input.Email, returnUrl = returnUrl });
                    }
                    else
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return LocalRedirect(returnUrl);
                    }
                }
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return Page();
        }

        private async Task LoadSpecializationsAsync()
        {
            var specializations = await _registrationService.GetSpecializationsAsync();
            SpecializationOptions = specializations
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToList();
        }

        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}