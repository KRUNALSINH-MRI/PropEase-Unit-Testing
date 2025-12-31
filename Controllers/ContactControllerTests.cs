using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PropEase.Controllers;
using PropEase.Data;
using PropEase.Models;
using System.Linq;
using Xunit;

namespace PropEase.Tests.Controllers
{
    public class ContactControllerTests
    {
        private ApplicationDbContext GetDbContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;

            return new ApplicationDbContext(options);
        }

        // ---------------------------------------------------------
        // 1️⃣ GET Index returns View
        // ---------------------------------------------------------
        [Fact]
        public void Index_Get_ReturnsView()
        {
            var context = GetDbContext("Contact_IndexGet");
            var controller = new ContactController(context);

            var result = controller.Index() as ViewResult;

            Assert.NotNull(result);
        }

        // ---------------------------------------------------------
        // 2️⃣ POST Index returns View if ModelState invalid
        // ---------------------------------------------------------
        [Fact]
        public void Index_Post_InvalidModel_ReturnsView_WithErrorMessage()
        {
            var context = GetDbContext("Contact_InvalidPost");
            var controller = new ContactController(context);

            // ❌ Make ModelState invalid manually
            controller.ModelState.AddModelError("Name", "Required");

            var contactMessage = new ContactMessage(); // invalid model

            var result = controller.Index(contactMessage) as ViewResult;

            Assert.NotNull(result);
            Assert.True(controller.ViewBag.Error != null);
            Assert.Contains("required", controller.ViewBag.Error.ToString(), System.StringComparison.OrdinalIgnoreCase);

            // Ensure nothing saved
            Assert.Empty(context.ContactMessages);
        }

        // ---------------------------------------------------------
        // 3️⃣ POST Index saves message when valid
        // ---------------------------------------------------------
        [Fact]
        public void Index_Post_ValidModel_SavesMessage_AndReturnsView()
        {
            var context = GetDbContext("Contact_ValidPost");
            var controller = new ContactController(context);

            var contactMessage = new ContactMessage
            {
                Name = "Krunal",
                Email = "test@example.com",
                Subject = "Help needed",
                Message = "Hello this is a message"
            };

            var result = controller.Index(contactMessage) as ViewResult;

            Assert.NotNull(result);
            Assert.True(controller.ViewBag.Success != null);
            Assert.Contains("successfully", controller.ViewBag.Success.ToString(), System.StringComparison.OrdinalIgnoreCase);

            // Ensure saved to DB
            var saved = context.ContactMessages.FirstOrDefault();
            Assert.NotNull(saved);
            Assert.Equal("Krunal", saved.Name);
        }
    }
}
