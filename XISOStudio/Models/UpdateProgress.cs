namespace XISOStudio.Models;

/// <summary>
/// Progress snapshot for an automatic update download or preparation step.
/// </summary>
/// <param name="StatusText">Human-readable status of the current update step.</param>
/// <param name="BytesReceived">Number of package bytes downloaded so far.</param>
/// <param name="TotalBytes">Expected package size in bytes, or <c>null</c> when unknown.</param>
public sealed record UpdateProgress(string StatusText, long BytesReceived = 0, long? TotalBytes = null)
{
    /// <summary>
    /// Gets the download completion percentage from 0 to 100, or <c>null</c> when the total is unknown.
    /// </summary>
    public int? Percent
    {
        get
        {
            if (TotalBytes is not > 0) return null;
            var percent = (int)Math.Clamp(BytesReceived * 100L / TotalBytes.Value, 0, 100);
            return percent;
        }
    }
}
