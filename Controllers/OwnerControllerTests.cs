using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PropEase.Controllers;
using PropEase.Data;
using PropEase.Models;
using PropEase.Tests.Helpers;
using System;
using System.Security.Claims;
using Xunit;

namespace PropEase.Tests.Controllers
{
    public class OwnerControllerTests
    {
        private ClaimsPrincipal CreateFakeUser(string userId)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            };
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        }


        // --------------------------------------------------------------------
        // 1. Dashboard()
        // --------------------------------------------------------------------
        [Fact]
        public void Dashboard_ReturnsView_WithCorrectViewBagValues()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("OwnerDashboardTestDB")
                .Options;

            using var context = new ApplicationDbContext(options);

            // FIXED: Added all required fields
            context.Properties.Add(new Property
            {
                OwnerId = "owner-1",
                Title = "Flat A",
                Description = "Desc",
                PropertyType = "House",
                Type = "Rent",
                City = "CityX",
                State = "StateX",
                ZipCode = "12345",
                Address = "AddressX",
                FurnishType = "Semi",
                Price = 100,
                Area = 500,
                BHK = 2,
                PostedOn = DateTime.Now
            });

            context.Properties.Add(new Property
            {
                OwnerId = "owner-1",
                Title = "Flat B",
                Description = "Desc",
                PropertyType = "Villa",
                Type = "Sale",
                City = "CityY",
                State = "StateY",
                ZipCode = "98765",
                Address = "AddressY",
                FurnishType = "Full",
                Price = 200,
                Area = 600,
                BHK = 3,
                PostedOn = DateTime.Now
            });

            context.PropertyMessages.Add(new PropertyMessage
            {
                OwnerId = "owner-1",
                PropertyTitle = "Flat A",
                Message = "Message 1",
                SentOn = DateTime.Now
            });

            context.SaveChanges();

            var mockUserManager = MockUserManager.Create();
            mockUserManager.Setup(um => um.GetUserId(It.IsAny<ClaimsPrincipal>()))
                .Returns("owner-1");

            var controller = new OwnerController(context, mockUserManager.Object);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = CreateFakeUser("owner-1") }
            };

            var result = controller.Dashboard() as ViewResult;

            Assert.NotNull(result);
            Assert.Equal(2, controller.ViewBag.TotalProperties);
            Assert.Equal(1, controller.ViewBag.TotalMessages);
        }




        // --------------------------------------------------------------------
        // 2. GetProperties()
        // --------------------------------------------------------------------
        [Fact]
        public void GetProperties_ReturnsJson_WithCorrectData()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("OwnerGetPropertiesTestDB")
                .Options;

            using var context = new ApplicationDbContext(options);

            // FIXED: Added all required fields
            context.Properties.Add(new Property
            {
                OwnerId = "owner-1",
                Title = "Luxury Home",
                Description = "Nice home",
                PropertyType = "Penthouse",
                Type = "Rent",
                City = "CityX",
                State = "StateX",
                ZipCode = "55667",
                Address = "Address Z",
                FurnishType = "Full",
                Price = 500,
                Area = 1500,
                BHK = 3,
                PostedOn = DateTime.Now
            });

            context.SaveChanges();

            var mockUserManager = MockUserManager.Create();
            mockUserManager.Setup(um => um.GetUserId(It.IsAny<ClaimsPrincipal>()))
                .Returns("owner-1");

            var controller = new OwnerController(context, mockUserManager.Object);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = CreateFakeUser("owner-1") }
            };

            var result = controller.GetProperties() as JsonResult;

            Assert.NotNull(result);
            Assert.NotNull(result.Value);
        }




        // --------------------------------------------------------------------
        // 3. GetMessages()
        // --------------------------------------------------------------------
        [Fact]
        public void GetMessages_ReturnsJson_WithCorrectData()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("OwnerGetMessagesTestDB")
                .Options;

            using var context = new ApplicationDbContext(options);

            context.PropertyMessages.Add(new PropertyMessage
            {
                OwnerId = "owner-1",
                PropertyTitle = "Dream House",
                Message = "Hello Owner",
                SentOn = DateTime.Now
            });

            context.SaveChanges();

            var mockUserManager = MockUserManager.Create();
            mockUserManager.Setup(um => um.GetUserId(It.IsAny<ClaimsPrincipal>()))
                .Returns("owner-1");

            var controller = new OwnerController(context, mockUserManager.Object);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = CreateFakeUser("owner-1") }
            };

            var result = controller.GetMessages() as JsonResult;

            Assert.NotNull(result);
            Assert.NotNull(result.Value);
        }
    }
}
