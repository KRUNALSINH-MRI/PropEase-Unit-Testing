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

namespace PropEase.Tests.Identity
{
    public class LoginWithRecoveryCodeModelTests
    {
        private (LoginWithRecoveryCodeModel model, Mock<SignInManager<ApplicationUser>> signInManagerMock, Mock<UserManager<ApplicationUser>> userManagerMock)
            GetLoginWithRecoveryCodeModelWithMocks()
        {
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();

            var userManagerMock = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);

            var signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
                userManagerMock.Object,
                Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>(),
                Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
                null, null, null, null);

            var loggerMock = new Mock<ILogger<LoginWithRecoveryCodeModel>>();

            var model = new LoginWithRecoveryCodeModel(signInManagerMock.Object, userManagerMock.Object, loggerMock.Object);

            // Mock UrlHelper to avoid NullReferenceException
            var urlHelperMock = new Mock<IUrlHelper>();
            urlHelperMock.Setup(u => u.Content(It.IsAny<string>())).Returns("/");
            model.Url = urlHelperMock.Object;

            return (model, signInManagerMock, userManagerMock);
        }

        [Fact]
        public async Task OnPostAsync_InvalidModel_ReturnsPage()
        {
            var (model, _, _) = GetLoginWithRecoveryCodeModelWithMocks();
            model.Input = new LoginWithRecoveryCodeModel.InputModel(); // empty recovery code
            model.ModelState.AddModelError("RecoveryCode", "Required");

            var result = await model.OnPostAsync();

            var pageResult = Assert.IsType<PageResult>(result);
            Assert.False(model.ModelState.IsValid);
        }

        [Fact]
        public async Task OnPostAsync_SuccessfulRecoveryCode_Redirects()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginWithRecoveryCodeModelWithMocks();

            var user = new ApplicationUser { Id = "123" };
            signInManagerMock.Setup(s => s.GetTwoFactorAuthenticationUserAsync())
                             .ReturnsAsync(user);
            signInManagerMock.Setup(s => s.TwoFactorRecoveryCodeSignInAsync("RECOVERY123"))
                             .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
            userManagerMock.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync("123");

            model.Input = new LoginWithRecoveryCodeModel.InputModel
            {
                RecoveryCode = "RECOVERY123"
            };

            var result = await model.OnPostAsync();

            var redirectResult = Assert.IsType<LocalRedirectResult>(result);
            Assert.Equal("/", redirectResult.Url);
        }

        [Fact]
        public async Task OnPostAsync_LockedOutUser_RedirectsToLockout()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginWithRecoveryCodeModelWithMocks();

            var user = new ApplicationUser { Id = "123" };
            signInManagerMock.Setup(s => s.GetTwoFactorAuthenticationUserAsync())
                             .ReturnsAsync(user);
            signInManagerMock.Setup(s => s.TwoFactorRecoveryCodeSignInAsync("RECOVERY123"))
                             .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.LockedOut);
            userManagerMock.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync("123");

            model.Input = new LoginWithRecoveryCodeModel.InputModel
            {
                RecoveryCode = "RECOVERY123"
            };

            var result = await model.OnPostAsync();

            var redirectResult = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./Lockout", redirectResult.PageName);
        }

        [Fact]
        public async Task OnPostAsync_InvalidRecoveryCode_ReturnsPageWithError()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginWithRecoveryCodeModelWithMocks();

            var user = new ApplicationUser { Id = "123" };
            signInManagerMock.Setup(s => s.GetTwoFactorAuthenticationUserAsync())
                             .ReturnsAsync(user);
            signInManagerMock.Setup(s => s.TwoFactorRecoveryCodeSignInAsync("WRONGCODE"))
                             .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);
            userManagerMock.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync("123");

            model.Input = new LoginWithRecoveryCodeModel.InputModel
            {
                RecoveryCode = "WRONGCODE"
            };

            var result = await model.OnPostAsync();

            var pageResult = Assert.IsType<PageResult>(result);
            Assert.True(model.ModelState.ContainsKey(string.Empty));
        }
    }
}
