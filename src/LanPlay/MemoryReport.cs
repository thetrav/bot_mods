using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BookOfTravels.LanPlay
{
    /// <summary>
    /// One-off breakdown of what the server holds in memory, by asset type (--lan-memory-report).
    /// Profiler.GetRuntimeMemorySizeLong returns 0 in release players, so sizes are estimated from
    /// asset metadata. Expensive (walks every loaded object), so only on request.
    /// </summary>
    internal static class MemoryReport
    {
        /// <summary>Logs Unity's allocated memory after every scene load, to show which levels are heavy.</summary>
        public static void TrackSceneLoads()
        {
            var last = Profiler.GetTotalAllocatedMemoryLong();
            Plugin.Log.LogInfo($"Scene memory: baseline {Mb(last)}");
            SceneManager.sceneLoaded += (scene, mode) =>
            {
                var now = Profiler.GetTotalAllocatedMemoryLong();
                Plugin.Log.LogInfo($"Scene memory: +{Mb(now - last),8} -> {Mb(now),9}  {scene.name} ({scene.rootCount} roots)");
                last = now;
            };
        }

        public static void Log()
        {
            var sb = new StringBuilder("Memory report\n");
            sb.AppendLine($"  Unity allocated/reserved: {Mb(Profiler.GetTotalAllocatedMemoryLong())} / {Mb(Profiler.GetTotalReservedMemoryLong())}");
            sb.AppendLine($"  Mono heap used/size     : {Mb(Profiler.GetMonoUsedSizeLong())} / {Mb(Profiler.GetMonoHeapSizeLong())}");
            sb.AppendLine($"  Graphics driver (est.)  : {Mb(Profiler.GetAllocatedMemoryForGraphicsDriver())}");
            sb.AppendLine($"  Loaded scenes           : {SceneManager.sceneCount}");

            var textures = Resources.FindObjectsOfTypeAll<Texture2D>();
            var texBytes = textures.Select(t => (t, bytes: Estimate(t))).OrderByDescending(x => x.bytes).ToList();
            sb.AppendLine($"  Texture2D     : {textures.Length,7} objects, ~{Mb(texBytes.Sum(x => x.bytes))}" +
                          $" (readable/CPU copy: {textures.Count(t => t.isReadable)})");

            var other = Resources.FindObjectsOfTypeAll<Texture>().Where(t => !(t is Texture2D)).ToArray();
            sb.AppendLine($"  Other textures: {other.Length,7} objects, ~{Mb(other.Sum(t => (long)t.width * t.height * 4))} (assumes 4 B/px)");

            var meshes = Resources.FindObjectsOfTypeAll<Mesh>();
            sb.AppendLine($"  Mesh          : {meshes.Length,7} objects, ~{Mb(meshes.Sum(Estimate))} (readable: {meshes.Count(m => m.isReadable)})");

            var clips = Resources.FindObjectsOfTypeAll<AudioClip>();
            sb.AppendLine($"  AudioClip     : {clips.Length,7} objects, ~{Mb(clips.Sum(Estimate))} if fully decompressed " +
                          $"(loaded: {clips.Count(c => c.loadState == AudioDataLoadState.Loaded)}, " +
                          $"decompress-on-load: {clips.Count(c => c.loadType == AudioClipLoadType.DecompressOnLoad)})");

            CountOnly<AnimationClip>(sb, "AnimationClip");
            CountOnly<Material>(sb, "Material");
            CountOnly<Shader>(sb, "Shader");
            CountOnly<TerrainData>(sb, "TerrainData");
            CountOnly<GameObject>(sb, "GameObject");
            CountOnly<Component>(sb, "Component");
            CountOnly<ScriptableObject>(sb, "ScriptableObj");

            sb.AppendLine("  Components by type (top 15):");
            foreach (var g in Resources.FindObjectsOfTypeAll<Component>().GroupBy(c => c.GetType().Name)
                         .OrderByDescending(g => g.Count()).Take(15))
                sb.AppendLine($"    {g.Count(),8}  {g.Key}");

            sb.AppendLine("  Largest textures:");
            foreach (var (t, bytes) in texBytes.Take(15))
                sb.AppendLine($"    {Mb(bytes),9}  {t.width}x{t.height} {t.format} mips={t.mipmapCount} '{t.name}'");

            sb.AppendLine("  Texture totals by format:");
            foreach (var g in texBytes.GroupBy(x => x.t.format).OrderByDescending(g => g.Sum(x => x.bytes)).Take(10))
                sb.AppendLine($"    {Mb(g.Sum(x => x.bytes)),9}  {g.Count(),6} x {g.Key}");

            Plugin.Log.LogInfo(sb.ToString());
        }

        private static void CountOnly<T>(StringBuilder sb, string label) where T : Object =>
            sb.AppendLine($"  {label,-14}: {Resources.FindObjectsOfTypeAll<T>().Length,7} objects");

        private static long Estimate(Texture2D t)
        {
            double bpp = BytesPerPixel(t.format);
            var mipFactor = t.mipmapCount > 1 ? 4.0 / 3.0 : 1.0;
            return (long)(t.width * (double)t.height * bpp * mipFactor);
        }

        private static long Estimate(Mesh m)
        {
            long stride = 0;
            for (var i = 0; i < m.vertexBufferCount; i++)
                stride += m.GetVertexBufferStride(i);
            long indices = 0;
            for (var i = 0; i < m.subMeshCount; i++)
                indices += m.GetIndexCount(i);
            return m.vertexCount * stride + indices * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
        }

        private static long Estimate(AudioClip c) => (long)c.samples * c.channels * 2;

        private static double BytesPerPixel(TextureFormat f)
        {
            switch (f)
            {
                case TextureFormat.DXT1: case TextureFormat.BC4: case TextureFormat.DXT1Crunched:
                case TextureFormat.ETC_RGB4: case TextureFormat.ETC2_RGB:
                    return 0.5;
                case TextureFormat.DXT5: case TextureFormat.BC5: case TextureFormat.BC6H: case TextureFormat.BC7:
                case TextureFormat.DXT5Crunched: case TextureFormat.ETC2_RGBA8:
                case TextureFormat.Alpha8: case TextureFormat.R8:
                    return 1;
                case TextureFormat.RGB565: case TextureFormat.RGBA4444: case TextureFormat.ARGB4444:
                case TextureFormat.R16: case TextureFormat.RHalf: case TextureFormat.RG16:
                    return 2;
                case TextureFormat.RGB24:
                    return 3;
                case TextureFormat.RGHalf: case TextureFormat.RFloat:
                    return 4;
                case TextureFormat.RGBAHalf: case TextureFormat.RGFloat:
                    return 8;
                case TextureFormat.RGBAFloat:
                    return 16;
                default:
                    return 4;
            }
        }

        private static string Mb(long bytes) => $"{bytes / (1024.0 * 1024.0):N0} MB";
    }
}
