using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Moq;
using PropEase.Areas.Identity.Pages.Account;
using PropEase.Models;
using Xunit;

// Alias to avoid ambiguity with Microsoft.AspNetCore.Mvc.SignInResult
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace PropEase.Tests.Identity
{
    public class LoginModelTests
    {
        private (LoginModel model, Mock<SignInManager<ApplicationUser>> signInManagerMock, Mock<UserManager<ApplicationUser>> userManagerMock)
            GetLoginModelWithMocks()
        {
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();

            // Mock UserManager
            var userManagerMock = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);

            // Provide some users for phone number login
            var users = new List<ApplicationUser>().AsQueryable();
            userManagerMock.Setup(u => u.Users).Returns(users);

            // Mock SignInManager
            var signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
                userManagerMock.Object,
                Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>(),
                Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
                null, null, null, null);

            // External logins return empty
            signInManagerMock.Setup(s => s.GetExternalAuthenticationSchemesAsync())
                             .ReturnsAsync(new List<AuthenticationScheme>());

            // Logger
            var loggerMock = new Mock<ILogger<LoginModel>>();

            var model = new LoginModel(signInManagerMock.Object, userManagerMock.Object, loggerMock.Object);

            // Mock UrlHelper to avoid NullReferenceException on Url.Content
            var urlHelperMock = new Mock<IUrlHelper>();
            urlHelperMock.Setup(u => u.Content(It.IsAny<string>())).Returns<string>(s => s);
            model.Url = urlHelperMock.Object;

            return (model, signInManagerMock, userManagerMock);
        }

        [Fact]
        public async Task OnPostAsync_InvalidModel_ReturnsPage()
        {
            var (model, _, _) = GetLoginModelWithMocks();
            model.Input = new LoginModel.InputModel(); // empty input
            model.ModelState.AddModelError("Email", "Required");

            var result = await model.OnPostAsync();

            var pageResult = Assert.IsType<PageResult>(result);
            Assert.False(model.ModelState.IsValid);
        }

        [Fact]
        public async Task OnPostAsync_InvalidCredentials_ReturnsPageWithError()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginModelWithMocks();

            var user = new ApplicationUser { Email = "test@test.com" };
            userManagerMock.Setup(u => u.FindByEmailAsync("test@test.com")).ReturnsAsync(user);
            signInManagerMock.Setup(s => s.PasswordSignInAsync(user, "wrongpass", false, false))
                             .ReturnsAsync(IdentitySignInResult.Failed);

            model.Input = new LoginModel.InputModel
            {
                Email = "test@test.com",
                Password = "wrongpass",
                RememberMe = false
            };

            var result = await model.OnPostAsync();
            var pageResult = Assert.IsType<PageResult>(result);
            Assert.True(model.ModelState.ContainsKey(string.Empty));
        }

        [Theory]
        [InlineData("Admin", "/Admin/Dashboard")]
        [InlineData("Owner", "/Properties")]
        [InlineData("Client", "/Home/Index")]
        [InlineData("Other", "~/")]
        public async Task OnPostAsync_ValidCredentials_RedirectsByRole(string role, string expectedRedirect)
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginModelWithMocks();

            var user = new ApplicationUser { Email = "user@test.com" };
            userManagerMock.Setup(u => u.FindByEmailAsync("user@test.com")).ReturnsAsync(user);
            signInManagerMock.Setup(s => s.PasswordSignInAsync(user, "Password1!", false, false))
                             .ReturnsAsync(IdentitySignInResult.Success);
            userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { role });

            model.Input = new LoginModel.InputModel
            {
                Email = "user@test.com",
                Password = "Password1!",
                RememberMe = false
            };

            var result = await model.OnPostAsync();
            var redirectResult = Assert.IsType<LocalRedirectResult>(result);
            Assert.Equal(expectedRedirect, redirectResult.Url);
        }

        [Fact]
        public async Task OnPostAsync_LockedOutUser_RedirectsToLockout()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginModelWithMocks();

            var user = new ApplicationUser { Email = "locked@test.com" };
            userManagerMock.Setup(u => u.FindByEmailAsync("locked@test.com")).ReturnsAsync(user);
            signInManagerMock.Setup(s => s.PasswordSignInAsync(user, "Password1!", false, false))
                             .ReturnsAsync(IdentitySignInResult.LockedOut);

            model.Input = new LoginModel.InputModel
            {
                Email = "locked@test.com",
                Password = "Password1!",
                RememberMe = false
            };

            var result = await model.OnPostAsync();
            var redirectResult = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./Lockout", redirectResult.PageName);
        }

        [Fact]
        public async Task OnPostAsync_TwoFactorRequired_RedirectsTo2fa()
        {
            var (model, signInManagerMock, userManagerMock) = GetLoginModelWithMocks();

            var user = new ApplicationUser { Email = "twofa@test.com" };
            userManagerMock.Setup(u => u.FindByEmailAsync("twofa@test.com")).ReturnsAsync(user);
            signInManagerMock.Setup(s => s.PasswordSignInAsync(user, "Password1!", false, false))
                             .ReturnsAsync(IdentitySignInResult.TwoFactorRequired);

            model.Input = new LoginModel.InputModel
            {
                Email = "twofa@test.com",
                Password = "Password1!",
                RememberMe = true
            };

            var result = await model.OnPostAsync();
            var redirectResult = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./LoginWith2fa", redirectResult.PageName);
            Assert.Equal(true, redirectResult.RouteValues["RememberMe"]);
        }

        [Theory]
        [InlineData("", false)]
        [InlineData("user@test.com", true)]
        public void InputModel_EmailValidation(string email, bool expectedValid)
        {
            var model = new LoginModel.InputModel { Email = email, Password = "Password1!" };
            var context = new System.ComponentModel.DataAnnotations.ValidationContext(model) { MemberName = "Email" };
            var result = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateProperty(model.Email, context, result);
            Assert.Equal(expectedValid, isValid);
        }

        [Theory]
        [InlineData("", false)]
        [InlineData("Password1!", true)]
        public void InputModel_PasswordValidation(string password, bool expectedValid)
        {
            var model = new LoginModel.InputModel { Email = "user@test.com", Password = password };
            var context = new System.ComponentModel.DataAnnotations.ValidationContext(model) { MemberName = "Password" };
            var result = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateProperty(model.Password, context, result);
            Assert.Equal(expectedValid, isValid);
        }
    }
}
