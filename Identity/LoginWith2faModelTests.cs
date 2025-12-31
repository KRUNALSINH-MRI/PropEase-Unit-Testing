using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Moq;
using PropEase.Areas.Identity.Pages.Account;
using PropEase.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
// Alias for Identity SignInResult to avoid ambiguity
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace PropEase.Tests.Identity
{
    public class LoginWith2faModelTests
    {
        private (LoginWith2faModel model, Mock<SignInManager<ApplicationUser>> signInManagerMock, Mock<UserManager<ApplicationUser>> userManagerMock)
            GetLoginWith2faModelWithMocks()
        {
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();

            var userManagerMock = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);

            var signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
                userManagerMock.Object,
                Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>(),
                Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
                null, null, null, null);

            var loggerMock = new Mock<ILogger<LoginWith2faModel>>();

            var model = new LoginWith2faModel(signInManagerMock.Object, userManagerMock.Object, loggerMock.Object);

            // Mock UrlHelper to avoid NullReferenceException
            var urlHelperMock = new Mock<IUrlHelper>();
            urlHelperMock.Setup(u => u.Content(It.IsAny<string>())).Returns("/");
            model.Url = urlHelperMock.Object;

            return (model, signInManagerMock, userManagerMock);
        }

        [Fact]
        public async Task OnPostAsync_InvalidModel_ReturnsPage()
        {
            var (model, _, _) = GetLoginWith2faModelWithMocks();
            model.Input = new LoginWith2faModel.InputModel(); // missing 2FA code
            model.ModelState.AddModelError("TwoFactorCode", "Required");

            var result = await model.OnPostAsync(false);

            var pageResult = Assert.IsType<PageResult>(result);
            Assert.False(model.ModelState.IsValid);
        }

        [Fact]
        public async Task OnPostAsync_Successful2faLogin_Redirects()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginWith2faModelWithMocks();

            var user = new ApplicationUser { Id = "123" };
            signInManagerMock.Setup(s => s.GetTwoFactorAuthenticationUserAsync())
                             .ReturnsAsync(user);
            signInManagerMock.Setup(s => s.TwoFactorAuthenticatorSignInAsync("123456", false, false))
                             .ReturnsAsync(IdentitySignInResult.Success);
            userManagerMock.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync("123");

            model.Input = new LoginWith2faModel.InputModel
            {
                TwoFactorCode = "123456",
                RememberMachine = false
            };

            var result = await model.OnPostAsync(false);

            var redirectResult = Assert.IsType<LocalRedirectResult>(result);
            Assert.Equal("/", redirectResult.Url);
        }

        [Fact]
        public async Task OnPostAsync_LockedOutUser_RedirectsToLockout()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginWith2faModelWithMocks();

            var user = new ApplicationUser { Id = "123" };
            signInManagerMock.Setup(s => s.GetTwoFactorAuthenticationUserAsync())
                             .ReturnsAsync(user);
            signInManagerMock.Setup(s => s.TwoFactorAuthenticatorSignInAsync("123456", false, false))
                             .ReturnsAsync(IdentitySignInResult.LockedOut);
            userManagerMock.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync("123");

            model.Input = new LoginWith2faModel.InputModel
            {
                TwoFactorCode = "123456",
                RememberMachine = false
            };

            var result = await model.OnPostAsync(false);

            var redirectResult = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./Lockout", redirectResult.PageName);
        }

        [Fact]
        public async Task OnPostAsync_InvalidCode_ReturnsPageWithError()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginWith2faModelWithMocks();

            var user = new ApplicationUser { Id = "123" };
            signInManagerMock.Setup(s => s.GetTwoFactorAuthenticationUserAsync())
                             .ReturnsAsync(user);
            signInManagerMock.Setup(s => s.TwoFactorAuthenticatorSignInAsync("123456", false, false))
                             .ReturnsAsync(IdentitySignInResult.Failed);
            userManagerMock.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync("123");

            model.Input = new LoginWith2faModel.InputModel
            {
                TwoFactorCode = "123456",
                RememberMachine = false
            };

            var result = await model.OnPostAsync(false);

            var pageResult = Assert.IsType<PageResult>(result);
            Assert.True(model.ModelState.ContainsKey(string.Empty));
        }

        [Theory]
        [InlineData("12345", false)] // too short
        [InlineData("123456", true)]
        [InlineData("1234567", true)]
        [InlineData("12345678", false)] // too long
        public void InputModel_TwoFactorCodeValidation(string code, bool expectedValid)
        {
            var model = new LoginWith2faModel.InputModel { TwoFactorCode = code };
            var context = new System.ComponentModel.DataAnnotations.ValidationContext(model) { MemberName = "TwoFactorCode" };
            var result = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateProperty(model.TwoFactorCode, context, result);
            Assert.Equal(expectedValid, isValid);
        }
    }
}
