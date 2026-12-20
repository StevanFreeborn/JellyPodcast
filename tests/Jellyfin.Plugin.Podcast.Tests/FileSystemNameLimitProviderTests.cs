using Jellyfin.Plugin.Podcast.Services;

namespace Jellyfin.Plugin.Podcast.Tests;

public sealed class FileSystemNameLimitProviderTests
{
  [Fact]
  public void GetLimit_ReportsPositiveLimitForExistingDirectory()
  {
    var result = FileSystemNameLimitProvider.GetLimit(Path.GetTempPath());

    Assert.True(result.MaxComponentLength > 0);
    Assert.True(result.Unit is FileNameLengthUnit.Bytes or FileNameLengthUnit.Characters);
  }

  [Fact]
  public void GetLimit_UsesExistingParentForNotYetCreatedDirectory()
  {
    var existingPath = Path.GetTempPath();
    var missingPath = Path.Combine(existingPath, Guid.NewGuid().ToString("N"), "podcasts");

    var existingResult = FileSystemNameLimitProvider.GetLimit(existingPath);
    var missingResult = FileSystemNameLimitProvider.GetLimit(missingPath);

    Assert.Equal(existingResult, missingResult);
  }
}
