using SonyPodsWin.Protocol;

namespace SonyPodsWin.ViewModels;

public sealed partial class AppStateViewModel
{
    private readonly HashSet<string> _ready = new();
    private readonly HashSet<string> _timeouts = new();
    private readonly Dictionary<string, (long Id, bool Sent)> _queries = new();
    private long _sequence;
    public bool Ready(string key) => IsConnected && _ready.Contains(key);
    public string RetryLabel => string.Join("、", _timeouts);

    private void ResetSession()
    {
        _queries.Clear();
        _timeouts.Clear();
        _ready.Clear();
        _multipointSlot = null;
        BatteryPercent = null;
        AudioCodecLabel = FirmwareVersion = PairedDevicesText = AutoPowerOffText = "—";
        _eqBandSteps = Enumerable.Repeat(_eqCenter, _eqBandCount).ToArray();
    }

    private void RecordReply(TandemResponse response)
    {
        string? key = response switch
        {
            EqEbbResponse { BandSteps.Count: > 0 } => "均衡器",
            EqEbbResponse { ClearBass: not null } => "低音",
            GeneralSettingParamResponse p when p.Slot == _multipointSlot => "多点",
            NoiseControlResponse { ControlMode: not null } => "降噪",
            PlaybackVolumeResponse { PlayType: PlayInquiredType.MusicVolume } => "音量",
            SpeakToChatResponse => "智能免摘",
            UpscalingParamResponse => "DSEE",
            ConnectionQualityResponse => "连接质量",
            _ => null
        };
        if (key == null) return;
        if (response is NoiseControlResponse n)
        {
            if (n.NoiseAdaptive.HasValue) _ready.Add("自适应");
            if (n.AmbientMode.HasValue) _ready.Add("语音");
        }
        if (_queries.TryGetValue(key, out var q) && q.Sent) _queries.Remove(key);
        _ready.Add(key);
        _timeouts.Remove(key);
        OnPropertyChanged(nameof(RetryLabel));
    }

    // UI dispatcher owns the session. Superseded requests never replay a write.
    private async void Verify(string key, byte[] query)
    {
        long id = ++_sequence;
        _queries[key] = (id, false);
        foreach (int delay in new[] { 250, 1500, 2000 })
        {
            await Task.Delay(delay);
            if (!IsConnected || !_queries.TryGetValue(key, out var q) || q.Id != id) return;
            if (delay == 2000) break;
            _queries[key] = (id, true);
            Send(query);
        }
        _queries.Remove(key);
        _ready.Remove(key);
        _timeouts.Add(key);
        OnPropertyChanged(nameof(RetryLabel));
    }

    public void RefreshDevice()
    {
        if (IsConnected) QueryInitialState();
    }

    public void ResumeDevice()
    {
        _ble.CheckAfterResume();
        RefreshDevice();
    }
}
