using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PropEase.Controllers;
using PropEase.Data;
using PropEase.Models;
using PropEase.Tests.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace PropEase.Tests.Controllers
{
    public class FavoritesControllerTests
    {
        // ----------------------------------------------------------
        // Helper: Create Controller with Mock User
        // ----------------------------------------------------------
        private FavoritesController CreateController(ApplicationDbContext db)
        {
            var user = new ApplicationUser
            {
                Id = "user123",
                UserName = "testuser@test.com"
            };

            var mockUserManager = TestHelpers.CreateMockUserManager(user);

            var controller = new FavoritesController(db, mockUserManager.Object);

            TestHelpers.MockHttpContextWithUser(controller, user);

            return controller;
        }

        // ----------------------------------------------------------
        // TEST 1: Add Favorite (Toggle from Null → Add)
        // ----------------------------------------------------------
        [Fact]
        public async Task ToggleFavorite_AddsFavorite_WhenNotExists()
        {
            var db = TestHelpers.GetInMemoryDbContext("Fav_AddTest");
            db.Properties.Add(TestHelpers.CreateValidProperty(10));
            db.SaveChanges();

            var controller = CreateController(db);

            var result = await controller.ToggleFavorite(10);

            var saved = db.Favorites.FirstOrDefault();

            Assert.NotNull(saved);
            Assert.Equal("user123", saved.UserId);
            Assert.Equal(10, saved.PropertyId);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal("Properties", redirect.ControllerName);
        }

        // ----------------------------------------------------------
        // TEST 2: Remove Favorite (Toggle from Exists → Remove)
        // ----------------------------------------------------------
        [Fact]
        public async Task ToggleFavorite_RemovesFavorite_WhenExists()
        {
            var db = TestHelpers.GetInMemoryDbContext("Fav_RemoveTest");

            db.Properties.Add(TestHelpers.CreateValidProperty(20));
            db.Favorites.Add(new Favorite { PropertyId = 20, UserId = "user123" });
            db.SaveChanges();

            var controller = CreateController(db);

            var result = await controller.ToggleFavorite(20);

            Assert.False(db.Favorites.Any(), "Favorite should be removed");

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal("Properties", redirect.ControllerName);
        }

        // ----------------------------------------------------------
        // TEST 3: Redirects to provided returnUrl when valid
        // ----------------------------------------------------------
        [Fact]
        public async Task ToggleFavorite_RedirectsToReturnUrl_WhenProvided()
        {
            var db = TestHelpers.GetInMemoryDbContext("Fav_ReturnUrl");

            db.Properties.Add(TestHelpers.CreateValidProperty(30));
            db.SaveChanges();

            var controller = CreateController(db);

            // Mock UrlHelper so Url.IsLocalUrl(...) returns true
            var mockUrl = new Mock<IUrlHelper>();
            mockUrl.Setup(u => u.IsLocalUrl("/wishlist")).Returns(true);
            controller.Url = mockUrl.Object;

            var result = await controller.ToggleFavorite(30, "/wishlist");

            var redirect = Assert.IsType<RedirectResult>(result);
            Assert.Equal("/wishlist", redirect.Url);
        }

        // ----------------------------------------------------------
        // TEST 4: MyFavorites returns view with correct favorites
        // ----------------------------------------------------------
        [Fact]
        public async Task MyFavorites_ReturnsUserFavorites()
        {
            var db = TestHelpers.GetInMemoryDbContext("Fav_List");

            db.Properties.Add(TestHelpers.CreateValidProperty(99));
            db.Favorites.Add(new Favorite { PropertyId = 99, UserId = "user123" });
            db.SaveChanges();

            var controller = CreateController(db);

            var result = await controller.MyFavorites() as ViewResult;

            Assert.NotNull(result);

            var model = Assert.IsAssignableFrom<List<Favorite>>(result.Model);
            Assert.Single(model);
            Assert.Equal(99, model[0].PropertyId);
        }
    }
}
