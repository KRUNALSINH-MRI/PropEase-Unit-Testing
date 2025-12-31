using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PropEase.Controllers;
using PropEase.Data;
using PropEase.Models;
using PropEase.Tests.Helpers;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace PropEase.Tests.Controllers
{
    public class MessagesControllerTests
    {
        private ApplicationDbContext GetDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: "MessagesControllerTestDB_" + Guid.NewGuid())
                .Options;

            return new ApplicationDbContext(options);
        }

        private Mock<UserManager<ApplicationUser>> GetMockUserManager()
        {
            var mock = MockUserManager.Create();
            mock.Setup(m => m.GetUserId(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
                .Returns("test-user-id");
            return mock;
        }

        // Helper to create a valid property with all required fields
        private Property CreateValidProperty(int id, string title, string ownerId)
        {
            return new Property
            {
                Id = id,
                Title = title,
                OwnerId = ownerId,

                // REQUIRED FIELDS
                Address = "Test Address",
                City = "TestCity",
                State = "TS",
                ZipCode = "123456",
                Description = "Good property",
                FurnishType = "Semi",
                PropertyType = "House",
                Type = "Sale",
                Price = 100000,
                Area = 1200
            };
        }

        // -------------------------------
        // GET: ContactOwner
        // -------------------------------
        [Fact]
        public async Task ContactOwner_ReturnsView_WithModel_WhenPropertyExists()
        {
            // Arrange
            var db = GetDbContext();
            db.Properties.Add(CreateValidProperty(1, "Test Property", "owner123"));
            db.SaveChanges();

            var userManager = GetMockUserManager();
            var controller = new MessagesController(db, userManager.Object);

            // Act
            var result = await controller.ContactOwner(1) as ViewResult;

            // Assert
            Assert.NotNull(result);
            var model = Assert.IsType<PropertyMessage>(result.Model);
            Assert.Equal(1, model.PropertyId);
            Assert.Equal("Test Property", model.PropertyTitle);
            Assert.Equal("owner123", model.OwnerId);
        }

        // -------------------------------
        // GET: ContactOwner (Property Not Found)
        // -------------------------------
        [Fact]
        public async Task ContactOwner_ReturnsNotFound_WhenPropertyDoesNotExist()
        {
            // Arrange
            var db = GetDbContext();
            var userManager = GetMockUserManager();
            var controller = new MessagesController(db, userManager.Object);

            // Act
            var result = await controller.ContactOwner(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        // -------------------------------
        // POST: ContactOwner (Valid Model)
        // -------------------------------
        [Fact]
        public async Task ContactOwner_Post_ValidModel_SavesMessage_AndReturnsView()
        {
            // Arrange
            var db = GetDbContext();
            db.Properties.Add(CreateValidProperty(10, "Luxury Villa", "ownerXYZ"));
            db.SaveChanges();

            var userManager = GetMockUserManager();
            var controller = new MessagesController(db, userManager.Object);

            var message = new PropertyMessage
            {
                PropertyId = 10,
                Message = "Hello, I am interested!"
            };

            // Act
            var result = await controller.ContactOwner(message) as ViewResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Your message has been sent to the owner!", result.ViewData["Success"]);

            var saved = db.PropertyMessages.FirstOrDefault();
            Assert.NotNull(saved);
            Assert.Equal("test-user-id", saved.SenderId);
            Assert.Equal("Luxury Villa", saved.PropertyTitle);
        }

        // -------------------------------
        // POST: ContactOwner (Invalid Model)
        // -------------------------------
        [Fact]
        public async Task ContactOwner_Post_InvalidModel_ReturnsView_WithErrors()
        {
            // Arrange
            var db = GetDbContext();
            var userManager = GetMockUserManager();
            var controller = new MessagesController(db, userManager.Object);

            controller.ModelState.AddModelError("Message", "Required");

            var message = new PropertyMessage
            {
                PropertyId = 20
            };

            // Act
            var result = await controller.ContactOwner(message) as ViewResult;

            // Assert
            Assert.NotNull(result);
            Assert.IsType<PropertyMessage>(result.Model);
            Assert.True(controller.ModelState.ErrorCount > 0);
        }
    }
}
