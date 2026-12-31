namespace BidaPlatform.Application.Common.Options;

public class FrontendOptions
{
    public const string SectionName = "Frontend";

    /// <summary>Public URL of the web client, used in emails.</summary>
    public string BaseUrl { get; set; } = "http://localhost:5173";

    public string BuildUrl(string pathAndQuery)
        => $"{BaseUrl.TrimEnd('/')}/{pathAndQuery.TrimStart('/')}";
}
