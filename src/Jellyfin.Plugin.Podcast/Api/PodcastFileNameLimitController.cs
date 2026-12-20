using Jellyfin.Plugin.Podcast.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.Podcast.Api;

/// <summary>
/// Filesystem filename component limit and its measurement unit.
/// </summary>
/// <param name="MaxComponentLength">Maximum filename component length.</param>
/// <param name="Unit">Unit used for the reported length.</param>
/// <param name="IsFallback">Whether a conservative fallback was used.</param>
public sealed record FileNameLimitResponse(int MaxComponentLength, string Unit, bool IsFallback);

/// <summary>
/// Reports filename component limits for the configured podcast storage filesystem.
/// </summary>
[ApiController]
[Route("Podcast")]
[Authorize(Policy = "RequiresElevation")]
public sealed class PodcastFileNameLimitController : ControllerBase
{
  /// <summary>
  /// Gets the maximum filename component length for the filesystem containing the supplied path.
  /// </summary>
  /// <param name="path">Podcast library path.</param>
  /// <returns>The filesystem component limit and its unit.</returns>
  [HttpGet("FileNameLimit")]
  public IActionResult GetFileNameLimit([FromQuery] string? path)
  {
    if (string.IsNullOrWhiteSpace(path))
    {
      return BadRequest("A podcast library path is required.");
    }

    try
    {
      var limit = FileSystemNameLimitProvider.GetLimit(path);
      return Ok(new FileNameLimitResponse(limit.MaxComponentLength, limit.Unit.ToString(), limit.IsFallback));
    }
    catch (ArgumentException)
    {
      return BadRequest("The podcast library path is invalid.");
    }
    catch (IOException)
    {
      return BadRequest("The podcast library path is invalid or too long.");
    }
  }
}
