using Jellyfin.Plugin.Podcast.Api;

using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.Podcast.Tests;

public sealed class PodcastFileNameLimitControllerTests
{
  [Fact]
  public void GetFileNameLimit_ReturnsMeasuredLimitForLibraryPath()
  {
    var controller = new PodcastFileNameLimitController();

    var result = Assert.IsType<OkObjectResult>(controller.GetFileNameLimit(Path.GetTempPath()));
    var response = Assert.IsType<FileNameLimitResponse>(result.Value);

    Assert.True(response.MaxComponentLength > 0);
    Assert.False(string.IsNullOrWhiteSpace(response.Unit));
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("  ")]
  public void GetFileNameLimit_RejectsMissingPath(string? path)
  {
    var controller = new PodcastFileNameLimitController();

    Assert.IsType<BadRequestObjectResult>(controller.GetFileNameLimit(path));
  }

  [Fact]
  public void GetFileNameLimit_RejectsInvalidPath()
  {
    var controller = new PodcastFileNameLimitController();

    Assert.IsType<BadRequestObjectResult>(controller.GetFileNameLimit("invalid\0path"));
  }
}