using System;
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
    public class Disable2faModelTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<ILogger<Disable2faModel>> _loggerMock;

        public Disable2faModelTests()
        {
            var store = Mock.Of<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(store, null, null, null, null, null, null, null, null);
            _loggerMock = new Mock<ILogger<Disable2faModel>>();
        }

        private Disable2faModel CreateModel()
        {
            return new Disable2faModel(_userManagerMock.Object, _loggerMock.Object)
            {
                PageContext = new PageContext()
                {
                    HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext()
                }
            };
        }

        // --------------------------------------------------------------------
        // OnGet Tests
        // --------------------------------------------------------------------

        [Fact]
        public async Task OnGet_UserNotFound_ReturnsNotFound()
        {
            // Arrange
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel();

            // Act
            var result = await model.OnGet();

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnGet_2FANotEnabled_ThrowsException()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.GetTwoFactorEnabledAsync(user))
                            .ReturnsAsync(false);

            var model = CreateModel();

            // Act + Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => model.OnGet());
        }

        [Fact]
        public async Task OnGet_ValidUser_ReturnsPage()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.GetTwoFactorEnabledAsync(user))
                            .ReturnsAsync(true);

            var model = CreateModel();

            // Act
            var result = await model.OnGet();

            // Assert
            Assert.IsType<PageResult>(result);
        }

        // --------------------------------------------------------------------
        // OnPostAsync Tests
        // --------------------------------------------------------------------

        [Fact]
        public async Task OnPostAsync_UserNotFound_ReturnsNotFound()
        {
            // Arrange
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel();

            // Act
            var result = await model.OnPostAsync();

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnPostAsync_DisableFails_ThrowsException()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.SetTwoFactorEnabledAsync(user, false))
                            .ReturnsAsync(IdentityResult.Failed());

            var model = CreateModel();

            // Act + Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => model.OnPostAsync());
        }

        [Fact]
        public async Task OnPostAsync_Success_RedirectsToTwoFactorPage()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(u => u.GetUserId(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .Returns("123");

            _userManagerMock.Setup(u => u.SetTwoFactorEnabledAsync(user, false))
                            .ReturnsAsync(IdentityResult.Success);

            var model = CreateModel();

            // Act
            var result = await model.OnPostAsync();

            // Assert
            var redirect = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./TwoFactorAuthentication", redirect.PageName);
            Assert.Contains("disabled", model.StatusMessage);
        }
    }
}
