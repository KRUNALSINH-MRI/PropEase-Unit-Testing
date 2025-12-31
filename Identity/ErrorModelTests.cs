using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;
using PropEase.Areas.Identity.Pages;
using Xunit;

namespace PropEase.Tests.Identity
{
    public class ErrorModelTests
    {
        [Fact]
        public void OnGet_SetsRequestId_FromActivity()
        {
            // Arrange
            var model = new ErrorModel();
            var activity = new Activity("TestActivity");
            activity.Start();
            Activity.Current = activity;

            var httpContextMock = new DefaultHttpContext();
            model.PageContext = new PageContext { HttpContext = httpContextMock };

            // Act
            model.OnGet();

            // Assert
            Assert.Equal(activity.Id, model.RequestId);
            Assert.True(model.ShowRequestId);
        }

        [Fact]
        public void OnGet_SetsRequestId_FromHttpContext_WhenNoActivity()
        {
            // Arrange
            Activity.Current = null;

            var httpContextMock = new DefaultHttpContext();
            httpContextMock.TraceIdentifier = "TRACE123";

            var model = new ErrorModel
            {
                PageContext = new PageContext { HttpContext = httpContextMock }
            };

            // Act
            model.OnGet();

            // Assert
            Assert.Equal("TRACE123", model.RequestId);
            Assert.True(model.ShowRequestId);
        }

        [Fact]
        public void ShowRequestId_ReturnsFalse_WhenRequestIdIsNullOrEmpty()
        {
            // Arrange
            var model = new ErrorModel { RequestId = null };

            // Act & Assert
            Assert.False(model.ShowRequestId);

            model.RequestId = "";
            Assert.False(model.ShowRequestId);
        }
    }
}
