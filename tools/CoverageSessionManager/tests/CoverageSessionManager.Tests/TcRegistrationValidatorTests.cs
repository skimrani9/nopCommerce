using CoverageSessionManager.Contracts;
using CoverageSessionManager.Core.Configuration;
using CoverageSessionManager.Infrastructure.Sessions;
using Xunit;

namespace CoverageSessionManager.Tests;

public class TcRegistrationValidatorTests
{
    private static CoverageServicesConfig CreateConfig() =>
        new() { Phase2 = new Phase2Config { FailOnMissingTcEnd = true } };

    [Fact]
    public void Validate_ReportsMissingEndsAndOrphanStarts()
    {
        var metadata = new SessionMetadataDocument
        {
            SessionId = "test-session",
            Status = SessionStatus.Running,
            ActiveTestCaseId = "TC-NC-T31002",
            TestCases = [
                new TestCaseRecord
                {
                    Id = "TC-NC-T31001",
                    TcStartRegistered = true,
                    TcEndReceived = false
                }
            ]
        };

        var result = new TcRegistrationValidator(CreateConfig()).Validate(metadata);

        Assert.False(result.IsValid);
        Assert.Contains("TC-NC-T31001", result.MissingEnds);
        Assert.Contains("TC-NC-T31002", result.OrphanStarts);
        Assert.Equal(result.MissingEnds, result.SilentTcs);
    }

    [Fact]
    public void Validate_PassesWhenAllTcWindowsClosed()
    {
        var metadata = new SessionMetadataDocument
        {
            SessionId = "test-session",
            Status = SessionStatus.Completed,
            TestCases = [
                new TestCaseRecord
                {
                    Id = "TC-NC-T31001",
                    TcStartRegistered = true,
                    TcEndReceived = true
                }
            ]
        };

        var result = new TcRegistrationValidator(CreateConfig()).Validate(metadata);

        Assert.True(result.IsValid);
        Assert.Empty(result.MissingEnds);
        Assert.Empty(result.OrphanStarts);
    }
}
