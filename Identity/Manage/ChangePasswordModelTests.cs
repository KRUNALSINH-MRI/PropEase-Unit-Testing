using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Moq;
using PropEase.Areas.Identity.Pages.Account.Manage;
using PropEase.Models;
using Xunit;

namespace PropEase.Tests.Identity.Manage
{
    public class ChangePasswordModelTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<SignInManager<ApplicationUser>> _signInManagerMock;
        private readonly Mock<ILogger<ChangePasswordModel>> _loggerMock;

        public ChangePasswordModelTests()
        {
            _userManagerMock = MockUserManager();
            _signInManagerMock = MockSignInManager(_userManagerMock);
            _loggerMock = new Mock<ILogger<ChangePasswordModel>>();
        }

        private static Mock<UserManager<ApplicationUser>> MockUserManager()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            return new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null);
        }

        private static Mock<SignInManager<ApplicationUser>> MockSignInManager(Mock<UserManager<ApplicationUser>> userManager)
        {
            var contextAccessor = new Mock<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
            var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();

            return new Mock<SignInManager<ApplicationUser>>(
                userManager.Object,
                contextAccessor.Object,
                claimsFactory.Object,
                null,
                null,
                null,
                null
            );
        }

        private ChangePasswordModel CreateModel()
        {
            return new ChangePasswordModel(
                _userManagerMock.Object,
                _signInManagerMock.Object,
                _loggerMock.Object
            );
        }

        // ---------------------------------------------------------
        // ---------------------- TESTS ----------------------------
        // ---------------------------------------------------------

        [Fact]
        public async Task OnGetAsync_UserExistsAndHasPassword_ReturnsPage()
        {
            var model = CreateModel();

            var user = new ApplicationUser();
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.HasPasswordAsync(user))
                .ReturnsAsync(true);

            var result = await model.OnGetAsync();

            Assert.IsType<PageResult>(result);
        }

        [Fact]
        public async Task OnGetAsync_UserNotFound_ReturnsNotFound()
        {
            var model = CreateModel();

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync((ApplicationUser)null);

            var result = await model.OnGetAsync();

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnGetAsync_UserHasNoPassword_RedirectsToSetPassword()
        {
            var model = CreateModel();

            var user = new ApplicationUser();
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.HasPasswordAsync(user))
                .ReturnsAsync(false);

            var result = await model.OnGetAsync();

            var redirect = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./SetPassword", redirect.PageName);
        }

        [Fact]
        public async Task OnPostAsync_InvalidModel_ReturnsPage()
        {
            var model = CreateModel();

            model.ModelState.AddModelError("Test", "Error");

            var result = await model.OnPostAsync();

            Assert.IsType<PageResult>(result);
        }

        [Fact]
        public async Task OnPostAsync_UserNotFound_ReturnsNotFound()
        {
            var model = CreateModel();

            model.Input = new ChangePasswordModel.InputModel
            {
                OldPassword = "oldpass",
                NewPassword = "newpassword",
                ConfirmPassword = "newpassword"
            };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync((ApplicationUser)null);

            var result = await model.OnPostAsync();

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnPostAsync_ChangePasswordFails_ReturnsPage()
        {
            var model = CreateModel();

            model.Input = new ChangePasswordModel.InputModel
            {
                OldPassword = "oldpass",
                NewPassword = "newpassword",
                ConfirmPassword = "newpassword"
            };

            var user = new ApplicationUser();

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.ChangePasswordAsync(user, "oldpass", "newpassword"))
                .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Fail" }));

            var result = await model.OnPostAsync();

            Assert.IsType<PageResult>(result);
            Assert.True(model.ModelState.ErrorCount > 0);
        }

        [Fact]
        public async Task OnPostAsync_Success_RefreshSignInAndRedirects()
        {
            var model = CreateModel();

            model.Input = new ChangePasswordModel.InputModel
            {
                OldPassword = "oldpass",
                NewPassword = "newpassword",
                ConfirmPassword = "newpassword"
            };

            var user = new ApplicationUser();

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.ChangePasswordAsync(user, "oldpass", "newpassword"))
                .ReturnsAsync(IdentityResult.Success);

            var result = await model.OnPostAsync();

            _signInManagerMock.Verify(s => s.RefreshSignInAsync(user), Times.Once);

            var redirect = Assert.IsType<RedirectToPageResult>(result);
            Assert.Null(redirect.PageName); // same page
            Assert.Equal("Your password has been changed.", model.StatusMessage);
        }
    }
}