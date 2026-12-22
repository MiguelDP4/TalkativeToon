using TalkativeToon.Audio.Capture;
using TalkativeToon.Audio.Dsp;
using TalkativeToon.Audio.Models;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Audio.Pipeline;

/// <summary>
/// Connects cross-platform microphone capture to overlapping spectral MFCC analysis,
/// guided phoneme calibration, and anti-flicker phoneme classification.
/// </summary>
public sealed class PhonemeAudioEngine : IDisposable
{
    private readonly IAudioCaptureService _captureService;
    private readonly MfccExtractor _extractor;
    private readonly PhonemeClassifier _classifier;
    private readonly VoiceCalibrator _calibrator;
    private readonly int _frameSize;
    private readonly int _hopSize;
    private readonly float[] _ringBuffer;
    private readonly object _sync = new();

    private int _bufferedSamples;
    private double _elapsedMs;
    private VoiceProfile _voiceProfile;
    private AudioDetectorConfig _config;
    private bool _disposed;

    public bool IsRunning => _captureService.IsCapturing;
    public bool IsCalibrating => _calibrator.IsCalibrating;
    public string? CalibratingPhonemeId => _calibrator.TargetPhonemeId;
    public int CalibrationCapturedFrames => _calibrator.CapturedFrameCount;
    public VoiceProfile VoiceProfile => _voiceProfile;
    public AudioDetectorConfig Config => _config;

    public event EventHandler<PhonemeDetectionResult>? PhonemeDetected;

    public PhonemeAudioEngine(
        IAudioCaptureService captureService,
        VoiceProfile? voiceProfile = null,
        AudioDetectorConfig? config = null,
        int frameSize = 512,
        int hopSize = 256)
    {
        _captureService = captureService ?? throw new ArgumentNullException(nameof(captureService));
        _voiceProfile = voiceProfile ?? VoiceProfile.CreateDefault();
        _config = config ?? new AudioDetectorConfig();
        _frameSize = frameSize;
        _hopSize = Math.Clamp(hopSize, 64, frameSize);

        _extractor = new MfccExtractor(_captureService.SampleRate, _frameSize, _voiceProfile.MfccCount);
        _classifier = new PhonemeClassifier(_voiceProfile);
        _calibrator = new VoiceCalibrator();
        _ringBuffer = new float[_frameSize];

        _captureService.AudioSamplesReceived += OnAudioSamplesReceived;
    }

    public IReadOnlyList<AudioInputDevice> GetInputDevices() => _captureService.GetInputDevices();

    public void Start(string? deviceId = null)
    {
        lock (_sync)
        {
            _bufferedSamples = 0;
            _elapsedMs = 0;
            _classifier.Reset(_voiceProfile);
        }

        _captureService.Start(deviceId);
    }

    public void Stop()
    {
        _captureService.Stop();
    }

    public void UpdateConfig(AudioDetectorConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        lock (_sync)
        {
            _config = config;
        }
    }

    public void SetVoiceProfile(VoiceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        lock (_sync)
        {
            _voiceProfile = profile;
            _classifier.Reset(_voiceProfile);
        }
    }

    public void BeginCalibration(string phonemeId)
    {
        lock (_sync)
        {
            _calibrator.BeginCalibration(phonemeId);
        }
    }

    public bool CompleteCalibration()
    {
        lock (_sync)
        {
            return _calibrator.CompleteCalibration(_voiceProfile);
        }
    }

    public void CancelCalibration()
    {
        lock (_sync)
        {
            _calibrator.Cancel();
        }
    }

    public void ProcessSamples(ReadOnlySpan<float> samples)
    {
        List<PhonemeDetectionResult>? results = null;

        lock (_sync)
        {
            int offset = 0;
            while (offset < samples.Length)
            {
                int space = _frameSize - _bufferedSamples;
                int toCopy = Math.Min(space, samples.Length - offset);
                samples.Slice(offset, toCopy).CopyTo(_ringBuffer.AsSpan(_bufferedSamples, toCopy));
                _bufferedSamples += toCopy;
                offset += toCopy;

                if (_bufferedSamples == _frameSize)
                {
                    var features = _extractor.Extract(_ringBuffer);
                    _elapsedMs += (_hopSize * 1000.0) / _captureService.SampleRate;

                    if (_calibrator.IsCalibrating)
                    {
                        _calibrator.TryAddFrame(features, _config.NoiseGateThresholdDb);
                    }

                    var detection = _classifier.Classify(features, _voiceProfile, _config, _elapsedMs);
                    results ??= new List<PhonemeDetectionResult>();
                    results.Add(detection);

                    // Shift overlapping tail forward
                    int remaining = _frameSize - _hopSize;
                    Array.Copy(_ringBuffer, _hopSize, _ringBuffer, 0, remaining);
                    _bufferedSamples = remaining;
                }
            }
        }

        if (results is not null)
        {
            foreach (var r in results)
            {
                PhonemeDetected?.Invoke(this, r);
            }
        }
    }

    private void OnAudioSamplesReceived(object? sender, float[] samples)
    {
        if (!_disposed && samples.Length > 0)
        {
            ProcessSamples(samples);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _captureService.AudioSamplesReceived -= OnAudioSamplesReceived;
        _captureService.Dispose();
    }
}
