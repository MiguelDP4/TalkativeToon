using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

public interface IVoiceProfileService
{
    string ProfilesDirectory { get; }
    VoiceProfile LoadOrCreateDefault(string? profilePath = null);
    void Save(VoiceProfile profile, string? customPath = null);
    string GetProfileFilePath(string profileId);
}
