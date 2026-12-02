using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using InstaLike.Web.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mocha.Mediator;

namespace InstaLike.Web.Accounts
{
    public sealed class AccountController : Controller
    {
        private readonly ISender _dispatcher;

        public AccountController(ISender dispatcher)
        {
            _dispatcher = dispatcher;
        }

        [AllowAnonymous]
        public IActionResult Login(string returnUrl)
        {
            var model = new LoginModel()
            {
                ReturnUrl = returnUrl
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginModel model)
        {
            if (ModelState.IsValid)
            {
                var authenticationResult = await _dispatcher.SendAsync(new LogInCommand(model.Username, model.Password));
                if (authenticationResult.IsFailure)
                {
                    ModelState.AddModelErrors(authenticationResult.Error);
                }
                else
                {
                    var (memberID, securityStamp) = authenticationResult.Value;
                    await SignInMemberAsync(memberID, securityStamp, model.RememberMe);

                    return Url.IsLocalUrl(model.ReturnUrl)
                        ? LocalRedirect(model.ReturnUrl)
                        : RedirectToAction("Index", "Home");
                }
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await _dispatcher.SendAsync(new LogOutCommand(User.GetAccountID()));

            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        public async Task<IActionResult> Settings()
        {
            var email = await _dispatcher.QueryAsync(new AccountEmailQuery(User.GetAccountID()));
            var model = new AccountSettingsModel()
            {
                ChangeEmail = new ChangeEmailModel() { Email = email }
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeEmail([Bind(Prefix = nameof(AccountSettingsModel.ChangeEmail))] ChangeEmailModel changeEmail)
        {
            if (ModelState.IsValid)
            {
                var result = await _dispatcher.SendAsync(new ChangeEmailCommand(User.GetAccountID(), changeEmail.Email));
                if (result.IsSuccess)
                {
                    TempData["SettingsMessage"] = "Your e-mail address has been changed.";
                    return RedirectToAction(nameof(Settings));
                }

                ModelState.AddModelErrors(result.Error);
            }

            return View(nameof(Settings), new AccountSettingsModel() { ChangeEmail = changeEmail });
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = nameof(AccountSettingsModel.ChangePassword))] ChangePasswordModel changePassword)
        {
            var email = await _dispatcher.QueryAsync(new AccountEmailQuery(User.GetAccountID()));
            if (ModelState.IsValid)
            {
                var result = await _dispatcher.SendAsync(new ChangePasswordCommand(User.GetAccountID(), changePassword.CurrentPassword, changePassword.NewPassword));
                if (result.IsSuccess)
                {
                    var currentLogin = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    await SignInMemberAsync(User.GetIdentifier(), result.Value, currentLogin.Properties?.IsPersistent ?? false);

                    TempData["SettingsMessage"] = "Your password has been changed.";
                    return RedirectToAction(nameof(Settings));
                }

                ModelState.AddModelErrors(result.Error);
            }

            return View(nameof(Settings), new AccountSettingsModel()
            {
                ChangeEmail = new ChangeEmailModel() { Email = email },
                ChangePassword = changePassword
            });
        }

        /// <summary>
        /// Issues the login cookie of the member, with the security stamp their account has now.
        /// </summary>
        private async Task SignInMemberAsync(Guid memberID, Guid securityStamp, bool isPersistent)
        {
            var memberIdentity = new ClaimsIdentity(
                GetMemberClaims(memberID, securityStamp),
                CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(memberIdentity),
                new AuthenticationProperties()
                {
                    IsPersistent = isPersistent
                });
        }

        private static IEnumerable<Claim> GetMemberClaims(Guid memberID, Guid securityStamp)
        {
            return new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, memberID.ToString(), ClaimValueTypes.String),
                new Claim(SecurityStampValidator.ClaimType, securityStamp.ToString(), ClaimValueTypes.String)
            };
        }
    }
}
