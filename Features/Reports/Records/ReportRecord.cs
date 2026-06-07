namespace IPMS.Features.Reports.Records;

/// Immutable report result record.
/// Demonstrates a record type with computed properties.
public record ReportRecord(
    string ReportType,
    string FilePath,
    string Format,
    long FileSizeBytes,
    DateTime GeneratedAt,
    string GeneratedBy)
{
    public string FileName =>
        Path.GetFileName(FilePath);

    public string DisplaySize =>
        FileSizeBytes > 1024
            ? $"{FileSizeBytes / 1024}KB"
            : $"{FileSizeBytes}B";

    public override string ToString()
    {
        return $"[Report] {ReportType} | {FileName} | {DisplaySize}";
    }
}