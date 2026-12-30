using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace VirtueSky.TextureCompressor.Editor
{
    public static class TextureScanner
    {
        private static readonly Regex GuidRegex = new Regex(@"guid:\s*([0-9a-f]{32})");

        /// <summary>Returns null when the user cancels.</summary>
        public static List<TextureEntry> Scan(string folder)
        {
            var entries = new List<TextureEntry>();
            try
            {
                EditorUtility.DisplayProgressBar("Texture Compressor", "Đang đọc lịch sử git...", 0f);
                var gitDates = ReadGitAddedDates(folder);
                var atlases = ReadAtlasPackables();
                string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder }).Distinct().ToArray();

                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (i % 20 == 0 && EditorUtility.DisplayCancelableProgressBar("Texture Compressor",
                            $"Đang scan {i}/{guids.Length}: {path}", (float)i / guids.Length))
                    {
                        return null;
                    }

                    if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;

                    var entry = new TextureEntry
                    {
                        Guid = guids[i],
                        Path = path,
                        Name = Path.GetFileNameWithoutExtension(path),
                        DateAdded = gitDates.TryGetValue(path, out DateTime date) ? date : File.GetCreationTime(path),
                        AtlasName = FindAtlas(path, atlases)
                    };
                    ReadImporter(entry, importer);
                    entries.Add(entry);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return entries;
        }

        /// <summary>Re-reads the import state from the asset, leaving the pending choice untouched.</summary>
        public static void Refresh(TextureEntry entry)
        {
            if (AssetImporter.GetAtPath(entry.Path) is TextureImporter importer) ReadImporter(entry, importer);
        }

        private static void ReadImporter(TextureEntry entry, TextureImporter importer)
        {
            entry.FileSize = new FileInfo(entry.Path).Length;
            importer.GetSourceTextureWidthAndHeight(out entry.SourceWidth, out entry.SourceHeight);
            entry.HasMipmaps = importer.mipmapEnabled;
            entry.HasAlpha = importer.alphaSource != TextureImporterAlphaSource.None &&
                             importer.DoesSourceTextureHaveAlpha();
            entry.TextureType = importer.textureType;
            entry.NpotScale = importer.npotScale;

            int defaultMaxSize = importer.GetDefaultPlatformTextureSettings().maxTextureSize;
            foreach (BuildTarget target in TextureCompressionService.AllTargets)
            {
                string platform = TextureCompressionService.PlatformName(target);
                TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
                bool explicitFormat = settings.overridden && settings.format != TextureImporterFormat.Automatic;
                entry.States[target] = new PlatformState
                {
                    Overridden = settings.overridden,
                    Format = explicitFormat ? settings.format : importer.GetAutomaticFormat(platform),
                    // Values stored on a non-overridden platform are stale; Unity uses the default ones.
                    MaxSize = settings.overridden ? settings.maxTextureSize : defaultMaxSize
                };
            }
        }

        /// <summary>
        /// Date each file first appeared in git. File creation time is only a fallback because cloning resets it.
        /// </summary>
        private static Dictionary<string, DateTime> ReadGitAddedDates(string folder)
        {
            var result = new Dictionary<string, DateTime>();
            try
            {
                var info = new ProcessStartInfo("git",
                    "-c core.quotepath=false log --diff-filter=A --no-renames --relative --format=@%at --name-only " +
                    $"-- \"{folder}\"")
                {
                    WorkingDirectory = Directory.GetCurrentDirectory(),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                using (Process process = Process.Start(info))
                {
                    DateTime date = default;
                    string line;
                    while ((line = process.StandardOutput.ReadLine()) != null)
                    {
                        if (line.Length == 0) continue;
                        if (line[0] == '@' && long.TryParse(line.Substring(1), out long seconds))
                        {
                            date = DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime;
                        }
                        else
                        {
                            // Log runs newest to oldest, so the last write is the earliest add.
                            result[line] = date;
                        }
                    }

                    process.WaitForExit();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[TextureCompressor] Không đọc được git, dùng ngày tạo file: {e.Message}");
            }

            return result;
        }

        /// <summary>Maps each packed asset or folder path to its atlas name.</summary>
        private static List<KeyValuePair<string, string>> ReadAtlasPackables()
        {
            var result = new List<KeyValuePair<string, string>>();
            foreach (string guid in AssetDatabase.FindAssets("t:SpriteAtlas", new[] { "Assets" }))
            {
                string atlasPath = AssetDatabase.GUIDToAssetPath(guid);
                string text = File.ReadAllText(atlasPath);
                int start = text.IndexOf("packables:", StringComparison.Ordinal);
                if (start < 0) continue;

                // The list ends at the first line that is not a "- {...}" item.
                using (var reader = new StringReader(text.Substring(start)))
                {
                    reader.ReadLine();
                    string line;
                    while ((line = reader.ReadLine()) != null && line.TrimStart().StartsWith("- "))
                    {
                        Match match = GuidRegex.Match(line);
                        string packed = match.Success ? AssetDatabase.GUIDToAssetPath(match.Groups[1].Value) : null;
                        if (string.IsNullOrEmpty(packed)) continue;
                        result.Add(new KeyValuePair<string, string>(packed,
                            Path.GetFileNameWithoutExtension(atlasPath)));
                    }
                }
            }

            return result;
        }

        private static string FindAtlas(string path, List<KeyValuePair<string, string>> atlases)
        {
            foreach (var pair in atlases)
            {
                if (path == pair.Key || path.StartsWith(pair.Key + "/", StringComparison.Ordinal)) return pair.Value;
            }

            return null;
        }
    }
}
