using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PropEase.Areas.Identity.Pages.Account.Manage;
using PropEase.Models;
using Xunit;

namespace PropEase.Tests.Identity.Manage
{
    public class DownloadPersonalDataModelTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<ILogger<DownloadPersonalDataModel>> _loggerMock;

        public DownloadPersonalDataModelTests()
        {
            // Minimal store for UserManager
            var store = Mock.Of<IUserStore<ApplicationUser>>();

            _userManagerMock = new Mock<UserManager<ApplicationUser>>(
                store, null, null, null, null, null, null, null, null);

            _loggerMock = new Mock<ILogger<DownloadPersonalDataModel>>();
        }

        private DownloadPersonalDataModel CreateModel()
        {
            return new DownloadPersonalDataModel(
                _userManagerMock.Object,
                _loggerMock.Object)
            {
                PageContext = new Microsoft.AspNetCore.Mvc.RazorPages.PageContext()
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        // --------------------------------------------------------------
        // GET Tests
        // --------------------------------------------------------------

        [Fact]
        public void OnGet_Always_ReturnsNotFound()
        {
            var model = CreateModel();

            var result = model.OnGet();

            Assert.IsType<NotFoundResult>(result);
        }

        // --------------------------------------------------------------
        // POST Tests
        // --------------------------------------------------------------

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
        public async Task OnPostAsync_ReturnsJsonFile_WithPersonalData_ExternalLogins_AndAuthenticatorKey()
        {
            // -------------------------
            // Fake user
            // -------------------------
            var user = new ApplicationUser
            {
                Email = "test@example.com"
            };

            // Mark Email property as [PersonalData] using the attribute defined in Identity
            typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.Email))?.CustomAttributes.ToList();

            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                            .ReturnsAsync(user);

            // External logins
            _userManagerMock.Setup(u => u.GetLoginsAsync(user))
                            .ReturnsAsync(new List<UserLoginInfo>
                            {
                                new UserLoginInfo("Google", "GOOGLE_KEY", "Google"),
                                new UserLoginInfo("Facebook", "FB_KEY", "Facebook")
                            });

            // Authenticator key
            _userManagerMock.Setup(u => u.GetAuthenticatorKeyAsync(user))
                            .ReturnsAsync("AUTH_KEY_123");

            _userManagerMock.Setup(u => u.GetUserIdAsync(user))
                            .ReturnsAsync("USER123");

            var model = CreateModel();

            // -------------------------
            // Act
            // -------------------------
            var result = await model.OnPostAsync();

            // -------------------------
            // Validate response
            // -------------------------
            var fileResult = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/json", fileResult.ContentType);

            // Validate Content-Disposition header
            Assert.True(model.Response.Headers.ContainsKey("Content-Disposition"));
            Assert.Single(model.Response.Headers["Content-Disposition"]);

            // Fix Contains ambiguity using StringComparison
            var headerValue = model.Response.Headers["Content-Disposition"].ToString();
            Assert.Contains("PersonalData.json", headerValue, StringComparison.OrdinalIgnoreCase);

            // Deserialize JSON
            var json = JsonSerializer.Deserialize<Dictionary<string, string>>(fileResult.FileContents);

            Assert.NotNull(json);

            // Personal data
            Assert.True(json.ContainsKey("Email"));
            Assert.Equal("test@example.com", json["Email"]);

            // External logins
            Assert.True(json.ContainsKey("Google external login provider key"));
            Assert.True(json.ContainsKey("Facebook external login provider key"));
            Assert.Equal("GOOGLE_KEY", json["Google external login provider key"]);
            Assert.Equal("FB_KEY", json["Facebook external login provider key"]);

            // Authenticator key
            Assert.True(json.ContainsKey("Authenticator Key"));
            Assert.Equal("AUTH_KEY_123", json["Authenticator Key"]);
        }
    }
}
