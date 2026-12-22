using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

public interface IAvatarPackageService
{
    void ExportAvatar(AvatarProfile avatar, string outputTtoonPath);
    AvatarProfile ImportAvatar(string ttoonPath, string extractRootDirectory);
}

/// <summary>
/// Exports and imports portable .ttoon (ZIP) avatar bundles containing avatar.json
/// and all referenced body images, PNG sequences, blink frames, and mouth sprites.
/// </summary>
public sealed class ZipAvatarPackageService : IAvatarPackageService
{
    private const string ManifestFileName = "avatar.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public void ExportAvatar(AvatarProfile avatar, string outputTtoonPath)
    {
        ArgumentNullException.ThrowIfNull(avatar);
        if (string.IsNullOrWhiteSpace(outputTtoonPath))
            throw new ArgumentException("Output path is required.", nameof(outputTtoonPath));

        var dir = Path.GetDirectoryName(outputTtoonPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var tempZipPath = outputTtoonPath + ".tmp";
        if (File.Exists(tempZipPath))
            File.Delete(tempZipPath);

        var pathMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int assetCounter = 0;

        string PackAsset(string originalPath, ZipArchive archive)
        {
            if (string.IsNullOrWhiteSpace(originalPath) || !File.Exists(originalPath))
                return originalPath;

            if (pathMap.TryGetValue(originalPath, out var existing))
                return existing;

            assetCounter++;
            var safeFileName = Path.GetFileName(originalPath);
            var entryName = $"assets/{assetCounter:D4}_{safeFileName}";
            archive.CreateEntryFromFile(originalPath, entryName, CompressionLevel.Optimal);
            pathMap[originalPath] = entryName;
            return entryName;
        }

        using (var archive = ZipFile.Open(tempZipPath, ZipArchiveMode.Create))
        {
            var portable = new AvatarProfile
            {
                SchemaVersion = AvatarProfileMigrator.CurrentSchemaVersion,
                Id = avatar.Id,
                Name = avatar.Name,
                DefaultPoseId = avatar.DefaultPoseId,
                Phonemes = avatar.Phonemes.Select(p => new PhonemeDefinition
                {
                    Id = p.Id,
                    Name = p.Name,
                    IsSilence = p.IsSilence
                }).ToList()
            };

            foreach (var kv in avatar.DefaultMouthPaths)
            {
                portable.DefaultMouthPaths[kv.Key] = PackAsset(kv.Value, archive);
            }

            foreach (var pose in avatar.Poses)
            {
                var poseCopy = new PoseDefinition
                {
                    Id = pose.Id,
                    Name = pose.Name,
                    BodyMediaType = pose.BodyMediaType,
                    BodySourcePaths = pose.BodySourcePaths.Select(p => PackAsset(p, archive)).ToList(),
                    Fps = pose.Fps,
                    MouthTransform = new MouthTransform
                    {
                        OffsetX = pose.MouthTransform.OffsetX,
                        OffsetY = pose.MouthTransform.OffsetY,
                        ScaleX = pose.MouthTransform.ScaleX,
                        ScaleY = pose.MouthTransform.ScaleY,
                        RotationDegrees = pose.MouthTransform.RotationDegrees
                    },
                    BounceEnabled = pose.BounceEnabled,
                    BounceIntensity = pose.BounceIntensity,
                    BlinkEnabled = pose.BlinkEnabled,
                    BlinkEyesClosedPath = string.IsNullOrWhiteSpace(pose.BlinkEyesClosedPath)
                        ? null
                        : PackAsset(pose.BlinkEyesClosedPath, archive),
                    HotkeyGesture = pose.HotkeyGesture,
                    HotkeyMode = pose.HotkeyMode,
                    VideoChromaKeyEnabled = pose.VideoChromaKeyEnabled,
                    VideoChromaKeyHex = pose.VideoChromaKeyHex
                };

                foreach (var ov in pose.MouthOverrides)
                {
                    poseCopy.MouthOverrides[ov.Key] = PackAsset(ov.Value, archive);
                }

                portable.Poses.Add(poseCopy);
            }

            foreach (var accessory in avatar.DanglingAccessories)
            {
                var accCopy = accessory.Clone();
                accCopy.ImagePath = PackAsset(accessory.ImagePath, archive);
                portable.DanglingAccessories.Add(accCopy);
            }

            foreach (var node in avatar.Nodes)
            {
                var nodeCopy = node.Clone();
                nodeCopy.ImagePath = PackAsset(node.ImagePath, archive);
                var packedMouths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in node.MouthPaths)
                {
                    packedMouths[kv.Key] = PackAsset(kv.Value, archive);
                }
                nodeCopy.MouthPaths = packedMouths;
                portable.Nodes.Add(nodeCopy);
            }

            var manifestEntry = archive.CreateEntry(ManifestFileName, CompressionLevel.Optimal);
            using var writer = new StreamWriter(manifestEntry.Open());
            writer.Write(JsonSerializer.Serialize(portable, SerializerOptions));
        }

        File.Move(tempZipPath, outputTtoonPath, overwrite: true);
    }

    public AvatarProfile ImportAvatar(string ttoonPath, string extractRootDirectory)
    {
        if (string.IsNullOrWhiteSpace(ttoonPath) || !File.Exists(ttoonPath))
            throw new FileNotFoundException("Avatar package (.ttoon) not found.", ttoonPath);

        if (string.IsNullOrWhiteSpace(extractRootDirectory))
            throw new ArgumentException("Extract root directory is required.", nameof(extractRootDirectory));

        var packageFolder = Path.Combine(
            extractRootDirectory,
            $"imported_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..6]}");
        Directory.CreateDirectory(packageFolder);
        var fullRoot = Path.GetFullPath(packageFolder);

        using (var archive = ZipFile.OpenRead(ttoonPath))
        {
            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                var destinationPath = Path.GetFullPath(Path.Combine(fullRoot, entry.FullName));
                if (!destinationPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Unsafe entry path detected in package: {entry.FullName}");

                var entryDir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrWhiteSpace(entryDir))
                    Directory.CreateDirectory(entryDir);

                entry.ExtractToFile(destinationPath, overwrite: true);
            }
        }

        var manifestPath = Path.Combine(fullRoot, ManifestFileName);
        if (!File.Exists(manifestPath))
            throw new InvalidDataException("Invalid .ttoon package: missing avatar.json manifest.");

        var json = File.ReadAllText(manifestPath);
        var imported = JsonSerializer.Deserialize<AvatarProfile>(json, SerializerOptions)
            ?? throw new InvalidDataException("Invalid .ttoon package: corrupted avatar.json.");

        string ResolveAsset(string relativeOrPath)
        {
            if (string.IsNullOrWhiteSpace(relativeOrPath))
                return relativeOrPath;

            var candidate = Path.GetFullPath(Path.Combine(fullRoot, relativeOrPath));
            return File.Exists(candidate) ? candidate : relativeOrPath;
        }

        var resolvedDefaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in imported.DefaultMouthPaths)
        {
            resolvedDefaults[kv.Key] = ResolveAsset(kv.Value);
        }

        imported.DefaultMouthPaths = resolvedDefaults;

        foreach (var pose in imported.Poses)
        {
            pose.BodySourcePaths = pose.BodySourcePaths.Select(ResolveAsset).ToList();
            if (!string.IsNullOrWhiteSpace(pose.BlinkEyesClosedPath))
                pose.BlinkEyesClosedPath = ResolveAsset(pose.BlinkEyesClosedPath);

            var resolvedOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var ov in pose.MouthOverrides)
            {
                resolvedOverrides[ov.Key] = ResolveAsset(ov.Value);
            }

            pose.MouthOverrides = resolvedOverrides;
        }

        foreach (var accessory in imported.DanglingAccessories)
        {
            accessory.ImagePath = ResolveAsset(accessory.ImagePath);
        }

        foreach (var node in imported.Nodes)
        {
            node.ImagePath = ResolveAsset(node.ImagePath);
            var resolvedNodeMouths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in node.MouthPaths)
            {
                resolvedNodeMouths[kv.Key] = ResolveAsset(kv.Value);
            }
            node.MouthPaths = resolvedNodeMouths;
        }

        return AvatarProfileMigrator.MigrateToCurrent(imported);
    }
}
