namespace VerificationHub.Persistence.Abstractions;

public sealed class PassportDocument
{
    public Guid CaseId { get; set; }
    public Guid CreationKey { get; set; }
    public string CreationHash { get; set; } = "";
    public string PassportSeries { get; set; } = "";
    public string PassportNumber { get; set; } = "";
    public DateOnly IssuedAt { get; set; }
    public string IssuedBy { get; set; } = "";
    public string DivisionCode { get; set; } = "";
    public byte[] Image { get; set; } = [];
    public string Issues { get; set; } = "";
    public long Revision { get; set; }
}
