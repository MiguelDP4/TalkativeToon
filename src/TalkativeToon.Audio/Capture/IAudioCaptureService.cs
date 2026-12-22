using TalkativeToon.Audio.Models;

namespace TalkativeToon.Audio.Capture;

public interface IAudioCaptureService : IDisposable
{
    int SampleRate { get; }
    bool IsCapturing { get; }
    string? ActiveDeviceId { get; }

    event EventHandler<float[]>? AudioSamplesReceived;

    IReadOnlyList<AudioInputDevice> GetInputDevices();
    void Start(string? deviceId = null);
    void Stop();
}
