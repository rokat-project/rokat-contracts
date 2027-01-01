namespace Rokat.Contracts.Media.Network;

/// <summary>
/// Classifies congestion from packet loss and recently observed one-way delay above the path baseline.
/// The delay calculation uses paired send and receive times from the same acknowledged packet.
/// </summary>
internal sealed class ScreenCongestionDetector
{
    private const int MinimumGroupPackets = 30;
    private const long MaximumGroupDurationUs = 500_000;
    private const long MaximumGroupAgeUs = 10_000_000;
    private const int MaximumGroups = 20;
    private const long DelayBaselineWindowUs = 10_000_000;
    private const long DelayBucketUs = 500_000;
    private const long ClockSkewPpm = 500;
    private const long MinimumQueueRiseUs = 10_000;
    private const long MinimumFreshQueueRiseUs = 1_000;
    private const int MinimumFreshLossPercent = 8;
    private const long MinimumLossDurationUs = 100_000;
    private const long BaseLossDurationUs = 500_000;
    private const int BaseLossPacketsPerSecond = 30;
    private const long EarlyDelayUs = 50_000;
    private const long ClearDelayUs = 20_000;
    private const double MinimumDelayTrend = 0.8;
    private const double EarlyWeightedLoss = 0.25;
    private const double ClearWeightedLoss = 0.1;

    private readonly List<PacketGroup> _groups = new(MaximumGroups);
    private readonly List<DelayMinimum> _delayMinimums = new((int)(DelayBaselineWindowUs / DelayBucketUs) + 1);
    private PacketGroup _current = new();
    private long _latestSendUs;
    private long _lastDelaySendUs;
    private long _queueDelayUs;
    private State _state;

    public bool Congested => _state == State.Congested;

    public bool Warning => _state != State.Clear;

    public bool LossDriven { get; private set; }
    public bool HasFreshQueueGrowth { get; private set; }
    public bool HasFreshLoss { get; private set; }

    public int QueueGrowthMs => (int)Math.Min(int.MaxValue, _queueDelayUs / 1_000);

    public void BeginObservation()
    {
        HasFreshQueueGrowth = false;
        HasFreshLoss = false;
    }

    public void Reset()
    {
        _groups.Clear();
        _delayMinimums.Clear();
        _current = new PacketGroup();
        _latestSendUs = 0;
        _lastDelaySendUs = 0;
        _queueDelayUs = 0;
        _state = State.Clear;
        LossDriven = false;
        BeginObservation();
    }

    public void Observe(TransportFeedbackSample sample)
    {
        if (!IsUsable(sample))
            return;

        if (_latestSendUs > 0)
        {
            if (sample.SendLastUs <= _latestSendUs)
                return;

            if (sample.SendLastUs - _latestSendUs > 2_000_000)
                Reset();
        }

        _latestSendUs = sample.SendLastUs;
        _current.Add(sample);
        ObserveQueueDelay(sample);
        PruneOldGroups(sample.SendLastUs);

        if (_current.AckedPackets < MinimumGroupPackets &&
            _current.SendLastUs - _current.SendFirstUs <= MaximumGroupDurationUs) return;

        if (FinalizeGroup()) UpdateState();
    }

    private static bool IsUsable(TransportFeedbackSample sample) =>
        sample is { ProbeId: 0, Packets: > 0, LostPackets: >= 0 } &&
        sample.LostPackets <= sample.Packets && sample.AckBytes >= 0 && sample.SentBytes >= sample.AckBytes &&
        sample.SendFirstUs > 0 && sample.SendLastUs >= sample.SendFirstUs &&
        sample.ReceiveLastUs >= sample.ReceiveFirstUs;

    private void ObserveQueueDelay(TransportFeedbackSample sample)
    {
        var sendUs = sample.DelaySendUs;
        var receiveUs = sample.DelayReceiveUs;
        if (sample.AckBytes <= 0 || sendUs <= _lastDelaySendUs ||
            sendUs < sample.SendFirstUs || sendUs > sample.SendLastUs ||
            receiveUs < sample.ReceiveFirstUs || receiveUs > sample.ReceiveLastUs)
            return;

        _lastDelaySendUs = sendUs;
        var offsetUs = receiveUs - sendUs;
        // Keep bounded minima. A constant difference in clock origins cancels, and a small
        // difference in clock rates cannot accumulate beyond this window.
        while (_delayMinimums.Count > 0 && sendUs - _delayMinimums[0].SendUs > DelayBaselineWindowUs)
            _delayMinimums.RemoveAt(0);

        var queueUs = 0L;
        foreach (var previous in _delayMinimums)
        {
            var clockSkewUs = (sendUs - previous.SendUs) * ClockSkewPpm / 1_000_000;
            queueUs = Math.Max(queueUs, offsetUs - previous.OffsetUs - clockSkewUs);
        }

        if (_delayMinimums.Count == 0 || _delayMinimums[^1].SendUs / DelayBucketUs != sendUs / DelayBucketUs)
            _delayMinimums.Add(new DelayMinimum(sendUs, offsetUs));
        else if (offsetUs < _delayMinimums[^1].OffsetUs)
            _delayMinimums[^1] = new DelayMinimum(sendUs, offsetUs);

        _queueDelayUs = queueUs;
        _current.QueueDelayUs = queueUs;
    }

    private bool FinalizeGroup()
    {
        var group = _current;
        _current = new PacketGroup();
        if (group.SendLastUs <= group.SendFirstUs) return false;

        _groups.Add(group);
        if (_groups.Count > MaximumGroups)
            _groups.RemoveAt(0);
        return true;
    }

    private void PruneOldGroups(long latestSendTimeUs)
    {
        while (_groups.Count > 0 && latestSendTimeUs - _groups[0].SendFirstUs > MaximumGroupAgeUs)
            _groups.RemoveAt(0);
    }

    private void UpdateState()
    {
        var early = Measure(2, 200_000, 3, 300_000, 3, 300_000, 4, 400_000);
        var congested = Measure(4, 400_000, 5, 500_000, 6, 600_000, 6, 600_000);
        var latest = _groups[^1];
        // A long history can still have a rising trend after the latest group has flattened.
        HasFreshQueueGrowth |= congested.QueueJqr && _groups.Count > 1 &&
            latest.QueueDelayUs is { } newestDelay && _groups[^2].QueueDelayUs is { } previousDelay &&
            newestDelay - previousDelay >= MinimumFreshQueueRiseUs;
        HasFreshLoss |= congested.LossJqr && latest.LostPackets > 0 &&
            latest.LostPackets * 100L >= (latest.AckedPackets + latest.LostPackets) * (long)MinimumFreshLossPercent;

        var next = _state;
        switch (_state)
        {
            case State.Clear:
                if (early.QueueJqr || early.LossJqr)
                {
                    next = State.Warning;
                    LossDriven = early is { QueueJqr: false, LossJqr: true };
                }
                break;
            case State.Warning:
                if (congested.QueueJqr || congested.LossJqr)
                {
                    next = State.Congested;
                    LossDriven = congested is { QueueJqr: false, LossJqr: true };
                }
                else if (early is { QueueDqr: true, LossDqr: true })
                {
                    next = State.Clear;
                    LossDriven = false;
                }
                else if (early.QueueJqr || early.LossJqr)
                {
                    LossDriven = early is { QueueJqr: false, LossJqr: true };
                }
                break;
            case State.Congested:
                if (congested is { QueueDqr: true, LossDqr: true })
                {
                    next = State.Clear;
                    LossDriven = false;
                }
                else if (congested.QueueJqr || congested.LossJqr)
                {
                    LossDriven = congested is { QueueJqr: false, LossJqr: true };
                }
                break;
        }

        _state = next;
    }

    private Measurement Measure(int queueJqrGroups, long queueJqrDurationUs, int queueDqrGroups,
        long queueDqrDurationUs, int lossJqrGroups, long lossJqrDurationUs, int lossDqrGroups,
        long lossDqrDurationUs)
    {
        var queueJqr = MeasureQueue(queueJqrGroups, queueJqrDurationUs, EarlyDelayUs, true);
        var queueDqr = MeasureQueue(queueDqrGroups, queueDqrDurationUs, ClearDelayUs, false);
        var lossJqr = MeasureLoss(lossJqrGroups, lossJqrDurationUs, EarlyWeightedLoss, true);
        var lossDqr = MeasureLoss(lossDqrGroups, lossDqrDurationUs, ClearWeightedLoss, false);
        return new Measurement(queueJqr, queueDqr, lossJqr, lossDqr);
    }

    private bool MeasureQueue(int minimumGroups, long minimumDurationUs, long delayThresholdUs, bool requireTrend)
    {
        Span<long> delays = stackalloc long[MaximumGroups];
        var delayCount = 0;
        var latest = _groups.Count == 0 ? 0 : _groups[^1].SendLastUs;
        for (var index = _groups.Count - 1; index >= 0; index--)
        {
            var group = _groups[index];
            if (group.QueueDelayUs is not { } delayUs ||
                (requireTrend ? delayUs <= delayThresholdUs : delayUs >= delayThresholdUs))
                return false;
            delays[delayCount++] = delayUs;
            if (Triggered(delayCount, latest - group.SendFirstUs, minimumGroups, minimumDurationUs) &&
                (!requireTrend || delays[0] - delayUs >= MinimumQueueRiseUs &&
                    TrendCoefficient(delays[..delayCount]) > MinimumDelayTrend))
                return true;
        }

        return false;
    }

    private bool MeasureLoss(int minimumGroups, long minimumDurationUs, double threshold, bool requireHighLoss)
    {
        var count = 0;
        var lost = 0;
        var acked = 0;
        long minSendUs = 0;
        long maxSendUs = 0;

        for (var index = _groups.Count - 1; index >= 0; index--)
        {
            var group = _groups[index];
            count++;
            lost += group.LostPackets;
            acked += group.AckedPackets;
            if (minSendUs == 0 || group.SendFirstUs < minSendUs)
                minSendUs = group.SendFirstUs;
            maxSendUs = Math.Max(maxSendUs, group.SendLastUs);

            var durationUs = maxSendUs - minSendUs;
            if (!Triggered(count, durationUs, minimumGroups, minimumDurationUs))
                continue;

            var weightedLoss = WeightedLoss(lost, acked, durationUs);
            return requireHighLoss ? weightedLoss > threshold : weightedLoss < threshold;
        }

        return false;
    }

    private static bool Triggered(int groups, long durationUs, int minimumGroups, long minimumDurationUs) =>
        groups >= minimumGroups && durationUs >= minimumDurationUs;

    internal static double WeightedLoss(int lostPackets, int ackedPackets, long durationUs)
    {
        if (lostPackets < 0 || ackedPackets < 0 || durationUs < MinimumLossDurationUs)
            return 0;

        var totalPackets = lostPackets + ackedPackets;
        if (totalPackets == 0)
            return 0;

        var packetsPerSecond = totalPackets * 1_000_000d / durationUs;
        var durationBeyondBaseSeconds = Math.Max(0, durationUs - BaseLossDurationUs) / 1_000_000d;
        var minimumPacketsPerSecond = Math.Exp(-durationBeyondBaseSeconds) * BaseLossPacketsPerSecond;
        if (packetsPerSecond < minimumPacketsPerSecond)
            return 0;

        var lossRatio = (double)lostPackets / totalPackets;
        return lossRatio * Math.Log10(packetsPerSecond);
    }

    private static double TrendCoefficient(ReadOnlySpan<long> newestFirstDelays)
    {
        var concordant = 0;
        var discordant = 0;
        for (var newer = 0; newer < newestFirstDelays.Length - 1; newer++)
        {
            for (var older = newer + 1; older < newestFirstDelays.Length; older++)
            {
                if (newestFirstDelays[newer] > newestFirstDelays[older])
                    concordant++;
                else if (newestFirstDelays[newer] < newestFirstDelays[older])
                    discordant++;
            }
        }

        var pairs = concordant + discordant;
        return pairs == 0 ? newestFirstDelays.Length == 1 ? 1 : 0 :
            (double)(concordant - discordant) / pairs;
    }

    private enum State
    {
        Clear,
        Warning,
        Congested
    }

    /// <summary>Collects send and arrival measurements for one group of transport packets.</summary>
    private sealed class PacketGroup
    {
        public long SendFirstUs { get; private set; }
        public long SendLastUs { get; private set; }
        public long? QueueDelayUs { get; set; }
        public int AckedPackets { get; private set; }
        public int LostPackets { get; private set; }

        public void Add(TransportFeedbackSample sample)
        {
            if (SendFirstUs == 0 || sample.SendFirstUs < SendFirstUs)
                SendFirstUs = sample.SendFirstUs;
            SendLastUs = Math.Max(SendLastUs, sample.SendLastUs);
            AckedPackets += sample.Packets - sample.LostPackets;
            LostPackets += sample.LostPackets;
        }
    }

    private readonly record struct DelayMinimum(long SendUs, long OffsetUs);

    private readonly record struct Measurement(bool QueueJqr, bool QueueDqr, bool LossJqr, bool LossDqr);
}
