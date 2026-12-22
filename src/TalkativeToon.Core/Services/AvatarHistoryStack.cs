using System.Text.Json;
using System.Text.Json.Serialization;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

/// <summary>
/// Lightweight, snapshot-based Undo/Redo history stack for AvatarProfile edits
/// (nodes, groups, Z-index drag-drop, poses, mouth transforms, mouths, colors, physics).
/// Supports optional time-based coalescing so continuous slider/drag moves become a single Undo step.
/// </summary>
public sealed class AvatarHistoryStack
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly int _maxCapacity;
    private readonly List<string> _timeline = new();
    private int _currentIndex = -1;
    private DateTime _lastRecordUtc = DateTime.MinValue;
    private string? _lastCoalesceKey;

    public AvatarHistoryStack(int maxCapacity = 50)
    {
        _maxCapacity = Math.Clamp(maxCapacity, 2, 200);
    }

    public bool CanUndo => _currentIndex > 0;
    public bool CanRedo => _currentIndex >= 0 && _currentIndex < _timeline.Count - 1;
    public int UndoCount => Math.Max(0, _currentIndex);
    public int RedoCount => _currentIndex >= 0 ? Math.Max(0, _timeline.Count - 1 - _currentIndex) : 0;

    public void Initialize(AvatarProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _timeline.Clear();
        _timeline.Add(Serialize(profile));
        _currentIndex = 0;
        _lastRecordUtc = DateTime.MinValue;
        _lastCoalesceKey = null;
    }

    /// <summary>
    /// Records a new state snapshot. If <paramref name="coalesceKey"/> matches the previous
    /// key within <paramref name="coalesceWindowMs"/>, replaces the current tip instead of pushing
    /// a duplicate micro-step (ideal for continuous mouse drags and sliders).
    /// </summary>
    public bool RecordState(
        AvatarProfile profile,
        string? coalesceKey = null,
        double coalesceWindowMs = 450.0,
        DateTime? nowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var json = Serialize(profile);

        if (_currentIndex < 0 || _timeline.Count == 0)
        {
            _timeline.Clear();
            _timeline.Add(json);
            _currentIndex = 0;
            _lastRecordUtc = nowUtc ?? DateTime.UtcNow;
            _lastCoalesceKey = coalesceKey;
            return true;
        }

        // Ignore identical no-op saves
        if (string.Equals(_timeline[_currentIndex], json, StringComparison.Ordinal))
            return false;

        var now = nowUtc ?? DateTime.UtcNow;

        // Clear any redo branch ahead of current index
        if (_currentIndex < _timeline.Count - 1)
        {
            _timeline.RemoveRange(_currentIndex + 1, _timeline.Count - 1 - _currentIndex);
        }

        bool shouldCoalesce = !string.IsNullOrWhiteSpace(coalesceKey)
                              && string.Equals(coalesceKey, _lastCoalesceKey, StringComparison.Ordinal)
                              && _currentIndex > 0
                              && (now - _lastRecordUtc).TotalMilliseconds <= coalesceWindowMs;

        if (shouldCoalesce)
        {
            _timeline[_currentIndex] = json;
        }
        else
        {
            _timeline.Add(json);
            _currentIndex = _timeline.Count - 1;

            while (_timeline.Count > _maxCapacity)
            {
                _timeline.RemoveAt(0);
                _currentIndex--;
            }
        }

        _lastRecordUtc = now;
        _lastCoalesceKey = coalesceKey;
        return true;
    }

    public bool TryUndo(out AvatarProfile? restored)
    {
        restored = null;
        if (!CanUndo)
            return false;

        _currentIndex--;
        _lastCoalesceKey = null;
        restored = Deserialize(_timeline[_currentIndex]);
        return restored is not null;
    }

    public bool TryRedo(out AvatarProfile? restored)
    {
        restored = null;
        if (!CanRedo)
            return false;

        _currentIndex++;
        _lastCoalesceKey = null;
        restored = Deserialize(_timeline[_currentIndex]);
        return restored is not null;
    }

    private static string Serialize(AvatarProfile profile) =>
        JsonSerializer.Serialize(profile, SerializerOptions);

    private static AvatarProfile? Deserialize(string json)
    {
        var profile = JsonSerializer.Deserialize<AvatarProfile>(json, SerializerOptions);
        return profile is not null ? AvatarProfileMigrator.MigrateToCurrent(profile) : null;
    }
}
