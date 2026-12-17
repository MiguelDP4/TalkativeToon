using TalkativeToon.Core.Models;
using TalkativeToon.Media.Models;

namespace TalkativeToon.Media.Decoders;

public interface IMediaDecoder
{
    BodyMediaType DetectMediaType(IReadOnlyList<string> sourcePaths);
    DecodedMediaClip Decode(IReadOnlyList<string> sourcePaths, double sequenceFps = 24.0);
}
