using static AmsRecords.SoilTests.SoilGuidelineDtos;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerSoilStandard(string Method, Guid StandardPubId, string Code, string Name, string? Version)
{
    public bool IsMlsn => string.Equals(Code, "MLSN", StringComparison.OrdinalIgnoreCase);

    public bool Matches(SoilEffectiveAnalyteGuidelineDto guideline)
        => StandardPubId != Guid.Empty && guideline.Provenance is { } provenance
            && provenance.StandardPubId == StandardPubId
            && string.Equals(Version, provenance.StandardVersion, StringComparison.Ordinal)
            && string.Equals(Code, guideline.BaselineStandardCode, StringComparison.OrdinalIgnoreCase);
}
