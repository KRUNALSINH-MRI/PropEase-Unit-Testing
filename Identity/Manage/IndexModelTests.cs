using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using PropEase.Areas.Identity.Pages.Account.Manage;
using PropEase.Models;
using Xunit;

namespace PropEase.Tests.Identity.Manage
{
    public class IndexModelTests
    {
        // --------------------------
        // Helper: Fake ClaimsPrincipal
        // --------------------------
        private ClaimsPrincipal CreateFakeUser(string userId)
        {
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            }, "test");

            return new ClaimsPrincipal(identity);
        }

        // --------------------------
        // Helper: UserManager Mock
        // --------------------------
        private Mock<UserManager<ApplicationUser>> GetUserManagerMock()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();

            return new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null);
        }

        // --------------------------
        // Helper: SignInManager Mock
        // --------------------------
        private Mock<SignInManager<ApplicationUser>> GetSignInManagerMock(
            Mock<UserManager<ApplicationUser>> userManager)
        {
            var context = new Mock<HttpContext>();
            var claims = CreateFakeUser("123");
            context.Setup(x => x.User).Returns(claims);

            var accessor = new Mock<IHttpContextAccessor>();
            accessor.Setup(x => x.HttpContext).Returns(context.Object);

            return new Mock<SignInManager<ApplicationUser>>(
                userManager.Object,
                accessor.Object,
                new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>().Object,
                null, null, null, null
            );
        }

        // --------------------------
        // Helper: Create IndexModel
        // --------------------------
        private IndexModel CreateModel(
            Mock<UserManager<ApplicationUser>> userManager,
            Mock<SignInManager<ApplicationUser>> signInManager,
            ClaimsPrincipal user)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.User = user;

            var model = new IndexModel(
                userManager.Object,
                signInManager.Object
            )
            {
                PageContext = new PageContext { HttpContext = httpContext },
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
            };

            return model;
        }

        // ===================================================================
        // TEST 1: GET — loads page when user exists
        // ===================================================================
        [Fact]
        public async Task OnGetAsync_UserExists_ReturnsPage()
        {
            var userManager = GetUserManagerMock();
            var signInManager = GetSignInManagerMock(userManager);

            var fakeUser = new ApplicationUser { Id = "123", PhoneNumber = "99999" };

            userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync(fakeUser);

            userManager.Setup(x => x.GetUserNameAsync(fakeUser))
                .ReturnsAsync("test@example.com");

            userManager.Setup(x => x.GetPhoneNumberAsync(fakeUser))
                .ReturnsAsync("99999");

            var model = CreateModel(userManager, signInManager, CreateFakeUser("123"));

            var result = await model.OnGetAsync();

            Assert.IsType<PageResult>(result);
            Assert.Equal("test@example.com", model.Username);
            Assert.Equal("99999", model.Input.PhoneNumber);
        }

        // ===================================================================
        // TEST 2: GET — user not found → NotFound()
        // ===================================================================
        [Fact]
        public async Task OnGetAsync_UserNull_ReturnsNotFound()
        {
            var userManager = GetUserManagerMock();
            var signInManager = GetSignInManagerMock(userManager);

            userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync((ApplicationUser)null);

            var model = CreateModel(userManager, signInManager, CreateFakeUser("123"));

            var result = await model.OnGetAsync();

            Assert.IsType<NotFoundObjectResult>(result);
        }

        // ===================================================================
        // TEST 3: POST — invalid model → redisplay Page()
        // ===================================================================
        [Fact]
        public async Task OnPostAsync_InvalidModel_ReturnsPage()
        {
            var userManager = GetUserManagerMock();
            var signInManager = GetSignInManagerMock(userManager);

            var fakeUser = new ApplicationUser { Id = "123" };

            userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync(fakeUser);

            var model = CreateModel(userManager, signInManager, CreateFakeUser("123"));
            model.ModelState.AddModelError("PhoneNumber", "Required");

            var result = await model.OnPostAsync();

            Assert.IsType<PageResult>(result);
        }

        // ===================================================================
        // TEST 4: POST — successful phone update
        // ===================================================================
        [Fact]
        public async Task OnPostAsync_PhoneUpdated_Success_ReturnsRedirect()
        {
            var userManager = GetUserManagerMock();
            var signInManager = GetSignInManagerMock(userManager);

            var fakeUser = new ApplicationUser { Id = "123" };

            userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync(fakeUser);

            userManager.Setup(x => x.GetPhoneNumberAsync(fakeUser))
                .ReturnsAsync("00000");

            userManager.Setup(x => x.SetPhoneNumberAsync(fakeUser, "12345"))
                .ReturnsAsync(IdentityResult.Success);

            var model = CreateModel(userManager, signInManager, CreateFakeUser("123"));
            model.Input = new IndexModel.InputModel { PhoneNumber = "12345" };

            var result = await model.OnPostAsync();

            Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("Your profile has been updated", model.StatusMessage);

            userManager.Verify(x => x.SetPhoneNumberAsync(fakeUser, "12345"), Times.Once);
            signInManager.Verify(x => x.RefreshSignInAsync(fakeUser), Times.Once);
        }

        // ===================================================================
        // TEST 5: POST — SetPhoneNumberAsync fails
        // ===================================================================
        [Fact]
        public async Task OnPostAsync_SetPhoneFails_ShowsErrorAndRedirects()
        {
            var userManager = GetUserManagerMock();
            var signInManager = GetSignInManagerMock(userManager);

            var fakeUser = new ApplicationUser { Id = "123" };

            userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync(fakeUser);

            userManager.Setup(x => x.GetPhoneNumberAsync(fakeUser))
                .ReturnsAsync("00000");

            userManager.Setup(x => x.SetPhoneNumberAsync(fakeUser, "12345"))
                .ReturnsAsync(IdentityResult.Failed());

            var model = CreateModel(userManager, signInManager, CreateFakeUser("123"));
            model.Input = new IndexModel.InputModel { PhoneNumber = "12345" };

            var result = await model.OnPostAsync();

            Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("Unexpected error when trying to set phone number.", model.StatusMessage);
        }
    }
}
