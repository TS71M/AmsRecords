using AmsRecords.Surfaces;
using static AmsRecords.Diagnostics.FieldDiagnosticDtos;
using static AmsRecords.Holes.HoleDtos;
using static AmsRecords.Surfaces.SurfaceDtos;

namespace AmsRecords.Diagnostics;

public static class FieldDiagnosticSurfaceOptions
{
    // Area is already selected: use the configured hole short name with any
    // surface label, preserving the numeric course sequence.
    public static List<FieldDiagnosticSurfaceOptionDto> ForArea(
        IEnumerable<FieldDiagnosticSurfaceOptionDto> eligible,
        IEnumerable<SurfaceMiniDto> surfaces,
        IEnumerable<HoleMiniDto> holes)
    {
        var options = eligible.Where(x => x.PubId != Guid.Empty)
            .DistinctBy(x => x.PubId).ToDictionary(x => x.PubId);
        var holeNames = holes.DistinctBy(x => x.PubId).ToDictionary(x => x.PubId);
        return surfaces.Where(x => options.ContainsKey(x.PubId))
            .DistinctBy(x => x.PubId)
            .OrderBy(x => x.HoleNumber)
            .ThenBy(x => holeNames.GetValueOrDefault(x.HolePubId)?.HolShoNam, StringComparer.CurrentCulture)
            .Select(x => options[x.PubId] with
            {
                DisplayName = holeNames.TryGetValue(x.HolePubId, out var hole)
                    && !string.IsNullOrWhiteSpace(hole.HolShoNam)
                    ? SurfaceLabelPolicy.FormatAreaLabel(hole.HolShoNam, x.SurfaceLabel, options[x.PubId].DisplayName)
                    : options[x.PubId].DisplayName
            }).ToList();
    }

    public static Guid MatchCaptureSurface(IEnumerable<SurfaceMiniDto> currentSurfaces,
        IEnumerable<FieldDiagnosticSurfaceOptionDto> eligible, int? holeNumber, string? surfaceName)
        => CaptureSurfaceMatches(currentSurfaces, eligible, holeNumber, surfaceName).Take(2).ToArray()
            is [var selected] ? selected : Guid.Empty;

    public static IEnumerable<Guid> CaptureSurfaceMatches(IEnumerable<SurfaceMiniDto> currentSurfaces,
        IEnumerable<FieldDiagnosticSurfaceOptionDto> eligible, int? holeNumber, string? surfaceName)
    {
        if (holeNumber is null && string.IsNullOrWhiteSpace(surfaceName)) return [];
        var eligibleOptions = eligible.Where(option => option.PubId != Guid.Empty).DistinctBy(option => option.PubId)
            .ToDictionary(option => option.PubId);
        return currentSurfaces.Where(surface => eligibleOptions.TryGetValue(surface.PubId, out var option)
                && (holeNumber is null || CaptureHoleNumbers(surface).Contains(holeNumber.Value))
                && (surfaceName is null || CaptureSurfaceNames(surface, option).Contains(surfaceName, StringComparer.OrdinalIgnoreCase)))
            .Select(surface => surface.PubId).Distinct();
    }

    public static IEnumerable<int> CaptureHoleNumbers(SurfaceMiniDto surface)
        => surface.HoleAssignments.Count == 0 ? [surface.HoleNumber] : surface.HoleAssignments.Select(hole => hole.HoleNumber);

    public static IEnumerable<string> CaptureSurfaceNames(SurfaceMiniDto surface, FieldDiagnosticSurfaceOptionDto option)
    {
        if (surface.SurfaceLabel is { } label) yield return label.Trim();
        if (surface.SurfaceName is { } name) yield return name.Trim();
        if (option.DisplayName is { } displayName) yield return displayName.Trim();
    }

    public static Guid MatchCaptureSurface(IReadOnlyList<SurfaceMiniDto> surfaces, int? holeNumber, string? surfaceName)
        => MatchCaptureSurface(surfaces, surfaces.Select(surface => new FieldDiagnosticSurfaceOptionDto(surface.PubId, surface.SurfaceName, null)),
            holeNumber, surfaceName);
}
