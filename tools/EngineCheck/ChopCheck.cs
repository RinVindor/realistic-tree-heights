using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;
using RealisticTreeHeights;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

/// <summary>
/// Grows trees, chops them at the foot with the game's own ItemAxe.FindTree and measures what stays standing.
/// The axe follows the block attributes treeFellingGroupCode and treeFellingGroupSpreadIndex, so the blocks
/// here take those from the game's block files.
/// </summary>
public static class ChopCheck
{
    /// <summary>The axe takes about this many blocks at most, whatever the tree (ItemAxe.FindTree).</summary>
    private const int AxeLimit = 2500;

    /// <param name="LogsLeftTrees">Trees with logs left above the stump. (With a 2x2 trunk the axe leaves the other logs at the
    /// height you chop at, in the game's own trees too.)</param>
    /// <param name="Effort">Median chopping time, as a multiple of a single log's (ItemAxe.OnBlockBreaking).</param>
    public readonly record struct Result(int Trees, int Blocks, double LeftMedian, double LeftP90, int LogsLeftTrees, int OverLimit, double OverLeftMedian, double Effort, int OverLogsLeft);

    /// <summary>Block ids for one wood: 1 log, 2 / 3 unnumbered leaves / branchy leaves, 11-17 / 21-27 the numbered ones.</summary>
    public static Dictionary<int, Block> Blocks(string vs, string wood, string leafWood = null)
    {
        string dir = Path.Combine(vs, "assets/survival/blocktypes");
        var log = JObject.Parse(File.ReadAllText(Path.Combine(dir, "wood/woodtyped/log.json")));
        var leaves = JObject.Parse(File.ReadAllText(Path.Combine(dir, "plant/leaves/normal.json")));
        var branchy = JObject.Parse(File.ReadAllText(Path.Combine(dir, "plant/leaves/branchy.json")));
        if (AddedWood.Woods.Any(w => w.Code == wood)) foreach (var file in new[] { log, leaves, branchy }) AddedWood.AddTwins(file);
        leafWood ??= wood; // the crimson king maple has maple logs with leaves of their own
        var d = new Dictionary<int, Block> { [0] = new Block { BlockId = 0, Code = new AssetLocation("air"), Replaceable = 9999, BlockMaterial = EnumBlockMaterial.Air } };
        void Add(int id, string code, JObject file, EnumBlockMaterial mat) => d[id] = new Block
        {
            BlockId = id, Code = new AssetLocation(code), BlockMaterial = mat, Replaceable = mat == EnumBlockMaterial.Wood ? 500 : 700,
            Attributes = new JsonObject(new JObject
            {
                ["treeFellingGroupCode"] = ((string)ByType(file, "treeFellingGroupCode", code))?.Replace("{wood}", wood),
                ["treeFellingGroupSpreadIndex"] = ByType(file, "treeFellingGroupSpreadIndex", code)
            })
        };
        Add(1, $"log-grown-{wood}-ud", log, EnumBlockMaterial.Wood);
        for (int i = 0; i <= 7; i++)
        {
            string n = i == 0 ? "" : i.ToString();
            Add(i == 0 ? 2 : 10 + i, $"leaves-grown{n}-{leafWood}", leaves, EnumBlockMaterial.Leaves);
            Add(i == 0 ? 3 : 20 + i, $"leavesbranchy-grown{n}-{leafWood}", branchy, EnumBlockMaterial.Leaves);
        }
        return d;
    }

    /// <summary>An attribute from a block file: the plain value, or the first matching entry of its ...ByType map.</summary>
    private static JToken ByType(JObject file, string name, string code)
    {
        var attr = (JObject)file["attributes"];
        if (attr[name] != null) return attr[name];
        if (attr[name + "ByType"] is JObject map)
            foreach (var kv in map)
                if (WildcardUtil.Match(new AssetLocation(kv.Key), new AssetLocation(code))) return kv.Value;
        return null;
    }

    /// <summary>Sets the block ids of a loaded treegen config to those of <see cref="Blocks"/>, as the game resolves them.</summary>
    public static void Resolve(TreeGenConfig c, Dictionary<int, Block> blocks)
    {
        var b = c.treeBlocks;
        int Id(AssetLocation code) => code == null ? 0 : blocks.First(kv => kv.Value.Code.Path == code.Path).Key;
        b.logBlockId = 1;
        b.leavesBlockId = Id(b.leavesBlockCode);
        b.leavesBranchyBlockId = Id(b.leavesBranchyBlockCode);
        var top = typeof(TreeGenBlocks).GetField("topLeavesBlockCode"); // 1.23 only
        if (top != null) typeof(TreeGenBlocks).GetField("topLeavesBlockId").SetValue(b, Id(top.GetValue(b) as AssetLocation));
        if (b.trunkSegmentVariants != null) b.trunkSegmentBlockIds = b.trunkSegmentVariants.Select(_ => 1).ToArray();
        int[] Numbered(int id) => id == 1 ? new[] { 1 } : Enumerable.Range(id == 2 ? 11 : 21, 7).ToArray();
        typeof(TreeGenBlocks).GetField("leavesByLevel", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(b, new[] { Numbered(b.leavesBlockId), Numbered(b.leavesBranchyBlockId) });
        b.blockIds.Clear();
        foreach (int id in blocks.Keys) if (id != 0) b.blockIds.Add(id);
    }

    /// <param name="propRoots">Leave logs out of the share left standing: the axe follows a tree upwards, so the feet of prop
    /// roots stay behind on the ground. Logs left hanging in the air still count (LogsLeftTrees).</param>
    public static Result Run(ITreeGenerator gen, Dictionary<int, Block> blocks, System.Func<Random, float> size, int n, bool propRoots = false)
    {
        var axe = (ItemAxe)RuntimeHelpers.GetUninitializedObject(typeof(ItemAxe));
        var rnd = new Random(1);
        var left = new List<double>(); var overLeft = new List<double>(); var effort = new List<double>(); var count = new List<int>(); int logTrees = 0, over = 0, overLogs = 0;
        for (int i = 0; i < n; i++)
        {
            var ba = DispatchProxy.Create<IBlockAccessor, BlockWorld>();
            var w = (BlockWorld)(object)ba;
            w.Types = blocks;
            gen.GrowTree(ba, new BlockPos(5000, 100, 5000, 0), new TreeGenParams { size = size(rnd), skipForestFloor = true }, new NormalRandom(i + 1));
            // Chop the trunk's log nearest to where the tree was placed, at the lowest or the second block in turn.
            int cut = 101 + i % 2;
            var foot = w.Placed.Where(kv => kv.Value == 1 && kv.Key.y == cut).Select(kv => kv.Key)
                .OrderBy(k => Math.Abs(k.x - 5000) + Math.Abs(k.z - 5000)).ToList();
            if (foot.Count == 0) continue;
            var world = DispatchProxy.Create<IWorldAccessor, ChopWorld>();
            ((ChopWorld)(object)world).Blocks = ba;
            var felled = axe.FindTree(world, new BlockPos(foot[0].x, foot[0].y, foot[0].z, 0), out int resistance, out _)
                .Select(p => (p.X, p.Y, p.Z)).ToHashSet();
            var rest = w.Placed.Where(kv => !felled.Contains(kv.Key)).ToList();
            count.Add(w.Placed.Count);
            double percent = 100.0 * rest.Count(kv => !propRoots || kv.Value != 1) / w.Placed.Count;
            effort.Add(Math.Max(1.0, Math.Sqrt(resistance / 1.45)));
            // The axe goes outwards twice as far as it is above the cut, so on a trunk many blocks wide it leaves a
            // slanted stump: those logs stand on the ground. Any other log left above the cut hangs in the air.
            bool logsLeft = rest.Any(kv => kv.Value == 1 && kv.Key.y > foot[0].y
                && Math.Sqrt(Math.Pow(kv.Key.x - foot[0].x, 2) + Math.Pow(kv.Key.z - foot[0].z, 2)) - 1 < 2 * (kv.Key.y - foot[0].y));
            if (logsLeft && felled.Count > AxeLimit) overLogs++;
            if (felled.Count > AxeLimit) { over++; overLeft.Add(percent); continue; } // too big for any axe: not a fault in how the tree is built
            left.Add(percent);
            if (logsLeft) logTrees++;
        }
        double At(List<double> l, double share) { l.Sort(); return l.Count == 0 ? 0 : l[(int)(l.Count * share)]; }
        count.Sort();
        if (count.Count == 0) throw new InvalidOperationException("No tree with a log at its foot.");
        return new Result(count.Count, count[count.Count / 2], At(left, 0.5), At(left, 0.9), logTrees, over, At(overLeft, 0.5), At(effort, 0.5), overLogs);
    }
}

/// <summary>A world 9999 blocks tall with flat ground up to y 100, that keeps the blocks placed in it.</summary>
public class BlockWorld : DispatchProxy
{
    public Dictionary<int, Block> Types;
    public readonly Dictionary<(int x, int y, int z), int> Placed = new();

    private int At(int x, int y, int z) => Placed.TryGetValue((x, y, z), out int id) ? id : y <= 100 ? Ground : 0;
    private const int Ground = 99;
    private static readonly Block ground = new() { BlockId = Ground, Code = new AssetLocation("soil"), Replaceable = 300, Fertility = 100, BlockMaterial = EnumBlockMaterial.Soil };
    private Block Type(int id) => id == Ground ? ground : Types[id];

    protected override object Invoke(MethodInfo m, object[] a)
    {
        switch (m.Name)
        {
            case "get_MapSizeX": case "get_MapSizeZ": return 10000;
            case "get_MapSizeY": return 9999;
            case "GetRainMapHeightAt": return Placed.Keys.Where(k => a[0] is BlockPos q && k.x == q.X && k.z == q.Z).Select(k => k.y).DefaultIfEmpty(0).Max();
            case "GetBlockId": return a[0] is BlockPos p ? At(p.X, p.Y, p.Z) : At((int)a[0], (int)a[1], (int)a[2]);
            case "GetBlockRaw": return Type(At((int)a[0], (int)a[1], (int)a[2]));
            case "GetBlock":
                if (a[0] is int id && a.Length == 1) return Type(id);
                if (a[0] is BlockPos bp) return Type(At(bp.X, bp.Y, bp.Z));
                if (a[0] is AssetLocation code) return Types.Values.FirstOrDefault(b => b.Code.Path == code.Path);
                return Types[0];
            case "GetBlockOnSide": return Types[0];
            case "SetBlock":
                if (a[1] is BlockPos s) Placed[(s.X, s.Y, s.Z)] = (int)a[0];
                return null;
        }
        return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
    }
}

public class ChopWorld : DispatchProxy
{
    public IBlockAccessor Blocks;
    protected override object Invoke(MethodInfo m, object[] a) => m.Name == "get_BlockAccessor" ? Blocks
        : m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
}
