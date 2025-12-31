using PropEase.Tests.Helpers;
using PropEase.Models;
using Xunit;
using System.Linq;

namespace PropEase.Tests.Data
{
    public class ApplicationDbContextTests
    {
        [Fact]
        public void DbContext_Creates_Successfully()
        {
            var context = InMemoryDbContextFactory.Create();
            Assert.NotNull(context);
        }

        [Fact]
        public void Properties_DbSet_Works()
        {
            var context = InMemoryDbContextFactory.Create();

            context.Properties.Add(new Property { Title = "Test", Description = "D", FurnishType = "Semi-Furnished", Address = "A", City = "C", State = "S", ZipCode = "00000", PropertyType = "Independent House", Type = "Rent", BHK = 1, Area = 200 });
            context.SaveChanges();

            Assert.Equal(1, context.Properties.Count());
        }

        [Fact]
        public void ContactMessages_DbSet_Works()
        {
            var context = InMemoryDbContextFactory.Create();

            context.ContactMessages.Add(new ContactMessage { Name = "Test", Email = "test@test.com", Subject = "Subject", Message = "Hello" });
            context.SaveChanges();

            Assert.Equal(1, context.ContactMessages.Count());
        }

        [Fact]
        public void Favorites_DbSet_Works()
        {
            var context = InMemoryDbContextFactory.Create();

            context.Favorites.Add(new Favorite { UserId = "123", PropertyId = 1 });
            context.SaveChanges();

            Assert.Equal(1, context.Favorites.Count());
        }

        [Fact]
        public void PropertyMessages_DbSet_Works()
        {
            var context = InMemoryDbContextFactory.Create();

            context.PropertyMessages.Add(new PropertyMessage { PropertyId = 1, SenderId = "A", OwnerId = "B", Message = "Test" });
            context.SaveChanges();

            Assert.Equal(1, context.PropertyMessages.Count());
        }

        [Fact]
        public void OnModelCreating_Does_Not_Throw()
        {
            var context = InMemoryDbContextFactory.Create();

            var ex = Record.Exception(() => context.Model.GetEntityTypes());
            Assert.Null(ex);
        }
    }
}
