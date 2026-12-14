namespace CSweet.TaxFiling.Contracts;

// v1 accepts only the numeric projection of synthetic review forms. There is
// deliberately no endpoint, URL, signature, attachment or agency credential field.
public sealed record ReviewPacket(int Year, string Edition, string[] Federal, string? State);
public sealed record StageRequest(Guid RequestId, Guid CaseId, ReviewPacket Packet, Guid? FederalId, bool Synthetic);
public sealed record Approval(string Digest, bool ConfirmSimulation);
public sealed record ServiceInfo(Guid Instance, string Mode, string Protocol, string[] Editions, string[] Jurisdictions);
public enum Phase
{
    AwaitingApproval, Queued, Sending, Reconciling, SimulatedAccepted,
    SimulatedRejected, Cancelled, Expired, NeedsReview
}
public sealed record Receipt(Guid Id, Guid CaseId, Guid RequestId, int Year, string Form, string Jurisdiction,
    Guid? FederalId, string Digest, Phase Phase, string[] RequiredApprovals, string[] Approved,
    DateTimeOffset Created, DateTimeOffset Expires, string? SimulationReference, string? Reason);
public sealed record Change(long Cursor, Receipt Submission);
public sealed record ChangePage(Change[] Items, long NextCursor);
public sealed record Failure(string Code);

public static class Protocol
{
    public const string Version = "simulation/v1";
    public const string Root = "/" + Version;
    public const string Simulation = "SimulationOnly";
    public const string InstanceHeader = "X-Filing-Instance";
    public const string Stager = "stager", Filer = "filer", Spouse = "spouse";
}
