using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

public interface IAvatarProfileService
{
    string AvatarsDirectory { get; }
    AvatarProfile LoadOrCreateDefault(string? profilePath = null);
    void Save(AvatarProfile profile, string? customPath = null);
    string GetProfileFilePath(string avatarId);
}
