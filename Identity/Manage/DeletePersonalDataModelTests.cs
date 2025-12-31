using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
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
    public class DeletePersonalDataModelTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<SignInManager<ApplicationUser>> _signInManagerMock;
        private readonly Mock<ILogger<DeletePersonalDataModel>> _loggerMock;

        public DeletePersonalDataModelTests()
        {
            // Mock UserManager
            var store = Mock.Of<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(
                store, null, null, null, null, null, null, null, null);

            // Mock SignInManager requires many constructor params
            var contextAccessor = new Mock<IHttpContextAccessor>();
            var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();

            _signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
                _userManagerMock.Object,
                contextAccessor.Object,
                claimsFactory.Object,
                null, null, null, null);

            _loggerMock = new Mock<ILogger<DeletePersonalDataModel>>();
        }

        private DeletePersonalDataModel CreateModel()
        {
            return new DeletePersonalDataModel(
                _userManagerMock.Object,
                _signInManagerMock.Object,
                _loggerMock.Object)
            {
                PageContext = new PageContext()
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        // ================================================================
        // OnGet Tests
        // ================================================================

        [Fact]
        public async Task OnGet_UserNotFound_ReturnsNotFound()
        {
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel();

            var result = await model.OnGet();

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnGet_ValidUser_SetsRequirePassword_AndReturnsPage()
        {
            var user = new ApplicationUser();

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.HasPasswordAsync(user))
                            .ReturnsAsync(true);

            var model = CreateModel();

            var result = await model.OnGet();

            Assert.True(model.RequirePassword);
            Assert.IsType<PageResult>(result);
        }

        // ================================================================
        // OnPostAsync Tests
        // ================================================================

        [Fact]
        public async Task OnPostAsync_UserNotFound_ReturnsNotFound()
        {
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel();

            var result = await model.OnPostAsync();

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnPostAsync_RequiresPassword_IncorrectPassword_ReturnsPageWithModelError()
        {
            var user = new ApplicationUser();
            var model = CreateModel();

            model.Input = new DeletePersonalDataModel.InputModel
            {
                Password = "wrong"
            };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.HasPasswordAsync(user))
                            .ReturnsAsync(true);

            _userManagerMock.Setup(u => u.CheckPasswordAsync(user, "wrong"))
                            .ReturnsAsync(false);

            var result = await model.OnPostAsync();

            Assert.IsType<PageResult>(result);
            Assert.False(model.ModelState.IsValid); // incorrect password adds ModelState error
        }

        [Fact]
        public async Task OnPostAsync_DeleteFails_ThrowsException()
        {
            var user = new ApplicationUser();

            var model = CreateModel();
            model.Input = new DeletePersonalDataModel.InputModel { Password = "pass" };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.HasPasswordAsync(user))
                            .ReturnsAsync(false); // password not required

            _userManagerMock.Setup(u => u.DeleteAsync(user))
                            .ReturnsAsync(IdentityResult.Failed());

            await Assert.ThrowsAsync<InvalidOperationException>(() => model.OnPostAsync());
        }

        [Fact]
        public async Task OnPostAsync_Success_LogsUserOut_AndRedirectsToRoot()
        {
            var user = new ApplicationUser { Id = "123" };

            var model = CreateModel();
            model.Input = new DeletePersonalDataModel.InputModel { Password = "pass" };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.HasPasswordAsync(user))
                            .ReturnsAsync(false); // no password required

            _userManagerMock.Setup(u => u.GetUserIdAsync(user))
                            .ReturnsAsync("123");

            _userManagerMock.Setup(u => u.DeleteAsync(user))
                            .ReturnsAsync(IdentityResult.Success);

            var result = await model.OnPostAsync();

            _signInManagerMock.Verify(s => s.SignOutAsync(), Times.Once);

            var redirect = Assert.IsType<RedirectResult>(result);
            Assert.Equal("~/", redirect.Url);
        }
    }
}
