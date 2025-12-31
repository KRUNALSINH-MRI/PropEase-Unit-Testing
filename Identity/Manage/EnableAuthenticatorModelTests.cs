using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Moq;
using PropEase.Areas.Identity.Pages.Account.Manage;
using PropEase.Models;
using Xunit;

namespace PropEase.Tests.Identity.Manage
{
    public class EnableAuthenticatorModelTests
    {
        private Mock<UserManager<ApplicationUser>> GetUserManagerMock()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            return new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null);
        }

        private EnableAuthenticatorModel CreateModel(Mock<UserManager<ApplicationUser>> userManagerMock)
        {
            var httpContext = new DefaultHttpContext();
            var model = new EnableAuthenticatorModel(
                userManagerMock.Object,
                new Mock<ILogger<EnableAuthenticatorModel>>().Object,
                UrlEncoder.Default
            )
            {
                PageContext = new PageContext { HttpContext = httpContext },
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
            };

            return model;
        }

        [Fact]
        public async Task OnGetAsync_UserNull_ReturnsNotFound()
        {
            // Arrange
            var userManager = GetUserManagerMock();
            userManager.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                       .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel(userManager);

            // Act
            var result = await model.OnGetAsync();

            // Assert
            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Contains("Unable to load user", notFound.Value.ToString());
        }

        [Fact]
        public async Task OnGetAsync_LoadsSharedKeyAndQrCode_WhenKeyMissing_ResetsAndLoads()
        {
            // Arrange
            var userManager = GetUserManagerMock();
            var user = new ApplicationUser { Id = "u1", Email = "me@example.com" };

            // First call to GetAuthenticatorKeyAsync returns null -> ResetAuthenticatorKeyAsync should be called
            userManager.SetupSequence(u => u.GetAuthenticatorKeyAsync(user))
                .ReturnsAsync((string)null)    // first time (causes reset)
                .ReturnsAsync("ABCDEFGH");    // after reset

            userManager.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            userManager.Setup(u => u.ResetAuthenticatorKeyAsync(user))
                .ReturnsAsync(IdentityResult.Success);

            userManager.Setup(u => u.GetEmailAsync(user))
                .ReturnsAsync("me@example.com");

            var model = CreateModel(userManager);

            // Act
            var result = await model.OnGetAsync();

            // Assert
            Assert.IsType<PageResult>(result);

            // SharedKey: "ABCD EFGH" -> lowercased => "abcd efgh"
            Assert.Equal("abcd efgh", model.SharedKey);

            // AuthenticatorUri should contain the raw unformatted key and encoded issuer/email parts
            Assert.Contains("ABCDEFGH", model.AuthenticatorUri, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(UrlEncoder.Default.Encode("me@example.com"), model.AuthenticatorUri, StringComparison.OrdinalIgnoreCase);

            // verify ResetAuthenticatorKeyAsync called (because first returned null)
            userManager.Verify(u => u.ResetAuthenticatorKeyAsync(user), Times.Once);
        }

        [Fact]
        public async Task OnPostAsync_UserNull_ReturnsNotFound()
        {
            // Arrange
            var userManager = GetUserManagerMock();
            userManager.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                       .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel(userManager);
            model.Input = new EnableAuthenticatorModel.InputModel { Code = "123456" };

            // Act
            var result = await model.OnPostAsync();

            // Assert
            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Contains("Unable to load user", notFound.Value.ToString());
        }

        [Fact]
        public async Task OnPostAsync_InvalidModel_ReturnsPage_AndReloadsSharedKey()
        {
            // Arrange
            var userManager = GetUserManagerMock();
            var user = new ApplicationUser { Id = "u2", Email = "a@b.com" };

            userManager.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                       .ReturnsAsync(user);
            userManager.Setup(u => u.GetAuthenticatorKeyAsync(user)).ReturnsAsync("ABCDEFGH");
            userManager.Setup(u => u.GetEmailAsync(user)).ReturnsAsync("a@b.com");

            var model = CreateModel(userManager);
            model.Input = new EnableAuthenticatorModel.InputModel { Code = "" }; // invalid (required)
            model.ModelState.AddModelError("Input.Code", "Required"); // simulate invalid model

            // Act
            var result = await model.OnPostAsync();

            // Assert
            Assert.IsType<PageResult>(result);

            // Confirm LoadSharedKeyAndQrCodeAsync ran by checking SharedKey/AuthUri values
            Assert.Equal("abcd efgh", model.SharedKey);
            Assert.Contains("ABCDEFGH", model.AuthenticatorUri, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task OnPostAsync_InvalidVerificationCode_AddsModelError_AndReloadsSharedKey()
        {
            // Arrange
            var userManager = GetUserManagerMock();
            var user = new ApplicationUser { Id = "u3", Email = "user@ex.com" };

            userManager.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            // ensure LoadSharedKey loads when called
            userManager.Setup(u => u.GetAuthenticatorKeyAsync(user)).ReturnsAsync("ABCDEFGH");
            userManager.Setup(u => u.GetEmailAsync(user)).ReturnsAsync("user@ex.com");

            // Verification fails
            userManager.Setup(u => u.VerifyTwoFactorTokenAsync(user, It.IsAny<string>(), "654321"))
                .ReturnsAsync(false);

            var model = CreateModel(userManager);
            model.Input = new EnableAuthenticatorModel.InputModel { Code = "654321" };

            // Act
            var result = await model.OnPostAsync();

            // Assert: returns Page and has model error on Input.Code
            Assert.IsType<PageResult>(result);
            Assert.True(model.ModelState.ContainsKey("Input.Code"));
            Assert.Equal("Verification code is invalid.", model.ModelState["Input.Code"].Errors[0].ErrorMessage);

            // SharedKey/AuthUri reloaded
            Assert.Equal("abcd efgh", model.SharedKey);
            Assert.Contains("ABCDEFGH", model.AuthenticatorUri, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task OnPostAsync_Success_AndGeneratesNewRecoveryCodes_RedirectsToShowRecoveryCodes()
        {
            // Arrange
            var userManager = GetUserManagerMock();
            var user = new ApplicationUser { Id = "u4", Email = "rc@ex.com" };

            userManager.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            // verify token ok
            userManager.Setup(u => u.VerifyTwoFactorTokenAsync(user, It.IsAny<string>(), "111111"))
                .ReturnsAsync(true);

            // enable 2fa
            userManager.Setup(u => u.SetTwoFactorEnabledAsync(user, true))
                .ReturnsAsync(IdentityResult.Success);

            // no recovery codes left
            userManager.Setup(u => u.CountRecoveryCodesAsync(user))
                .ReturnsAsync(0);

            // generate some recovery codes
            var newCodes = new[] { "r1", "r2", "r3" };
            userManager.Setup(u => u.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))
                .ReturnsAsync(newCodes);

            userManager.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync("u4");

            var model = CreateModel(userManager);
            model.Input = new EnableAuthenticatorModel.InputModel { Code = "111111" };

            // Act
            var result = await model.OnPostAsync();

            // Assert
            var redirect = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./ShowRecoveryCodes", redirect.PageName);

            // RecoveryCodes property should be populated
            Assert.NotNull(model.RecoveryCodes);
            Assert.Equal(newCodes.Length, model.RecoveryCodes.Length);
            Assert.Equal(newCodes, model.RecoveryCodes);
        }

        [Fact]
        public async Task OnPostAsync_Success_WithExistingRecoveryCodes_RedirectsToTwoFactorAuthentication()
        {
            // Arrange
            var userManager = GetUserManagerMock();
            var user = new ApplicationUser { Id = "u5", Email = "x@ex.com" };

            userManager.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            userManager.Setup(u => u.VerifyTwoFactorTokenAsync(user, It.IsAny<string>(), "222222"))
                .ReturnsAsync(true);

            userManager.Setup(u => u.SetTwoFactorEnabledAsync(user, true))
                .ReturnsAsync(IdentityResult.Success);

            // has existing recovery codes > 0
            userManager.Setup(u => u.CountRecoveryCodesAsync(user))
                .ReturnsAsync(5);

            var model = CreateModel(userManager);
            model.Input = new EnableAuthenticatorModel.InputModel { Code = "222222" };

            // Act
            var result = await model.OnPostAsync();

            // Assert
            var redirect = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./TwoFactorAuthentication", redirect.PageName);
        }
    }
}
