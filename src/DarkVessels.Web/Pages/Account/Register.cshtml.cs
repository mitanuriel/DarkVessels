using System.ComponentModel.DataAnnotations;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Account;

[AllowAnonymous]
public sealed class RegisterModel(
    DemoRegistrationPolicy demoRegistrationPolicy,
    DemoAccountRegistrationService demoAccountRegistrationService,
    SignInManager<ApplicationUser> signInManager) : PageModel
{
    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    public IActionResult OnGet()
    {
        return CanRegister()
            ? Page()
            : NotFound();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!CanRegister())
        {
            return NotFound();
        }

        ModelState.Clear();
        NormaliseInput();
        TryValidateModel(Input, nameof(Input));
        ValidateDisplayName();
        if (!ModelState.IsValid)
        {
            ClearSensitiveInput();
            return Page();
        }

        var registration = await demoAccountRegistrationService.RegisterAsync(
            new DemoAccountRegistrationRequest(Input.UserId, Input.DisplayName, Input.Password),
            cancellationToken);
        if (!registration.IsSuccessful)
        {
            AddSafeRegistrationErrors(registration.Errors);
            ClearSensitiveInput();
            return Page();
        }

        await signInManager.SignInAsync(registration.User!, isPersistent: Input.RememberMe);
        return RedirectToPage("/Selections/New");
    }

    private bool CanRegister() => demoRegistrationPolicy.IsEnabled && User.Identity?.IsAuthenticated != true;

    private void NormaliseInput()
    {
        Input.UserId = Input.UserId.Trim();
        Input.DisplayName = Input.DisplayName.Trim();
    }

    private void ValidateDisplayName()
    {
        if (string.IsNullOrWhiteSpace(Input.DisplayName))
        {
            ModelState.AddModelError("Input.DisplayName", "Display name is required.");
        }
    }

    private void AddSafeRegistrationErrors(IEnumerable<IdentityError> errors)
    {
        foreach (var error in errors)
        {
            if (string.Equals(error.Code, "DuplicateUserName", StringComparison.Ordinal))
            {
                ModelState.AddModelError("Input.UserId", "This user ID is already in use.");
                continue;
            }

            if (error.Code.StartsWith("Password", StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    "Input.Password",
                    "Choose a password that meets the listed requirements.");
                continue;
            }

            ModelState.AddModelError(string.Empty, "The demo account could not be created. Please try again.");
        }
    }

    private void ClearSensitiveInput()
    {
        Input.Password = string.Empty;
        Input.ConfirmPassword = string.Empty;
        ModelState.SetModelValue("Input.Password", ValueProviderResult.None);
        ModelState.SetModelValue("Input.ConfirmPassword", ValueProviderResult.None);
    }

    public sealed class RegisterInput
    {
        [Required]
        [StringLength(64, MinimumLength = 3)]
        [RegularExpression(
            "^[a-zA-Z0-9._-]+$",
            ErrorMessage = "User ID may use letters, numbers, dots, hyphens, and underscores only.")]
        [Display(Name = "User ID")]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(80)]
        [Display(Name = "Display name")]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 12)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "Keep me signed in on this device")]
        public bool RememberMe { get; set; }
    }
}
