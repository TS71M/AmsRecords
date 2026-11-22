using System.ComponentModel.DataAnnotations;

namespace AmsRecords.Remote;

// Deliberately no free-form text, SDP, candidates, addresses, URLs or credentials.
// Session IDs and counters are client-reported correlation evidence, not authority.
public sealed class RemoteConnectionDiagnosticDto
{
    public Guid? ClientSessionId { get; init; }
    [Required, RegularExpression("^(connected|ice-failed|peer-disconnected|data-channel-failed|broker-lost|negotiation-failed|retrying|recovered|exhausted)$")]
    public string Event { get; init; } = "";
    [RegularExpression("^(ICE_FAILED|CONNECTION_LOST|BROKER_CONNECTION_LOST|BROKER_CONNECTION_FAILED|SIGNALLING_FAILED|WEBRTC_NEGOTIATION_FAILED|DATA_CHANNEL_FAILED|DEVICE_OFFLINE|TURN_UNAVAILABLE|NEGOTIATION_TIMEOUT|SESSION_REQUEST_FAILED|DEVICE_BUSY|NOT_AUTHORIZED|APPROVAL_REJECTED|APPROVAL_TIMEOUT|SESSION_EXPIRED|INVALID_SESSION|INVALID_SIGNALLING_MESSAGE|VIEWER_CONFIGURATION_INVALID)$")]
    public string? FailureCode { get; init; }
    [RegularExpression("^(new|connecting|connected|disconnected|failed|closed|unknown)$")]
    public string? PeerState { get; init; }
    [RegularExpression("^(new|checking|connected|completed|disconnected|failed|closed|unknown)$")]
    public string? IceState { get; init; }
    [RegularExpression("^(host|srflx|prflx|relay|unknown)$")]
    public string? LocalCandidateType { get; init; }
    [RegularExpression("^(host|srflx|prflx|relay|unknown)$")]
    public string? RemoteCandidateType { get; init; }
    [RegularExpression("^(udp|tcp|unknown)$")]
    public string? Transport { get; init; }
    [Range(0, 12)] public int Attempt { get; init; }
    [Range(0, 86_400_000)] public long ElapsedMs { get; init; }
    [Range(0, 300_000)] public int DeliveryDelayMs { get; init; }
    [Range(0, 600_000)] public int? RoundTripMs { get; init; }
    [Range(0, 9_007_199_254_740_991)] public long? BytesReceived { get; init; }
    [Range(0, 9_007_199_254_740_991)] public long? PacketsLost { get; init; }
    [Range(0, 9_007_199_254_740_991)] public long? FramesDecoded { get; init; }
    public bool Online { get; init; }
    public bool Hidden { get; init; }
}
