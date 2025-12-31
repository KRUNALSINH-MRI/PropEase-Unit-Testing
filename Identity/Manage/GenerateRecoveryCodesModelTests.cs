using System;
using System.Linq;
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
    public class GenerateRecoveryCodesModelTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<ILogger<GenerateRecoveryCodesModel>> _loggerMock;

        public GenerateRecoveryCodesModelTests()
        {
            var store = Mock.Of<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(store, null, null, null, null, null, null, null, null);
            _loggerMock = new Mock<ILogger<GenerateRecoveryCodesModel>>();
        }

        private GenerateRecoveryCodesModel CreateModel()
        {
            return new GenerateRecoveryCodesModel(_userManagerMock.Object, _loggerMock.Object)
            {
                PageContext = new PageContext()
                {
                    HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext()
                }
            };
        }

        // --------------------------------------------------------------------
        // OnGetAsync Tests
        // --------------------------------------------------------------------

        [Fact]
        public async Task OnGetAsync_UserNotFound_ReturnsNotFound()
        {
            // Arrange
            _userManagerMock.Setup(x => x.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel();

            // Act
            var result = await model.OnGetAsync();

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnGetAsync_2FADisabled_ThrowsError()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(x => x.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(x => x.GetTwoFactorEnabledAsync(user))
                            .ReturnsAsync(false);

            var model = CreateModel();

            // Act + Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => model.OnGetAsync());
        }

        [Fact]
        public async Task OnGetAsync_ValidUser_ReturnsPage()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(x => x.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(x => x.GetTwoFactorEnabledAsync(user))
                            .ReturnsAsync(true);

            var model = CreateModel();

            // Act
            var result = await model.OnGetAsync();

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
            _userManagerMock.Setup(x => x.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel();

            // Act
            var result = await model.OnPostAsync();

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task OnPostAsync_2FADisabled_ThrowsException()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(x => x.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(x => x.GetTwoFactorEnabledAsync(user))
                            .ReturnsAsync(false);

            var model = CreateModel();

            // Act + Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => model.OnPostAsync());
        }

        [Fact]
        public async Task OnPostAsync_Valid_ReturnsRedirectToShowRecoveryCodes()
        {
            // Arrange
            var user = new ApplicationUser { Id = "123" };

            _userManagerMock.Setup(x => x.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            _userManagerMock.Setup(x => x.GetTwoFactorEnabledAsync(user))
                            .ReturnsAsync(true);

            _userManagerMock.Setup(x => x.GetUserIdAsync(user))
                            .ReturnsAsync("123");

            _userManagerMock.Setup(x => x.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))
                            .ReturnsAsync(new[] { "AAA", "BBB", "CCC" });

            var model = CreateModel();

            // Act
            var result = await model.OnPostAsync();

            // Assert
            var redirect = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("./ShowRecoveryCodes", redirect.PageName);
            Assert.Equal(3, model.RecoveryCodes.Length);
        }
    }
}
