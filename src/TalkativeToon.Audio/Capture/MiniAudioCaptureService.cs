using System.Diagnostics.CodeAnalysis;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;
using TalkativeToon.Audio.Models;

namespace TalkativeToon.Audio.Capture;

/// <summary>
/// Cross-platform microphone capture powered by MiniAudio (SoundFlow):
/// WASAPI on Windows, PipeWire / PulseAudio / ALSA on Linux.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class MiniAudioCaptureService : IAudioCaptureService
{
    private readonly object _sync = new();
    private MiniAudioEngine? _engine;
    private AudioCaptureDevice? _captureDevice;
    private bool _disposed;

    public int SampleRate { get; }
    public bool IsCapturing { get; private set; }
    public string? ActiveDeviceId { get; private set; }

    public event EventHandler<float[]>? AudioSamplesReceived;

    public MiniAudioCaptureService(int sampleRate = 16000)
    {
        SampleRate = sampleRate;
    }

    private MiniAudioEngine EnsureEngine()
    {
        _engine ??= new MiniAudioEngine();
        _engine.UpdateAudioDevicesInfo();
        return _engine;
    }

    public IReadOnlyList<AudioInputDevice> GetInputDevices()
    {
        lock (_sync)
        {
            if (_disposed)
                return Array.Empty<AudioInputDevice>();

            try
            {
                var engine = EnsureEngine();
                var result = new List<AudioInputDevice>();
                int idx = 0;
                foreach (var dev in engine.CaptureDevices)
                {
                    var id = string.IsNullOrWhiteSpace(dev.Name) ? $"device-{idx}" : dev.Name;
                    result.Add(new AudioInputDevice(id, dev.Name, dev.IsDefault));
                    idx++;
                }

                return result;
            }
            catch
            {
                return Array.Empty<AudioInputDevice>();
            }
        }
    }

    public void Start(string? deviceId = null)
    {
        lock (_sync)
        {
            if (_disposed)
                return;

            StopInternal();

            var engine = EnsureEngine();
            var devices = engine.CaptureDevices;
            if (devices.Length == 0)
                return;

            DeviceInfo? selected = null;
            if (!string.IsNullOrWhiteSpace(deviceId))
            {
                foreach (var d in devices)
                {
                    if (string.Equals(d.Name, deviceId, StringComparison.OrdinalIgnoreCase))
                    {
                        selected = d;
                        break;
                    }
                }
            }

            selected ??= devices.FirstOrDefault(d => d.IsDefault);
            if (selected is null || string.IsNullOrWhiteSpace(selected.Value.Name))
            {
                selected = devices[0];
            }

            var format = new AudioFormat
            {
                SampleRate = SampleRate,
                Channels = 1,
                Format = SampleFormat.F32,
                Layout = ChannelLayout.Mono
            };

            _captureDevice = engine.InitializeCaptureDevice(selected, format);
            _captureDevice.OnAudioProcessed += HandleAudioProcessed;
            _captureDevice.Start();

            ActiveDeviceId = selected.Value.Name;
            IsCapturing = true;
        }
    }

    public void Stop()
    {
        lock (_sync)
        {
            StopInternal();
        }
    }

    private void StopInternal()
    {
        if (_captureDevice is not null)
        {
            _captureDevice.OnAudioProcessed -= HandleAudioProcessed;
            try
            {
                if (_captureDevice.IsRunning)
                    _captureDevice.Stop();
            }
            catch
            {
                // Ignore device shutdown race
            }

            _captureDevice.Dispose();
            _captureDevice = null;
        }

        IsCapturing = false;
    }

    private void HandleAudioProcessed(Span<float> samples, Capability capability)
    {
        if (samples.IsEmpty)
            return;

        AudioSamplesReceived?.Invoke(this, samples.ToArray());
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
                return;

            _disposed = true;
            StopInternal();
            _engine?.Dispose();
            _engine = null;
        }
    }
}
