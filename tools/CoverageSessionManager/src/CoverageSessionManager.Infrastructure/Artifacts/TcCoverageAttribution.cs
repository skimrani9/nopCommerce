using System.Xml.Linq;

namespace CoverageSessionManager.Infrastructure.Artifacts;

public static class TcCoverageAttribution
{
    public const string ResetWindowMarker = "reset-window";

    public static XDocument ResolveTestCaseDelta(
        bool resetCountersAfterSnapshot,
        string? startSnapshotPath,
        string endSnapshotPath)
    {
        if (resetCountersAfterSnapshot)
            return CoberturaHitDiff.ComputeDelta(null, endSnapshotPath);

        if (string.IsNullOrWhiteSpace(startSnapshotPath))
            throw new InvalidOperationException("Start snapshot path is required when resetCountersAfterSnapshot is false.");

        return CoberturaHitDiff.ComputeDelta(startSnapshotPath, endSnapshotPath);
    }
}
