namespace NFLPredictions.Models;

/// <summary>Carries the request ID used to look up an application error.</summary>
public class ErrorViewModel
{
    /// <summary>The identifier used to trace the failed request.</summary>
    public string? RequestId { get; set; }

    /// <summary>Whether a request ID is available to display.</summary>
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
