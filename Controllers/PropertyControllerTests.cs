using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using PropEase.Controllers;
using PropEase.Data;
using PropEase.Models;
using PropEase.Tests.Helpers;
using Xunit;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace PropEase.Tests.Controllers
{
    public class PropertiesControllerTests
    {
        private PropertiesController GetController(ApplicationDbContext context, string role = "Admin")
        {
            var userManager = MockUserManager.Create();

            userManager.Setup(x => x.GetUserId(It.IsAny<ClaimsPrincipal>()))
                       .Returns("test_user_id");

            // Fake identity setup
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "test_user_id"),
                new Claim(ClaimTypes.Role, role)
            }, "mock"));

            var controller = new PropertiesController(context, userManager.Object);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            return controller;
        }

        // --------------------- DETAILS --------------------------

        [Fact]
        public async Task Details_ReturnsNotFound_WhenIdNull()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            var result = await controller.Details(null);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Details_ReturnsNotFound_WhenPropertyNotFound()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            var result = await controller.Details(999);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Details_ReturnsView_WhenPropertyFound()
        {
            var context = InMemoryDbContextFactory.Create();

            var property = new Property
            {
                Title = "Test",
                Description = "DESC",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "0000",
                PropertyType = "House",
                Type = "Sale",
                BHK = 2,
                Area = 500,
                FurnishType = "Furnished"
            };
            context.Properties.Add(property);
            context.SaveChanges();

            var controller = GetController(context);

            var result = await controller.Details(property.Id);

            Assert.IsType<ViewResult>(result);
        }

        // --------------------- GET CREATE --------------------------

        [Fact]
        public void Create_Get_ReturnsView()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            var result = controller.Create();

            Assert.IsType<ViewResult>(result);
        }

        // --------------------- POST CREATE --------------------------

        [Fact]
        public async Task Create_Post_ReturnsView_WhenImageMissing()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            var p = new Property
            {
                Title = "T",
                Description = "D",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "10000",
                PropertyType = "Flat",
                Type = "Sale",
                BHK = 1,
                Area = 200,
                FurnishType = "Semi"
            };

            var result = await controller.Create(p, null);

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Create_Post_AddsProperty_WhenValid()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            // Fake image file
            var fakeImage = new FormFile(new MemoryStream(new byte[10]), 0, 10, "ImageFile", "test.jpg");

            var p = new Property
            {
                Title = "Home",
                Description = "D",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "10000",
                PropertyType = "Flat",
                Type = "Sale",
                BHK = 1,
                Area = 200,
                FurnishType = "Semi"
            };

            var result = await controller.Create(p, fakeImage);

            Assert.Equal(1, context.Properties.Count());
            Assert.IsType<RedirectToActionResult>(result);
        }

        // --------------------- GET EDIT --------------------------

        [Fact]
        public async Task Edit_Get_ReturnsView_WhenPropertyFound()
        {
            var context = InMemoryDbContextFactory.Create();

            var p = new Property
            {
                Title = "House",
                Description = "D",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "11111",
                PropertyType = "Villa",
                Type = "Sale",
                BHK = 3,
                Area = 600,
                FurnishType = "Unfurnished"
            };

            context.Properties.Add(p);
            context.SaveChanges();

            var controller = GetController(context);

            var result = await controller.Edit(p.Id);

            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task Edit_Get_ReturnsNotFound_WhenMissing()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            var result = await controller.Edit(999);

            Assert.IsType<NotFoundResult>(result);
        }

        // --------------------- POST EDIT --------------------------

        [Fact]
        public async Task Edit_Post_ReturnsNotFound_WhenIdMismatch()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            var p = new Property { Id = 2 };

            var result = await controller.Edit(1, p, null);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_Post_UpdatesProperty_WhenValid()
        {
            var context = InMemoryDbContextFactory.Create();

            var p = new Property
            {
                Title = "Org",
                Description = "D",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "00000",
                PropertyType = "House",
                Type = "Sale",
                BHK = 1,
                Area = 300,
                FurnishType = "Semi"
            };
            context.Properties.Add(p);
            context.SaveChanges();

            var controller = GetController(context);

            p.Title = "Updated";

            var result = await controller.Edit(p.Id, p, null);

            Assert.Equal("Updated", context.Properties.First().Title);
            Assert.IsType<RedirectToActionResult>(result);
        }

        // --------------------- DELETE --------------------------

        [Fact]
        public async Task Delete_Get_ReturnsNotFound_WhenMissing()
        {
            var context = InMemoryDbContextFactory.Create();
            var controller = GetController(context);

            var result = await controller.Delete(55);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Delete_Get_ReturnsView_WhenExists()
        {
            var context = InMemoryDbContextFactory.Create();

            var p = new Property
            {
                Title = "Home",
                Description = "D",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "00000",
                PropertyType = "House",
                Type = "Sale",
                BHK = 1,
                Area = 300,
                FurnishType = "Semi"
            };

            context.Properties.Add(p);
            context.SaveChanges();

            var controller = GetController(context);

            var result = await controller.Delete(p.Id);

            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task DeleteConfirmed_RemovesProperty()
        {
            var context = InMemoryDbContextFactory.Create();

            var p = new Property
            {
                Title = "Flat",
                Description = "D",
                Address = "A",
                City = "C",
                State = "S",
                ZipCode = "00000",
                PropertyType = "Flat",
                Type = "Sale",
                BHK = 1,
                Area = 300,
                FurnishType = "Semi"
            };

            context.Properties.Add(p);
            context.SaveChanges();

            var controller = GetController(context);

            await controller.DeleteConfirmed(p.Id);

            Assert.Empty(context.Properties);
        }
    }
}
