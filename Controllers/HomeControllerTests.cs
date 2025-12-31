using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PropEase.Controllers;
using PropEase.Data;
using PropEase.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace PropEase.Tests.Controllers
{
    public class HomeControllerTests
    {
        private ApplicationDbContext GetDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: System.Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private HomeController GetController(ApplicationDbContext context)
        {
            var logger = new LoggerFactory().CreateLogger<HomeController>();
            return new HomeController(logger, context);
        }

        // ---------------------------------------------
        // Test: Privacy page returns view
        // ---------------------------------------------
        [Fact]
        public void Privacy_ReturnsView()
        {
            var ctx = GetDbContext();
            var controller = GetController(ctx);

            var result = controller.Privacy();

            Assert.IsType<ViewResult>(result);
        }

        // ---------------------------------------------
        // Test: Error page returns view with model
        // ---------------------------------------------
        [Fact]
        public void Error_ReturnsView_WithModel()
        {
            var ctx = GetDbContext();
            var controller = GetController(ctx);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var result = controller.Error() as ViewResult;

            Assert.NotNull(result);
            Assert.IsType<ErrorViewModel>(result.Model);

            var model = result.Model as ErrorViewModel;
            Assert.False(string.IsNullOrEmpty(model.RequestId));
        }

        // ---------------------------------------------
        // Test: Index returns all properties
        // ---------------------------------------------
        [Fact]
        public async Task Index_ReturnsAllProperties()
        {
            var ctx = GetDbContext();

            ctx.Properties.Add(new Property
            {
                Title = "A",
                Description = "D",
                PropertyType = "P",
                Address = "X",
                City = "City1",
                State = "S",
                ZipCode = "000000",
                BHK = 2,
                Area = 500,
                FurnishType = "Full",
                Price = 5000,
                Type = "Rent"
            });

            ctx.Properties.Add(new Property
            {
                Title = "B",
                Description = "D",
                PropertyType = "P",
                Address = "Y",
                City = "City2",
                State = "S",
                ZipCode = "000000",
                BHK = 3,
                Area = 700,
                FurnishType = "Full",
                Price = 12000,
                Type = "Sale"
            });

            await ctx.SaveChangesAsync();

            var controller = GetController(ctx);

            var result = await controller.Index(null, null, null, null, null) as ViewResult;

            Assert.NotNull(result);

            var list = Assert.IsAssignableFrom<IEnumerable<Property>>(result.Model);
            Assert.Equal(2, list.Count());
        }

        // ---------------------------------------------
        // Test: Index filters by City
        // ---------------------------------------------
        [Fact]
        public async Task Index_FilterByCity_ReturnsCorrectResults()
        {
            var ctx = GetDbContext();

            ctx.Properties.AddRange(
                new Property
                {
                    Title = "A",
                    Description = "D",
                    PropertyType = "P",
                    Address = "X",
                    City = "Mumbai",
                    State = "S",
                    ZipCode = "111111",
                    BHK = 1,
                    Area = 400,
                    FurnishType = "Semi",
                    Price = 10000,
                    Type = "Rent"
                },
                new Property
                {
                    Title = "B",
                    Description = "D",
                    PropertyType = "P",
                    Address = "Y",
                    City = "Delhi",
                    State = "S",
                    ZipCode = "111111",
                    BHK = 2,
                    Area = 800,
                    FurnishType = "Full",
                    Price = 20000,
                    Type = "Sale"
                }
            );

            await ctx.SaveChangesAsync();
            var controller = GetController(ctx);

            var result = await controller.Index("Mumbai", null, null, null, null) as ViewResult;

            var list = Assert.IsAssignableFrom<IEnumerable<Property>>(result.Model);

            Assert.Single(list);
            Assert.Equal("Mumbai", list.First().City);
        }

        // ---------------------------------------------
        // Test: Index filters by Type
        // ---------------------------------------------
        [Fact]
        public async Task Index_FilterByType_ReturnsCorrectResults()
        {
            var ctx = GetDbContext();

            ctx.Properties.AddRange(
                new Property
                {
                    Title = "A",
                    Description = "D",
                    PropertyType = "P",
                    Address = "X",
                    City = "City",
                    State = "S",
                    ZipCode = "111111",
                    BHK = 1,
                    Area = 400,
                    FurnishType = "Semi",
                    Price = 5000,
                    Type = "Rent"
                },
                new Property
                {
                    Title = "B",
                    Description = "D",
                    PropertyType = "P",
                    Address = "Y",
                    City = "City",
                    State = "S",
                    ZipCode = "111111",
                    BHK = 2,
                    Area = 700,
                    FurnishType = "Full",
                    Price = 15000,
                    Type = "Sale"
                }
            );

            await ctx.SaveChangesAsync();

            var controller = GetController(ctx);

            var result = await controller.Index(null, "Rent", null, null, null) as ViewResult;

            var list = Assert.IsAssignableFrom<IEnumerable<Property>>(result.Model);

            Assert.Single(list);
            Assert.Equal("Rent", list.First().Type);
        }

        // ---------------------------------------------
        // Test: Index search text works
        // ---------------------------------------------
        [Fact]
        public async Task Index_Search_Works()
        {
            var ctx = GetDbContext();

            ctx.Properties.AddRange(
                new Property
                {
                    Title = "Luxury Villa",
                    Description = "D",
                    PropertyType = "P",
                    Address = "Main Street",
                    City = "City1",
                    State = "S",
                    ZipCode = "111111",
                    BHK = 4,
                    Area = 1600,
                    FurnishType = "Full",
                    Price = 35000,
                    Type = "Sale"
                },
                new Property
                {
                    Title = "Small Room",
                    Description = "D",
                    PropertyType = "P",
                    Address = "Back Road",
                    City = "City2",
                    State = "S",
                    ZipCode = "111111",
                    BHK = 1,
                    Area = 200,
                    FurnishType = "None",
                    Price = 3000,
                    Type = "Rent"
                }
            );

            await ctx.SaveChangesAsync();
            var controller = GetController(ctx);

            var result = await controller.Index(null, null, "Villa", null, null) as ViewResult;

            var list = Assert.IsAssignableFrom<IEnumerable<Property>>(result.Model);

            Assert.Single(list);
            Assert.Contains("Villa", list.First().Title);
        }
    }
}
