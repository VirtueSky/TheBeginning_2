using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace VirtueSky.TextureCompressor.Editor
{
    /// <summary>Picks a format that shrinks a texture without going past a quality limit for its kind.</summary>
    public static class TextureFormatAdvisor
    {
        private const int LargeSide = 1024;

        // Finest to coarsest. Anything beyond 8x8 is visibly blocky, so it is never suggested.
        private static readonly TextureImporterFormat[] Candidates =
        {
            TextureImporterFormat.ASTC_5x5,
            TextureImporterFormat.ASTC_6x6,
            TextureImporterFormat.ASTC_8x8
        };

        /// <summary>Returns null when no candidate saves space, or the texture kind is not supported.</summary>
        public static TextureImporterFormat? Suggest(TextureEntry entry, PlatformScope scope, out string reason)
        {
            reason = null;
            BuildTarget[] targets = TextureCompressionService.Targets(scope);
            if (targets.Any(target => IsHdr(entry.States[target].Format))) return null;

            TextureImporterFormat finest;
            TextureImporterFormat coarsest = TextureImporterFormat.ASTC_8x8;
            switch (entry.TextureType)
            {
                case TextureImporterType.NormalMap:
                    finest = TextureImporterFormat.ASTC_5x5;
                    coarsest = TextureImporterFormat.ASTC_6x6;
                    reason = "normal map, cần giữ chi tiết";
                    break;
                case TextureImporterType.Sprite:
                case TextureImporterType.Default:
                    bool large = Mathf.Max(entry.SourceWidth, entry.SourceHeight) >= LargeSide;
                    finest = large && !entry.HasAlpha
                        ? TextureImporterFormat.ASTC_8x8
                        : TextureImporterFormat.ASTC_6x6;
                    reason = large && !entry.HasAlpha
                        ? "ảnh lớn không có alpha, nén mạnh ít bị lộ"
                        : entry.HasAlpha
                            ? "ảnh có alpha, cần giữ viền sắc nét"
                            : "ảnh nhỏ, cân bằng chất lượng và size";
                    break;
                default:
                    return null;
            }

            // Go coarser only when the preferred format would grow the texture on one of the platforms.
            int first = Array.IndexOf(Candidates, finest);
            int last = Array.IndexOf(Candidates, coarsest);
            for (int i = first; i <= last; i++)
            {
                Compare(entry, targets, Candidates[i], out bool smaller, out bool larger);
                if (larger) continue;
                if (!smaller) return null; // Already at the right level.
                if (i > first) reason += "; đã có platform dùng mức nén này nên chọn đồng nhất";
                return Candidates[i];
            }

            return null;
        }

        /// <summary>Whether the format shrinks or grows the texture on any of the platforms.</summary>
        private static void Compare(TextureEntry entry, BuildTarget[] targets, TextureImporterFormat format,
            out bool smaller, out bool larger)
        {
            smaller = false;
            larger = false;
            foreach (BuildTarget target in targets)
            {
                PlatformState state = entry.States[target];
                // Same max size on both sides, so only the format is compared.
                long before = TextureCompressionService.EstimateSize(entry, state.Format, state.MaxSize);
                long after = TextureCompressionService.EstimateSize(entry, format, state.MaxSize);
                smaller |= after < before;
                larger |= after > before;
            }
        }

        private static bool IsHdr(TextureImporterFormat format)
        {
            string name = format.ToString();
            return name.Contains("HDR") || name.Contains("BC6H") || name.Contains("Half") || name.Contains("Float");
        }
    }
}
