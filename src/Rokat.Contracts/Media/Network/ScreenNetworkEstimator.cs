using System.Text.Json.Serialization;

namespace Rokat.Contracts.Media.Network;

public readonly record struct TransportFeedbackSample(long SendFirstUs, long SendLastUs, long ReceiveFirstUs,
    long ReceiveLastUs, int SentBytes, int AckBytes, int LostPackets, int Packets,
    [property: JsonPropertyName("probeID")] int ProbeId, int ProbeSentBytes, int ProbeAckBytes,
    long DelaySendUs = 0, long DelayReceiveUs = 0);

public readonly record struct ScreenNetworkDecision(int CapacityKbps, bool HasFeedback, bool Congested, int ProbeId,
    int ProbeKbps, bool HasMediaAck);

/// <summary>Estimates the shared RTP path from receiver acknowledgements and requests bounded padding trials.</summary>
public sealed class ScreenNetworkEstimator(int maximumKbps)
{
    private const int MinimumKbps = 300;
    private const int ProbeDurationMs = 400;
    private readonly int _maximumKbps = maximumKbps;
    private int _capacity = maximumKbps;
    private long? _feedbackAt;
    private long _nextProbeAt, _probeDeadline, _nextCutAt;
    private readonly ScreenCongestionDetector _detector = new();
    private bool _seeded;
    private bool _capacityWasCut;
    private int _probeCounter, _activeProbe, _probeExtra, _trialTarget, _retryMs = 3000;
    private bool _congested;
    private Window _trial;
    private int _emittedProbeBytes;
    public int LossPercent { get; private set; }
    public int QueueGrowthMs => _detector.QueueGrowthMs;
    public bool Warning => _detector.Warning;
    public string Reason { get; private set; } = "startup";

    public void Reset()
    {
        _capacity = _maximumKbps;
        _feedbackAt = null;
        _nextProbeAt = _nextCutAt = 0;
        _detector.Reset();
        _seeded = false;
        _capacityWasCut = false;
        _congested = false;
        LossPercent = 0;
        Reason = "startup";
        _activeProbe = 0;
        _retryMs = 3000;
    }

    public ScreenNetworkDecision Update(ReadOnlySpan<TransportFeedbackSample> samples, int desiredKbps,
        long nowMilliseconds, bool restartedProfile = false)
    {
        var desired = Math.Clamp(desiredKbps, 0, _maximumKbps);
        if (!_seeded && desired > 0)
        {
            _capacity = Math.Max(MinimumKbps, desired);
            _seeded = true;
            Reason = "profile";
        }
        var previouslyCongested = _congested;
        _detector.BeginObservation();
        var media = new Window();
        foreach (var sample in samples)
        {
            // Native emission completes independently of reception. Include unreported tail losses in the denominator.
            if (sample.Packets == 0 && _activeProbe > 0 && sample.ProbeId == _activeProbe)
                _emittedProbeBytes = sample.ProbeSentBytes;
            if (sample.Packets <= 0 || sample.LostPackets < 0 || sample.LostPackets > sample.Packets ||
                sample.AckBytes < 0 || sample.SentBytes < sample.AckBytes || sample.SendLastUs < sample.SendFirstUs)
                continue;
            _feedbackAt = nowMilliseconds;
            if (sample.ProbeId == 0)
            {
                media.Add(sample);
                _detector.Observe(sample);
            }
            else if (_activeProbe != 0 && sample.ProbeId == _activeProbe) _trial.Add(sample);
        }

        _congested = _detector.Congested;
        if (media.Packets > 0)
        {
            LossPercent = (int)(100L * media.Lost / media.Packets);
            var baseline = Math.Min(_capacity, desired);
            var busy = media.SendSpan >= 20_000 && media.SentBytes * 8000 >= baseline * 0.70 * media.SendSpan;
            var delivered = media.RateKbps;
            // A quiet scene only establishes a lower bound. Subsequent cuts need fresh pressure.
            var fallingDelivery = busy && delivered < baseline * 0.90;
            var freshLoss = _detector.HasFreshLoss || media.Lost == media.Packets;
            var newCongestionEvidence = freshLoss || _detector.HasFreshQueueGrowth && fallingDelivery;
            if (_congested && desired > 0 && nowMilliseconds >= _nextCutAt &&
                (!previouslyCongested || newCongestionEvidence))
            {
                Reason = freshLoss || _detector.LossDriven ? "packet-loss" : "queue-growth";
                _capacity = Math.Max(MinimumKbps, Math.Min(baseline * 85 / 100,
                    busy && delivered > 0 ? delivered * 90 / 100 : baseline));
                _capacityWasCut = true;
                _nextCutAt = nowMilliseconds + 1000;
                _nextProbeAt = nowMilliseconds + 3000;
            }
        }

        var fresh = _feedbackAt is { } last && nowMilliseconds - last < 6000;
        // A lower profile only provisioned its own bitrate. Keep a measured cut until probing confirms recovery.
        if (restartedProfile && !_capacityWasCut && desired > _capacity && fresh && media.AckBytes > 0 &&
            !_detector.Warning)
        {
            _capacity = desired;
            _activeProbe = 0;
            Reason = "profile";
        }

        if (_activeProbe != 0)
        {
            var expired = nowMilliseconds >= _probeDeadline;
            var enoughData = _emittedProbeBytes > 0 && _trial.SendSpan >= 300_000 && _trial.PaddingAck * 8 >= (long)_probeExtra * ProbeDurationMs * 0.80;
            var accepted = !expired && fresh && !_detector.Warning && !_congested && desired >= _trialTarget && enoughData &&
                _trial.PaddingAck * 100 >= (long)_emittedProbeBytes * 95 && _trial.Lost * 100 < _trial.Packets * 5 &&
                _trial.ReceiveSpan <= _trial.SendSpan + 35_000 && _trial.RateKbps > _capacity &&
                _trial.RateKbps >= Math.Min(_capacity * 1.10, _trialTarget * 0.98);
            if (accepted || expired || !fresh || _detector.Warning || _congested || desired < _trialTarget)
            {
                Reason = accepted ? "probe-confirmed" : expired ? "probe-timeout" : "probe-cancelled";
                if (accepted) _capacity = Math.Min(_trialTarget, _trial.RateKbps);
                _nextProbeAt = nowMilliseconds + (accepted ? 3000 : _retryMs);
                _retryMs = accepted ? 3000 : Math.Min(60_000, 2 * _retryMs);
                _activeProbe = 0;
            }
        }

        if (_activeProbe == 0 && fresh && !_detector.Warning && !_congested && desired > _capacity && media.AckBytes > 0 &&
            nowMilliseconds >= _nextProbeAt)
        {
            _trialTarget = Math.Min(desired, _capacity + Math.Max(200, _capacity / 3));
            // Even a busy sender needs identifiable padding to confirm spare capacity.
            _trial = default;
            _emittedProbeBytes = 0;
            Reason = "probing";
            _probeCounter = _probeCounter == int.MaxValue ? 1 : _probeCounter + 1;
            _activeProbe = _probeCounter;
            _probeExtra = Math.Max(64, _trialTarget - media.RateKbps);
            _probeDeadline = nowMilliseconds + 2500;
        }
        return new ScreenNetworkDecision(_capacity, fresh, _congested && fresh, _activeProbe, _activeProbe == 0 ? 0 : _probeExtra,
            media.AckBytes > 0);
    }

    /// <summary>Combines disjoint TWCC observations without counting time between reports twice.</summary>
    private struct Window
    {
        private long _sendFirst, _sendLast, _receiveFirst, _receiveLast;
        public long AckBytes, SentBytes, PaddingAck;
        public int Packets, Lost;
        public readonly long SendSpan => _sendLast - _sendFirst;
        public readonly long ReceiveSpan => _receiveLast - _receiveFirst;
        public readonly int RateKbps
        {
            get
            {
                if (SendSpan < 20_000 || ReceiveSpan <= 0) return 0;
                var weightedLoss = ScreenCongestionDetector.WeightedLoss(Lost, Packets - Lost, SendSpan);
                var deliveryWindow = Math.Max(SendSpan, ReceiveSpan * (1 + 0.25 * weightedLoss));
                return (int)Math.Min(int.MaxValue, AckBytes * 8000 / deliveryWindow);
            }
        }

        public void Add(TransportFeedbackSample s)
        {
            if (Packets == 0 || s.SendFirstUs < _sendFirst) _sendFirst = s.SendFirstUs;
            _sendLast = Math.Max(_sendLast, s.SendLastUs);
            if (s.AckBytes > 0)
            {
                if (AckBytes == 0 || s.ReceiveFirstUs < _receiveFirst) _receiveFirst = s.ReceiveFirstUs;
                _receiveLast = AckBytes == 0 ? s.ReceiveLastUs : Math.Max(_receiveLast, s.ReceiveLastUs);
            }
            AckBytes += s.AckBytes;
            SentBytes += s.SentBytes;
            PaddingAck += s.ProbeAckBytes;
            Packets += s.Packets;
            Lost += s.LostPackets;
        }
    }
}
