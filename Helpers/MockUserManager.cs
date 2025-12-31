using Microsoft.AspNetCore.Identity;
using Moq;
using PropEase.Models;

namespace PropEase.Tests.Helpers
{
    public static class MockUserManager
    {
        public static Mock<UserManager<ApplicationUser>> Create()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            var mgr = new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null);

            return mgr;
        }
    }
}
