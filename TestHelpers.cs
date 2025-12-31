using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PropEase.Data;
using PropEase.Models;
using System;
using System.Security.Claims;

namespace PropEase.Tests.Helpers
{
    public static class TestHelpers
    {
        // ---------------------------------------------------------
        // CREATE IN-MEMORY DATABASE
        // ---------------------------------------------------------
        public static ApplicationDbContext GetInMemoryDbContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: dbName + Guid.NewGuid())
                .Options;

            return new ApplicationDbContext(options);
        }

        // ---------------------------------------------------------
        // CREATE MOCK USERMANAGER WITH A LOGGED-IN USER
        // ---------------------------------------------------------
        public static Mock<UserManager<ApplicationUser>> CreateMockUserManager(ApplicationUser user)
        {
            var store = new Mock<IUserStore<ApplicationUser>>();

            var mock = new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null
            );

            mock.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync(user);

            mock.Setup(x => x.GetUserId(It.IsAny<ClaimsPrincipal>()))
                .Returns(user.Id);

            mock.Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            return mock;
        }

        // ---------------------------------------------------------
        // MOCK HTTP CONTEXT + SIGN IN USER
        // ---------------------------------------------------------
        public static void MockHttpContextWithUser(Controller controller, ApplicationUser user)
        {
            var httpContext = new DefaultHttpContext();

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName)
            };

            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }

        // ---------------------------------------------------------
        // VALID PROPERTY FACTORY (PREVENTS NULL ERRORS)
        // ---------------------------------------------------------
        public static Property CreateValidProperty(int id)
        {
            return new Property
            {
                Id = id,
                Title = "Test Property",
                OwnerId = "owner123",

                // Required fields
                Address = "123 Test Street",
                City = "TestCity",
                State = "TestState",
                ZipCode = "12345",
                Description = "Test Description",
                FurnishType = "Semi-Furnished",
                PropertyType = "Apartment",
                Type = "Rent"
            };
        }
    }
}
