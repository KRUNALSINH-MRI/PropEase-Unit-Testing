using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PropEase.Controllers;
using PropEase.Data;
using PropEase.Models;
using PropEase.Tests.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace PropEase.Tests.Controllers
{
    public class AdminControllerTests
    {
        private ApplicationDbContext GetDbContext()
        {
            return InMemoryDbContextFactory.Create();
        }

        // 🔥 Helper method to create a fake UserManager
        private Mock<UserManager<ApplicationUser>> GetMockUserManager()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            return new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null
            );
        }

        // 🔥 Helper method to create controller
        private AdminController GetController(ApplicationDbContext ctx, Mock<UserManager<ApplicationUser>> mockUM)
        {
            return new AdminController(ctx, mockUM.Object);
        }


        // -----------------------------------------------------------
        // 1️⃣ DASHBOARD TEST
        // -----------------------------------------------------------
        [Fact]
        public void Dashboard_ReturnsView_WithValidViewBags()
        {
            var ctx = GetDbContext();
            var mockUM = GetMockUserManager();

            // Seed data
            ctx.Properties.Add(new Property
            {
                Title = "Test",
                Description = "Desc",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "00000",
                PropertyType = "House",
                Type = "Rent",
                BHK = 1,
                Area = 200,
                FurnishType = "Furnished"
            });
            ctx.ContactMessages.Add(new ContactMessage { Name = "A", Email = "a@test.com", Subject = "sub", Message = "msg" });
            ctx.SaveChanges();

            // Fake users
            var appUsers = new List<ApplicationUser>
            {
                new ApplicationUser { Id="1", FullName="Owner1", Email="o1@test.com" },
                new ApplicationUser { Id="2", FullName="Client1", Email="c1@test.com" }
            }.AsQueryable();

            mockUM.Setup(u => u.Users).Returns(appUsers);

            mockUM.Setup(u => u.GetUsersInRoleAsync("Owner"))
                .ReturnsAsync(appUsers.Where(u => u.FullName.Contains("Owner")).ToList());

            mockUM.Setup(u => u.GetUsersInRoleAsync("Client"))
                .ReturnsAsync(appUsers.Where(u => u.FullName.Contains("Client")).ToList());

            var controller = GetController(ctx, mockUM);

            var result = controller.Dashboard() as ViewResult;

            Assert.NotNull(result);
            Assert.NotNull(controller.ViewBag.TotalUsers);
            Assert.NotNull(controller.ViewBag.TotalProperties);
            Assert.NotNull(controller.ViewBag.TotalOwners);
            Assert.NotNull(controller.ViewBag.TotalClients);
            Assert.NotNull(controller.ViewBag.TotalMessages);
        }


        // -----------------------------------------------------------
        // 2️⃣ GET USERS TEST
        // -----------------------------------------------------------
        [Fact]
        public void GetUsers_ReturnsJsonList()
        {
            var ctx = GetDbContext();
            var mockUM = GetMockUserManager();

            var users = new List<ApplicationUser>
            {
                new ApplicationUser { Id="1", FullName="User1", Email="u1@test.com", PhoneNumber = "123" }
            }.AsQueryable();

            mockUM.Setup(u => u.Users).Returns(users);

            var controller = GetController(ctx, mockUM);

            var result = controller.GetUsers() as JsonResult;

            Assert.NotNull(result);
            Assert.Single((IEnumerable<object>)result.Value);
        }


        // -----------------------------------------------------------
        // 3️⃣ GET OWNERS TEST
        // -----------------------------------------------------------
        [Fact]
        public void GetOwners_ReturnsJsonList()
        {
            var ctx = GetDbContext();
            var mockUM = GetMockUserManager();

            var owners = new List<ApplicationUser>
            {
                new ApplicationUser { Id="11", FullName="Owner1", Email="owner@test.com", PhoneNumber="999" }
            };

            mockUM.Setup(u => u.GetUsersInRoleAsync("Owner"))
                .ReturnsAsync(owners);

            var controller = GetController(ctx, mockUM);

            var result = controller.GetOwners() as JsonResult;

            Assert.NotNull(result);
            Assert.Single((IEnumerable<object>)result.Value);
        }


        // -----------------------------------------------------------
        // 4️⃣ GET PROPERTIES TEST
        // -----------------------------------------------------------
        [Fact]
        public void GetProperties_ReturnsJsonList()
        {
            var ctx = GetDbContext();

            var owner = new ApplicationUser { Id = "123", FullName = "Owner One", Email = "o@test.com" };
            ctx.Users.Add(owner);

            ctx.Properties.Add(new Property
            {
                Title = "Test House",
                Description = "Desc",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "00000",
                PropertyType = "House",
                Type = "Sale",
                BHK = 3,
                Area = 1500,
                Owner = owner,
                FurnishType = "Semi"
            });

            ctx.SaveChanges();

            var mockUM = GetMockUserManager();
            var controller = GetController(ctx, mockUM);

            var result = controller.GetProperties() as JsonResult;

            Assert.NotNull(result);
            Assert.Single((IEnumerable<object>)result.Value);
        }


        // -----------------------------------------------------------
        // 5️⃣ GET MESSAGES TEST
        // -----------------------------------------------------------
        [Fact]
        public void GetMessages_ReturnsJsonList()
        {
            var ctx = GetDbContext();
            var mockUM = GetMockUserManager();

            ctx.ContactMessages.Add(new ContactMessage
            {
                Name = "A",
                Email = "a@test.com",
                Subject = "Hello",
                Message = "Hi",
                CreatedAt = DateTime.Now
            });

            ctx.SaveChanges();

            var controller = GetController(ctx, mockUM);

            var result = controller.GetMessages() as JsonResult;

            Assert.NotNull(result);
            Assert.Single((IEnumerable<object>)result.Value);
        }
    }
}
