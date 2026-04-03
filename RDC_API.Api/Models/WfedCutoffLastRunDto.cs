namespace RDC_API.Api.Models;

/// <summary>Last WFED cutoff execution (scheduled or manual) for observability.</summary>
public sealed class WfedCutoffLastRunDto
{
    public DateTimeOffset StartedUtc { get; init; }

    public DateTimeOffset? CompletedUtc { get; init; }

    public DateOnly BankingDate { get; init; }

    public bool? Succeeded { get; init; }

    public string? Summary { get; init; }

    public string Trigger { get; init; } = "";
}
