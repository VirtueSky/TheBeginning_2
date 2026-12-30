using System;
using System.Collections.Generic;
using UnityEditor;

namespace VirtueSky.TextureCompressor.Editor
{
    public enum PlatformScope
    {
        AndroidAndIOS,
        Android,
        IOS
    }

    public enum TextureSortMode
    {
        Name,
        DateAdded,
        SizeDescending,
        SizeAscending
    }

    public enum SizeSource
    {
        Build,
        File
    }

    /// <summary>Import state of a texture on one platform, as it is on disk.</summary>
    public struct PlatformState
    {
        public bool Overridden;
        public TextureImporterFormat Format;
        public int MaxSize;
    }

    /// <summary>One row of the tool: a texture, its current state and the pending choice.</summary>
    public class TextureEntry
    {
        public string Guid;
        public string Path;
        public string Name;
        public DateTime DateAdded;
        public long FileSize;

        public int SourceWidth;
        public int SourceHeight;
        public bool HasMipmaps;
        public bool HasAlpha;
        public TextureImporterType TextureType;
        public TextureImporterNPOTScale NpotScale;
        public string AtlasName;

        public readonly Dictionary<BuildTarget, PlatformState> States = new Dictionary<BuildTarget, PlatformState>();

        public bool Selected;

        /// <summary>Null keeps the current format.</summary>
        public TextureImporterFormat? NewFormat;

        /// <summary>Why the tool suggested NewFormat; null when the user picked it.</summary>
        public string SuggestionReason;

        /// <summary>Zero keeps the current max size.</summary>
        public int NewMaxSize;

        public void ClearPending()
        {
            NewFormat = null;
            SuggestionReason = null;
            NewMaxSize = 0;
        }
    }
}
