using CoverageSessionManager.Infrastructure.Collect;
using Xunit;

namespace CoverageSessionManager.Tests;

public class DotNetCoverageSnapshotArgumentsTests
{
    [Fact]
    public void BuildSnapshotArguments_WithoutReset_OmitsResetFlag()
    {
        var args = DotNetCoverageSnapshotService.BuildSnapshotArguments("csm-abc", @"C:\out\snap.xml", false);

        Assert.Equal("snapshot \"csm-abc\" -o \"C:\\out\\snap.xml\"", args);
        Assert.DoesNotContain("-r", args);
    }

    [Fact]
    public void BuildSnapshotArguments_WithReset_AppendsResetFlag()
    {
        var args = DotNetCoverageSnapshotService.BuildSnapshotArguments("csm-abc", @"C:\out\snap.xml", true);

        Assert.Equal("snapshot \"csm-abc\" -o \"C:\\out\\snap.xml\" -r", args);
    }
}
