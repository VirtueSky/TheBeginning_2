using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace VirtueSky.TextureCompressor.Editor
{
    public class CompressionReport
    {
        public readonly List<TextureEntry> Succeeded = new List<TextureEntry>();
        public readonly List<string> Errors = new List<string>();
        public bool Cancelled;
    }

    public static class TextureCompressionService
    {
        // Reimport runs in batches so that the user can cancel between them.
        private const int BatchSize = 20;
        private const string UndoFile = "Library/TextureCompressor/last-run.json";

        public static readonly BuildTarget[] AllTargets = { BuildTarget.Android, BuildTarget.iOS };

        public static readonly TextureImporterFormat[] Formats =
        {
            TextureImporterFormat.ASTC_4x4,
            TextureImporterFormat.ASTC_5x5,
            TextureImporterFormat.ASTC_6x6,
            TextureImporterFormat.ASTC_8x8,
            TextureImporterFormat.ASTC_10x10,
            TextureImporterFormat.ASTC_12x12,
            TextureImporterFormat.ETC2_RGBA8,
            TextureImporterFormat.RGBA32
        };

        public static readonly int[] MaxSizes = { 32, 64, 128, 256, 512, 1024, 2048, 4096 };

        public static BuildTarget[] Targets(PlatformScope scope)
        {
            switch (scope)
            {
                case PlatformScope.Android: return new[] { BuildTarget.Android };
                case PlatformScope.IOS: return new[] { BuildTarget.iOS };
                default: return AllTargets;
            }
        }

        public static string PlatformName(BuildTarget target)
        {
            return target == BuildTarget.iOS
                ? NamedBuildTarget.iOS.TargetName
                : NamedBuildTarget.Android.TargetName;
        }

        public static string FormatLabel(TextureImporterFormat format)
        {
            return format.ToString().Replace('_', ' ');
        }

        public static bool HasChange(TextureEntry entry, PlatformScope scope)
        {
            return Targets(scope).Any(target => HasChange(entry, target));
        }

        private static bool HasChange(TextureEntry entry, BuildTarget target)
        {
            PlatformState state = entry.States[target];
            if (entry.NewFormat.HasValue && (!state.Overridden || state.Format != entry.NewFormat.Value)) return true;
            return entry.NewMaxSize > 0 && state.MaxSize != entry.NewMaxSize;
        }

        /// <summary>Texture data size on the target. Crunched formats are reported before crunching.</summary>
        public static long EstimateSize(TextureEntry entry, BuildTarget target, bool pending)
        {
            PlatformState state = entry.States[target];
            TextureImporterFormat format = pending && entry.NewFormat.HasValue ? entry.NewFormat.Value : state.Format;
            int maxSize = pending && entry.NewMaxSize > 0 ? entry.NewMaxSize : state.MaxSize;
            return EstimateSize(entry, format, maxSize);
        }

        public static long EstimateSize(TextureEntry entry, TextureImporterFormat format, int maxSize)
        {
            if ((int)format <= 0 || entry.SourceWidth <= 0 || entry.SourceHeight <= 0) return 0;

            int width = ApplyNpot(entry.SourceWidth, entry.NpotScale);
            int height = ApplyNpot(entry.SourceHeight, entry.NpotScale);
            float scale = Mathf.Min(1f, (float)maxSize / Mathf.Max(width, height));
            width = Mathf.Max(1, Mathf.RoundToInt(width * scale));
            height = Mathf.Max(1, Mathf.RoundToInt(height * scale));

            // Explicit importer formats share their numeric values with TextureFormat.
            long size = GraphicsFormatUtility.ComputeMipmapSize(width, height, (TextureFormat)(int)format);
            return entry.HasMipmaps ? size * 4 / 3 : size;
        }

        private static int ApplyNpot(int size, TextureImporterNPOTScale scale)
        {
            switch (scale)
            {
                case TextureImporterNPOTScale.ToNearest: return Mathf.ClosestPowerOfTwo(size);
                case TextureImporterNPOTScale.ToLarger: return Mathf.NextPowerOfTwo(size);
                case TextureImporterNPOTScale.ToSmaller:
                    int next = Mathf.NextPowerOfTwo(size);
                    return next == size ? size : next / 2;
                default: return size;
            }
        }

        public static string GetWarning(TextureEntry entry, PlatformScope scope)
        {
            var warnings = new List<string>();
            if (entry.AtlasName != null)
            {
                warnings.Add($"Thuộc atlas '{entry.AtlasName}': khi atlas được pack, format của atlas sẽ được dùng.");
            }

            BuildTarget[] targets = Targets(scope);
            bool usesEtc2 = targets.Any(t => EffectiveFormat(entry, t) == TextureImporterFormat.ETC2_RGBA8);
            if (usesEtc2 && entry.NpotScale == TextureImporterNPOTScale.None &&
                (entry.SourceWidth % 4 != 0 || entry.SourceHeight % 4 != 0))
            {
                warnings.Add($"ETC2 cần cạnh chia hết cho 4 (ảnh gốc {entry.SourceWidth}x{entry.SourceHeight}).");
            }

            if (entry.TextureType == TextureImporterType.NormalMap && targets.Any(t =>
                    EffectiveFormat(entry, t) is TextureImporterFormat.ASTC_8x8 or TextureImporterFormat.ASTC_10x10
                        or TextureImporterFormat.ASTC_12x12))
            {
                warnings.Add("Normal map dễ bị vỡ với ASTC 8x8 trở lên.");
            }

            return string.Join("\n", warnings);
        }

        private static TextureImporterFormat EffectiveFormat(TextureEntry entry, BuildTarget target)
        {
            return entry.NewFormat ?? entry.States[target].Format;
        }

        public static CompressionReport Apply(IReadOnlyList<TextureEntry> entries, PlatformScope scope)
        {
            var report = new CompressionReport();
            var undo = new UndoData();
            BuildTarget[] targets = Targets(scope);

            try
            {
                for (int start = 0; start < entries.Count; start += BatchSize)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Texture Compressor",
                            $"Đang compress {start}/{entries.Count}", (float)start / entries.Count))
                    {
                        report.Cancelled = true;
                        break;
                    }

                    ApplyBatch(entries.Skip(start).Take(BatchSize), targets, report, undo);
                    if (undo.items.Count > 0) SaveUndo(undo);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return report;
        }

        private static void ApplyBatch(IEnumerable<TextureEntry> batch, BuildTarget[] targets,
            CompressionReport report, UndoData undo)
        {
            var written = new List<TextureEntry>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (TextureEntry entry in batch)
                {
                    try
                    {
                        string metaPath = entry.Path + ".meta";
                        string before = File.ReadAllText(metaPath);
                        WriteSettings(entry, targets);
                        undo.items.Add(new UndoItem
                        {
                            guid = entry.Guid,
                            before = before,
                            after = File.ReadAllText(metaPath)
                        });
                        written.Add(entry);
                    }
                    catch (Exception e)
                    {
                        report.Errors.Add($"{entry.Path}: {e.Message}");
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            foreach (TextureEntry entry in written)
            {
                TextureScanner.Refresh(entry);
                if (targets.Any(target => HasChange(entry, target)))
                {
                    report.Errors.Add($"{entry.Path}: setting không được Unity giữ lại sau khi import.");
                    continue;
                }

                entry.ClearPending();
                report.Succeeded.Add(entry);
            }
        }

        private static void WriteSettings(TextureEntry entry, BuildTarget[] targets)
        {
            var importer = AssetImporter.GetAtPath(entry.Path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("không tìm thấy TextureImporter.");

            BuildTarget[] changed = targets.Where(target => HasChange(entry, target)).ToArray();

            // Validate every platform first so that a texture is never left half configured.
            foreach (BuildTarget target in changed)
            {
                if (entry.NewFormat.HasValue &&
                    !TextureImporter.IsPlatformTextureFormatValid(importer.textureType, target, entry.NewFormat.Value))
                {
                    throw new InvalidOperationException(
                        $"{FormatLabel(entry.NewFormat.Value)} không hợp lệ trên {target} với loại {importer.textureType}.");
                }
            }

            foreach (BuildTarget target in changed)
            {
                string platform = PlatformName(target);
                TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
                if (!settings.overridden)
                {
                    // Start from what the platform actually used until now, not its stale stored values.
                    importer.GetDefaultPlatformTextureSettings().CopyTo(settings);
                    settings.name = platform;
                    settings.overridden = true;
                }

                if (entry.NewFormat.HasValue)
                {
                    settings.format = entry.NewFormat.Value;
                    settings.crunchedCompression = false;
                }

                if (entry.NewMaxSize > 0) settings.maxTextureSize = entry.NewMaxSize;
                importer.SetPlatformTextureSettings(settings);
            }

            EditorUtility.SetDirty(importer);
            AssetDatabase.WriteImportSettingsIfDirty(entry.Path);
            AssetDatabase.ImportAsset(entry.Path);
        }

        #region Undo

        [Serializable]
        private class UndoItem
        {
            public string guid;
            public string before;
            public string after;
        }

        [Serializable]
        private class UndoData
        {
            public List<UndoItem> items = new List<UndoItem>();
        }

        public static bool CanUndo => File.Exists(UndoFile);

        /// <summary>Restores the .meta files of the last run. Files edited since then are left alone.</summary>
        public static int UndoLastRun(List<string> skipped)
        {
            var data = JsonUtility.FromJson<UndoData>(File.ReadAllText(UndoFile));
            int restored = 0;
            foreach (UndoItem item in data.items)
            {
                string path = AssetDatabase.GUIDToAssetPath(item.guid);
                string metaPath = path + ".meta";
                if (string.IsNullOrEmpty(path) || !File.Exists(metaPath))
                {
                    skipped.Add($"{item.guid}: asset không còn tồn tại.");
                    continue;
                }

                if (File.ReadAllText(metaPath) != item.after)
                {
                    skipped.Add($"{path}: .meta đã bị sửa sau lần compress.");
                    continue;
                }

                File.WriteAllText(metaPath, item.before);
                restored++;
            }

            File.Delete(UndoFile);
            AssetDatabase.Refresh();
            return restored;
        }

        private static void SaveUndo(UndoData data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(UndoFile));
            File.WriteAllText(UndoFile, JsonUtility.ToJson(data));
        }

        #endregion
    }
}
