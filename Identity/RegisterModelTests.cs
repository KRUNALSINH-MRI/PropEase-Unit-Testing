using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Moq;
using PropEase.Areas.Identity.Pages.Account;
using PropEase.Models;
using Xunit;

namespace PropEase.Tests.Identity
{
    public class RegisterModelTests
    {
        private (RegisterModel model, Mock<UserManager<ApplicationUser>> userManagerMock) GetRegisterModelWithMocks()
        {
            // Mock IUserEmailStore
            var userStoreMock = new Mock<IUserEmailStore<ApplicationUser>>();
            userStoreMock.Setup(x => x.SetEmailAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), default))
                         .Returns(Task.CompletedTask);

            // Mock UserManager
            var userManagerMock = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);
            userManagerMock.Setup(u => u.SupportsUserEmail).Returns(true);

            // Mock SignInManager (external logins are not used)
            var signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
                userManagerMock.Object,
                Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>(),
                Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
                null, null, null, null);

            // Mock RoleManager
            var roleManagerMock = new Mock<RoleManager<IdentityRole>>(
                Mock.Of<IRoleStore<IdentityRole>>(), null, null, null, null);
            roleManagerMock.Setup(rm => rm.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(true);

            // Mock Logger
            var loggerMock = new Mock<ILogger<RegisterModel>>();

            // Mock EmailSender
            var emailSenderMock = new Mock<IEmailSender>();
            emailSenderMock.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                           .Returns(Task.CompletedTask);

            // Instantiate RegisterModel
            var model = new RegisterModel(userManagerMock.Object,
                                          userStoreMock.Object,
                                          signInManagerMock.Object,
                                          roleManagerMock.Object,
                                          loggerMock.Object,
                                          emailSenderMock.Object);

            return (model, userManagerMock);
        }

        [Fact]
        public async Task OnPostAsync_InvalidModel_ReturnsPage()
        {
            var (model, _) = GetRegisterModelWithMocks();
            model.Input = new RegisterModel.InputModel(); // empty input = invalid
            model.ModelState.AddModelError("Email", "Required");

            var result = await model.OnPostAsync();

            var pageResult = Assert.IsType<PageResult>(result);
            Assert.False(model.ModelState.IsValid);
        }

        [Fact]
        public async Task OnPostAsync_ValidModel_RedirectsAfterRegistration()
        {
            var (model, userManagerMock) = GetRegisterModelWithMocks();

            userManagerMock.Setup(um => um.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
                           .ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(um => um.GetUserIdAsync(It.IsAny<ApplicationUser>()))
                           .ReturnsAsync("123");
            userManagerMock.Setup(um => um.GenerateEmailConfirmationTokenAsync(It.IsAny<ApplicationUser>()))
                           .ReturnsAsync("token");
            userManagerMock.Setup(um => um.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
                           .ReturnsAsync(IdentityResult.Success);

            model.Input = new RegisterModel.InputModel
            {
                Email = "test@test.com",
                Password = "Password1!",
                ConfirmPassword = "Password1!",
                FullName = "Test User",
                PhoneNumber = "+911234567890",
                Role = "Admin"
            };

            var result = await model.OnPostAsync();

            var redirectResult = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("Register", redirectResult.PageName);
        }

        [Theory]
        [InlineData("plainemail", false)]
        [InlineData("test@test.com", true)]
        public void InputModel_EmailValidation(string email, bool expectedValid)
        {
            var model = new RegisterModel.InputModel { Email = email };
            var context = new ValidationContext(model) { MemberName = "Email" };
            var result = new List<ValidationResult>();
            var isValid = Validator.TryValidateProperty(model.Email, context, result);
            Assert.Equal(expectedValid, isValid);
        }

        [Theory]
        [InlineData("short", false)]
        [InlineData("longenoughpassword", true)]
        public void InputModel_PasswordValidation(string password, bool expectedValid)
        {
            var model = new RegisterModel.InputModel { Password = password, ConfirmPassword = password };
            var context = new ValidationContext(model) { MemberName = "Password" };
            var result = new List<ValidationResult>();
            var isValid = Validator.TryValidateProperty(model.Password, context, result);
            Assert.Equal(expectedValid, isValid);
        }

        [Theory]
        [InlineData("", false)]
        [InlineData("1234567890", true)]
        public void InputModel_PhoneNumberValidation(string phone, bool expectedValid)
        {
            var model = new RegisterModel.InputModel { PhoneNumber = phone };
            var context = new ValidationContext(model) { MemberName = "PhoneNumber" };
            var result = new List<ValidationResult>();
            var isValid = Validator.TryValidateProperty(model.PhoneNumber, context, result);
            Assert.Equal(expectedValid, isValid);
        }

        [Fact]
        public void InputModel_ConfirmPasswordMismatch_IsInvalid()
        {
            var model = new RegisterModel.InputModel
            {
                Password = "Password1!",
                ConfirmPassword = "Password2!"
            };

            var context = new ValidationContext(model);
            var results = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(model, context, results, true);

            Assert.False(isValid);
            Assert.Contains(results, r => r.ErrorMessage.Contains("do not match"));
        }
    }
}
