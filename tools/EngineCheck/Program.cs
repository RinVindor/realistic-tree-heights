using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RealisticTreeHeights;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

string vs = args[0];
int n = args.Length > 1 ? int.Parse(args[1]) : 200;
string wg = Path.Combine(vs, "assets/survival/worldgen");
var props = JObject.Parse(File.ReadAllText(Path.Combine(wg, "treengenproperties.json")));
var entries = props["treegens"].Concat(props["shrubgens"]).ToList();

var modType = typeof(RealisticTreeHeightsModSystem);
void SetStatic(string name, object v) => modType.GetField(name, BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, v);
var cfg = new TreeHeightConfig { LogChanges = false };
SetStatic("config", cfg);
SetStatic("log", ConsoleLogger.Create());
SetStatic("factors", Defaults.Factors.ToDictionary(k => new AssetLocation(k.Key).ToString(), k => k.Value));
SetStatic("crownFactors", Defaults.CrownFactors.ToDictionary(k => new AssetLocation(k.Key).ToString(), k => k.Value));
SetStatic("trunkDiameters", Defaults.TrunkDiameters.ToDictionary(k => new AssetLocation(k.Key).ToString(), k => k.Value));
var widthRows = new List<string>();

Console.WriteLine("| Generator | Vanilla median / p90 / max | Scaled median / p90 / max | Blocks vanilla -> scaled |");
Console.WriteLine("| --- | --- | --- | --- |");
foreach (var file in Directory.GetFiles(Path.Combine(wg, "treegen"), "*.json").OrderBy(f => f))
{
    string name = Path.GetFileNameWithoutExtension(file);
    var entry = entries.FirstOrDefault(e => (string)e["Generator"] == name);
    if (name == "oldenglishoak") entry = entries.Where(e => (string)e["Generator"] == name).Last();
    float mn = entry?["MinSize"]?.Value<float>() ?? 0.2f, mx = entry?["MaxSize"]?.Value<float>() ?? 1f, bon = entry?["SuitabilitySizeBonus"]?.Value<float>() ?? 0.5f;

    var v = Measure(Load(file), name, mn, mx, bon, n);
    var c = Load(file);
    modType.GetMethod("Scale", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    var s = Measure(c, name, mn, mx, bon, n);
    Console.WriteLine($"| {name} | {v.med} / {v.p90} / {v.max} | {s.med} / {s.p90} / {s.max} | {v.blocks} -> {s.blocks} |");
    modType.GetMethod("ApplyWidths", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    var w = Measure(c, name, mn, mx, bon, n);
    widthRows.Add($"| {name} | {s.med} -> {w.med} | {s.crown} -> {w.crown} | {s.baseMed} ({s.baseMax}) -> {w.baseMed} ({w.baseMax}) | {s.blocks} -> {w.blocks} |");
}
Console.WriteLine();
Console.WriteLine("Widths (RealisticWidths on), compared with heights only. Crown = median widest extent in blocks; trunk = log blocks at 1 m above ground, median (max).");
Console.WriteLine();
Console.WriteLine("| Generator | Height median | Crown | Trunk blocks at the base | Blocks per tree |");
Console.WriteLine("| --- | --- | --- | --- | --- |");
foreach (var row in widthRows) Console.WriteLine(row);
Console.WriteLine();

// Another tree mod already made these trees taller: the result should still land near the same height.
foreach (var (name, sizeMul, loss) in new[] { ("englishoak", 1.6f, 0.08f), ("scotspine", 1.3f, 0.044f), ("redwoodpine", 1.82f, 0.03f) })
{
    string file = Path.Combine(wg, "treegen", name + ".json");
    var entry = entries.First(e => (string)e["Generator"] == name);
    float mn = entry["MinSize"]?.Value<float>() ?? 0.2f, mx = entry["MaxSize"]?.Value<float>() ?? 1f, bon = entry["SuitabilitySizeBonus"]?.Value<float>() ?? 0.5f;
    var c = Load(file); c.sizeMultiplier = sizeMul; foreach (var t in c.trunks) t.widthloss = loss;
    var v = Measure(c, name, mn, mx, bon, n);
    modType.GetMethod("Scale", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    var s = Measure(c, name, mn, mx, bon, n);
    Console.WriteLine($"| {name} (other mod: sizeMultiplier {sizeMul}, widthloss {loss}) | {v.med} / {v.p90} / {v.max} | {s.med} / {s.p90} / {s.max} | {v.blocks} -> {s.blocks} |");
}

static TreeGenConfig Load(string file)
{
    var c = JsonConvert.DeserializeObject<TreeGenConfig>(File.ReadAllText(file));
    typeof(TreeGenConfig).GetMethod("Init", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { new AssetLocation("x"), ConsoleLogger.Create() });
    var b = c.treeBlocks;
    b.logBlockId = 1; b.otherLogBlockId = 1; b.leavesBlockId = 2; b.topLeavesBlockId = 2; b.leavesBranchyBlockId = 2;
    b.trunkSegmentBlockIds = new[] { 1, 1, 1, 1 };
    typeof(TreeGenBlocks).GetField("leavesByLevel", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public).SetValue(b, new[] { new[] { 2 } });
    return c;
}

static (int med, int p90, int max, int blocks, int crown, int baseMed, int baseMax) Measure(TreeGenConfig c, string name, float mn, float mx, float bon, int n)
{
    var ffs = (ForestFloorSystem)RuntimeHelpers.GetUninitializedObject(typeof(ForestFloorSystem));
    var gen = new TreeGen(c, 0, ffs);
    var rnd = new Random(1);
    var heights = new List<int>(); var blocks = new List<int>(); var crowns = new List<int>(); var bases = new List<int>();
    for (int i = 0; i < n; i++)
    {
        float size = mn + (float)rnd.NextDouble() * (mx - mn) + bon * (float)Math.Pow(rnd.NextDouble(), 2);
        var world = FakeWorld.Create();
        gen.GrowTree(world, new BlockPos(5000, 100, 5000, 0), new TreeGenParams { size = size, skipForestFloor = true }, new NormalRandom(i + 1));
        var fw = (FakeWorld)(object)world;
        heights.Add(fw.MaxY < 0 ? 0 : fw.MaxY - 100); blocks.Add(fw.Count);
        crowns.Add(fw.Count == 0 ? 0 : Math.Max(fw.MaxX - fw.MinX, fw.MaxZ - fw.MinZ) + 1);
        bases.Add(fw.LogsAt(101));
    }
    heights.Sort(); blocks.Sort(); crowns.Sort(); bases.Sort();
    return (heights[n / 2], heights[n * 9 / 10], heights[^1], blocks[n / 2], crowns[n / 2], bases[n / 2], bases[^1]);
}

/// <summary>Prints warnings and errors; ignores everything else.</summary>
public class ConsoleLogger : DispatchProxy
{
    public static ILogger Create() => Create<ILogger, ConsoleLogger>();
    protected override object Invoke(MethodInfo m, object[] a)
    {
        if ((m.Name == "Warning" || m.Name == "Error") && a.Length > 0) Console.Error.WriteLine(m.Name + ": " + a[0] + (a.Length > 1 && a[1] is object[] p ? " " + string.Join(", ", p) : ""));
        return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
    }
}

/// <summary>An empty world 9999 blocks tall that records what the tree generator places.</summary>
public class FakeWorld : DispatchProxy
{
    public int MaxY = -1, Count, MinX = int.MaxValue, MaxX = int.MinValue, MinZ = int.MaxValue, MaxZ = int.MinValue;
    readonly HashSet<(int, int, int)> placed = new();
    readonly Dictionary<(int, int, int), int> ids = new();
    public int LogsAt(int y) => ids.Count(kv => kv.Key.Item2 == y && kv.Value == 1);
    static readonly Block air = new Block { BlockId = 0, BlockMaterial = EnumBlockMaterial.Air };
    static readonly Block wood = new Block { BlockId = 1, BlockMaterial = EnumBlockMaterial.Wood };
    static readonly Block leaves = new Block { BlockId = 2, BlockMaterial = EnumBlockMaterial.Leaves };

    public static IBlockAccessor Create() => Create<IBlockAccessor, FakeWorld>();

    protected override object Invoke(MethodInfo m, object[] a)
    {
        switch (m.Name)
        {
            case "get_MapSizeX": case "get_MapSizeZ": return 10000;
            case "get_MapSizeY": return 9999;
            case "GetBlockId": return 0; // everything is air; a tree never collides with itself in the measure
            case "GetRainMapHeightAt": return 0;
            case "GetBlock":
                if (a.Length == 1 && a[0] is int id) return id == 1 ? wood : id == 2 ? leaves : air;
                return air;
            case "GetBlockOnSide": return air;
            case "SetBlock":
                if (a[1] is BlockPos p)
                {
                    if (placed.Add((p.X, p.Y, p.Z))) Count++;
                    if (a[0] is int bid) ids[(p.X, p.Y, p.Z)] = bid;
                    MaxY = Math.Max(MaxY, p.Y);
                    MinX = Math.Min(MinX, p.X); MaxX = Math.Max(MaxX, p.X); MinZ = Math.Min(MinZ, p.Z); MaxZ = Math.Max(MaxZ, p.Z);
                }
                return null;
        }
        return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
    }
}
