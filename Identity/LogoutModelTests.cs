using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PropEase.Areas.Identity.Pages.Account;
using PropEase.Models;
using Xunit;

namespace PropEase.Tests.Identity
{
    public class LogoutModelTests
    {
        private LogoutModel GetLogoutModelWithMocks(out Mock<SignInManager<ApplicationUser>> signInManagerMock)
        {
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();

            // Mock UserManager (required for SignInManager constructor)
            var userManagerMock = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);

            // Mock SignInManager
            signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
                userManagerMock.Object,
                Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>(),
                Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
                null, null, null, null);

            var loggerMock = new Mock<ILogger<LogoutModel>>();

            return new LogoutModel(signInManagerMock.Object, loggerMock.Object);
        }

        [Fact]
        public async Task OnPost_WithReturnUrl_ReturnsLocalRedirect()
        {
            var model = GetLogoutModelWithMocks(out var signInManagerMock);

            // Setup SignOutAsync to return completed task
            signInManagerMock.Setup(s => s.SignOutAsync()).Returns(Task.CompletedTask);

            string returnUrl = "/Home/Index";
            var result = await model.OnPost(returnUrl);

            signInManagerMock.Verify(s => s.SignOutAsync(), Times.Once);
            var redirectResult = Assert.IsType<LocalRedirectResult>(result);
            Assert.Equal(returnUrl, redirectResult.Url);
        }

        [Fact]
        public async Task OnPost_WithoutReturnUrl_ReturnsRedirectToPage()
        {
            var model = GetLogoutModelWithMocks(out var signInManagerMock);

            signInManagerMock.Setup(s => s.SignOutAsync()).Returns(Task.CompletedTask);

            var result = await model.OnPost(); // no returnUrl

            signInManagerMock.Verify(s => s.SignOutAsync(), Times.Once);
            Assert.IsType<RedirectToPageResult>(result);
        }
    }
}
