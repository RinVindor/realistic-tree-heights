using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Keeps worldgen trees from growing into each other. The game picks about 70 random spots per 32x32 chunk
/// in dense forest and grows a tree on each, with no check for neighbours: fine for small vanilla crowns,
/// but at real size the crowns merge. Real trees stand about one crown width apart, because shaded
/// branches die back and crowded trees die off.
///
/// Every worldgen tree is given a crown radius from its generator's measured crown width
/// (<see cref="Defaults.CrownWidths"/>) and its size roll. A tree is skipped when its trunk would stand
/// closer to an earlier tree than <c>CrownSpacing</c> times the sum of their radii. Sparse forest, where
/// trees are already far apart, is unchanged.
///
/// The positions are kept in memory, per chunk, for the most recent chunks. Trees in chunks generated in
/// an earlier session are not known, so along such a border two trees can still end up close.
/// </summary>
public static class Spacing
{
    private const float DefaultCrownWidth = 10f;
    private const int ChunkSize = 32;
    private const int MaxChunks = 16384;

    private static readonly object locker = new();
    private static readonly Dictionary<long, List<(int x, int z, float r)>> trees = new();
    private static readonly Queue<long> order = new();
    private static float maxRadius;

    private static ICoreServerAPI sapi;
    private static float spacing;
    private static System.Func<string, float> crownScale;
    private static readonly Dictionary<ITreeGenerator, string> codes = new(ReferenceEqualityComparer.Instance);

    public static void Init(ICoreServerAPI api, float crownSpacing, System.Func<string, float> crownScaleFor)
    {
        sapi = api;
        spacing = crownSpacing;
        crownScale = crownScaleFor;
        Clear();
    }

    public static void Clear()
    {
        lock (locker)
        {
            trees.Clear();
            order.Clear();
            codes.Clear();
            maxRadius = 0;
        }
    }

    /// <summary>
    /// Harmony postfix on WgenTreeSupplier.GetRandomGenForClimate: worldgen trees (not shrubs) get a
    /// generator that checks for room first. The generator in the game's registry stays as it is, so
    /// saplings and /wgen tree are not affected.
    /// </summary>
    public static void AfterGetRandomGen(TreeGenProperties ___treeGenProps, TreeVariant[] gens, ref TreeGenInstance __result)
    {
        try
        {
            if (__result?.treeGen == null || spacing <= 0 || __result.treeGen is SpacedTree) return;
            if (___treeGenProps == null || !ReferenceEquals(gens, ___treeGenProps.TreeGens)) return;
            __result.treeGen = new SpacedTree(__result.treeGen, CodeOf(__result.treeGen));
        }
        catch (Exception e)
        {
            sapi?.Logger.Error("[RealisticTreeHeights] Tree spacing failed, trees are placed as the game does: {0}", e);
            spacing = 0;
        }
    }

    private static string CodeOf(ITreeGenerator gen)
    {
        lock (locker)
        {
            if (codes.TryGetValue(gen, out var code)) return code;
            code = null;
            if (sapi?.World?.TreeGenerators != null) foreach (var kv in sapi.World.TreeGenerators)
                if (ReferenceEquals(kv.Value, gen)) { code = kv.Key.ToString(); break; }
            codes[gen] = code;
            return code;
        }
    }

    /// <summary>Crown radius in blocks of a tree of this generator at this size roll.</summary>
    public static float Radius(string code, float size)
    {
        float width = DefaultCrownWidth, typical = 0.758f;
        if (code != null)
        {
            if (Defaults.CrownWidths.TryGetValue(code, out float w)) width = w;
            if (Defaults.TypicalSizes.TryGetValue(code, out float t) && t > 0) typical = t;
            width *= crownScale?.Invoke(code) ?? 1f;
        }
        // Branch lengths grow with the size roll, and so does the crown.
        return width / 2f * GameMath.Clamp(size / typical, 0.4f, 1.8f);
    }

    /// <summary>True, and the spot is taken, if a tree with this crown radius has room at (x, z).</summary>
    public static bool TryReserve(int x, int z, float r)
    {
        if (spacing <= 0) return true;
        lock (locker)
        {
            float reach = spacing * (r + maxRadius);
            int cx0 = (int)Math.Floor((x - reach) / ChunkSize), cx1 = (int)Math.Floor((x + reach) / ChunkSize);
            int cz0 = (int)Math.Floor((z - reach) / ChunkSize), cz1 = (int)Math.Floor((z + reach) / ChunkSize);
            for (int cx = cx0; cx <= cx1; cx++)
                for (int cz = cz0; cz <= cz1; cz++)
                {
                    if (!trees.TryGetValue(Key(cx, cz), out var list)) continue;
                    foreach (var t in list)
                    {
                        float min = spacing * (r + t.r);
                        int dx = t.x - x, dz = t.z - z;
                        if (dx * dx + dz * dz < min * min) return false;
                    }
                }

            long key = Key(Floor(x), Floor(z));
            if (!trees.TryGetValue(key, out var own))
            {
                trees[key] = own = new List<(int, int, float)>();
                order.Enqueue(key);
                if (order.Count > MaxChunks) trees.Remove(order.Dequeue());
            }
            own.Add((x, z, r));
            if (r > maxRadius) maxRadius = r;
            return true;
        }
    }

    private static int Floor(int v) => v >= 0 ? v / ChunkSize : (v + 1) / ChunkSize - 1;
    private static long Key(int cx, int cz) => ((long)cx << 32) | (uint)cz;

    /// <summary>A worldgen tree that only grows if it has room for its crown.</summary>
    private sealed class SpacedTree : ITreeGenerator
    {
        private readonly ITreeGenerator inner;
        private readonly string code;

        public SpacedTree(ITreeGenerator inner, string code)
        {
            this.inner = inner;
            this.code = code;
        }

        public void GrowTree(IBlockAccessor blockAccessor, BlockPos pos, TreeGenParams treeGenParams, IRandom random)
        {
            if (!TryReserve(pos.X, pos.Z, Radius(code, treeGenParams.size))) return;
            inner.GrowTree(blockAccessor, pos, treeGenParams, random);
        }
    }
}
