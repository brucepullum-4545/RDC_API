namespace RDC_API.Api.Authentication;

/// <summary>Development-only shared secret; must match the Angular tester default bearer token.</summary>
public sealed class LocalDevAuthOptions
{
    public const string SectionName = "Authentication:LocalDev";

    /// <summary>When true (Development only), JWT validation against Entra is replaced by a static bearer token.</summary>
    public bool Enabled { get; set; }

    /// <summary>Exact value sent as <c>Authorization: Bearer …</c> from the SPA.</summary>
    public string BearerToken { get; set; } = string.Empty;
}
