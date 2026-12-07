using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Images;
using TP.AzureFunctions.Images;
using Xunit;

namespace TP.AzureFunctions.Test.Images;

public sealed class GetImageTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_SignedInCaller_ReturnsPngOrNotFound(bool exists)
    {
        var owner = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        var context = HttpTestRequest.SignedIn(userId: owner);
        var token = TestContext.Current.CancellationToken;
        var content = new ImageContent("image.png", [1, 2, 3]);
        var handler = new Mock<IGetImageHandler>(MockBehavior.Strict);
        handler.Setup(value => value.HandleAsync(owner, imageId, token)).ReturnsAsync(exists ? content : null);

        var result = await new GetImage(handler.Object).RunAsync(context.Request, imageId.ToString("D"), token);

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        if (!exists)
        {
            Assert.Equal(404, Assert.IsType<ObjectResult>(result).StatusCode);
            return;
        }

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal(content.Filename, file.FileDownloadName);
        Assert.Equal(content.PngBytes, file.FileContents);
        Assert.Equal("Content-Disposition", context.Response.Headers["Access-Control-Expose-Headers"].ToString());
    }
}
