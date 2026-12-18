namespace XISOStudio.Models;

/// <summary>
/// Outcome of checking GitHub for an application update.
/// </summary>
/// <param name="CheckSucceeded">
/// <c>true</c> when the latest release could be read and its version compared with the running version.
/// </param>
/// <param name="Update">The available update when a newer release exists; otherwise <c>null</c>.</param>
public sealed record UpdateCheckResult(bool CheckSucceeded, AvailableUpdate? Update);
