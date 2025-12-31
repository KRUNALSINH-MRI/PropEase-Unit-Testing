using Microsoft.AspNetCore.Identity;
using Moq;

namespace PropEase.Tests.Helpers
{
    public static class MockRoleManager
    {
        public static Mock<RoleManager<IdentityRole>> Create()
        {
            var store = new Mock<IRoleStore<IdentityRole>>();
            return new Mock<RoleManager<IdentityRole>>(
                store.Object, null, null, null, null);
        }
    }
}
