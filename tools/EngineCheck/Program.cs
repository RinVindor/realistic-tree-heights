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

string vs = args[0]; // usage: <game folder> [trees per generator] [calibrate [more game folders]]
int n = args.Length > 1 ? int.Parse(args[1]) : 200;
string wg = Path.Combine(vs, "assets/survival/worldgen");
var props = JObject.Parse(File.ReadAllText(Path.Combine(wg, "treengenproperties.json")));

string tools = ToolsDir();
bool calibrate = args.Contains("calibrate");
// Calibrating measures the sizes afresh, over every game version given (for example 1.22.7 and 1.23).
var sizes = calibrate
    ? Sizes.Average(args.Where(a => Directory.Exists(a)).Select(a => Sizes.Measure(JObject.Parse(File.ReadAllText(Path.Combine(a, "assets/survival/worldgen/treengenproperties.json"))), 1000000)))
    : Sizes.Load(Path.Combine(tools, "sizes.json"));

var modType = typeof(RealisticTreeHeightsModSystem);
void SetStatic(string name, object v) => modType.GetField(name, BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, v);
var cfg = new TreeHeightConfig { LogChanges = false };
SetStatic("config", cfg);
SetStatic("log", ConsoleLogger.Create());
SetStatic("factors", Defaults.Factors.ToDictionary(k => new AssetLocation(k.Key).ToString(), k => k.Value));
SetStatic("crownFactors", Defaults.CrownFactors.ToDictionary(k => new AssetLocation(k.Key).ToString(), k => k.Value));
SetStatic("trunkDiameters", Defaults.TrunkDiameters.ToDictionary(k => new AssetLocation(k.Key).ToString(), k => k.Value));
if (calibrate)
{
    sizes.Save(Path.Combine(tools, "sizes.json"));
    Calibration.Run(tools, Path.Combine(wg, "treegen"), sizes, n, Load, (c, name) => Measure(c, name, sizes, n));
    return 0;
}
var widthRows = new List<string>();

var medians = new Dictionary<string, int>();
var crownMedians = new Dictionary<string, int>();
Console.WriteLine("| Generator | Vanilla median / p90 / max | Scaled median / p90 / max | Blocks vanilla -> scaled |");
Console.WriteLine("| --- | --- | --- | --- |");
foreach (var file in Directory.GetFiles(Path.Combine(wg, "treegen"), "*.json").OrderBy(f => f))
{
    string name = Path.GetFileNameWithoutExtension(file);

    var v = Measure(Load(file), name, sizes, n);
    var c = Load(file);
    modType.GetMethod("Scale", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    modType.GetMethod("ShapeBeforeWidths", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    var s = Measure(c, name, sizes, n);
    Console.WriteLine($"| {name} | {v.med} / {v.p90} / {v.max} | {s.med} / {s.p90} / {s.max} | {v.blocks} -> {s.blocks} |");
    modType.GetMethod("ApplyWidths", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    modType.GetMethod("ShapeAfterWidths", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    var w = Measure(c, name, sizes, n);
    medians[name] = w.med;
    if (name != "englishoak" && name != "willow") crownMedians[name] = w.crown;
    widthRows.Add($"| {name} | {s.med} -> {w.med} | {s.crown} -> {w.crown} | {s.baseMed} ({s.baseMax}) -> {w.baseMed} ({w.baseMax}) | {w.core} | {s.blocks} -> {w.blocks} |");
}
Console.WriteLine();
Console.WriteLine("Widths (RealisticWidths on), compared with heights only. Crown = median widest extent in blocks; trunk = log blocks at 1 m above ground, median (max).");
Console.WriteLine();
Console.WriteLine("2x2 core = trees with a 2x2 base: share of trees, and median height of the 2x2 as a share of the log trunk's height (the main trunk's logs, counted from the ground).");
Console.WriteLine();
Console.WriteLine("| Generator | Height median | Crown | Trunk blocks at the base | 2x2 core | Blocks per tree |");
Console.WriteLine("| --- | --- | --- | --- | --- | --- |");
foreach (var row in widthRows) Console.WriteLine(row);
Console.WriteLine();

// The mod's own generators (replace the game's when RealisticShapes is on). Willow is 1.23 only.
var ownRows = new List<string>();
var branchBlocks = BranchCheck.Blocks(tools, "oak");
foreach (var (name, label, create) in new (string, string, System.Func<ITreeGenerator, TreeGenConfig, OwnTreeGenerator>)[]
{
    ("willow", "mod generator", (g, c) => WillowGenerator.TryCreate(g, c, 1f)),
    ("englishoak", "mod generator, SlimBranches off", (g, c) => OakGenerator.TryCreate(g, c, 1f)),
    ("englishoak", "mod generator", (g, c) => OakGenerator.TryCreate(g, c, 1f, 1f, BranchCheck.Ids(branchBlocks))), // last: spacing uses this one's crown
})
{
    string file = Path.Combine(wg, "treegen", name + ".json");
    if (!File.Exists(file)) continue;
    var oc = Load(file);
    var ffs0 = (ForestFloorSystem)RuntimeHelpers.GetUninitializedObject(typeof(ForestFloorSystem));
    var own = create(new TreeGen(oc, 0, ffs0), oc);
    var hs = new List<int>(); var cs = new List<int>(); var bs = new List<int>(); var ls = new List<int>();
    var rnd = new Random(1);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    for (int i = 0; i < n; i++)
    {
        float size = sizes.Draw(name, rnd);
        var world = FakeWorld.Create();
        own.GrowTree(world, new BlockPos(5000, 100, 5000, 0), new TreeGenParams { size = size, skipForestFloor = true }, new NormalRandom(i + 1));
        var fw = (FakeWorld)(object)world;
        hs.Add(fw.MaxY - 100); bs.Add(fw.Count); cs.Add(Math.Max(fw.MaxX - fw.MinX, fw.MaxZ - fw.MinZ) + 1); ls.Add(fw.LogsAt(101));
    }
    hs.Sort(); cs.Sort(); bs.Sort(); ls.Sort();
    crownMedians[name] = cs[n / 2];
    ownRows.Add($"| {name} ({label}) | {hs[n / 2]} / {hs[n * 9 / 10]} / {hs[^1]} | {cs[n / 2]} / {cs[n * 9 / 10]} | {ls[n / 2]} ({ls[^1]}) | {bs[n / 2]} | {sw.Elapsed.TotalMilliseconds / n:0.0} |");
}
// The species the mod adds (NewTrees), at the sizes its own worldgen entries give.
foreach (var sp in NewTrees.All)
{
    var gen = NewTree(sp, Load(Path.Combine(wg, "treegen", sp.Source.Substring(5) + ".json")));
    var hs = new List<int>(); var cs = new List<int>(); var bs = new List<int>(); var ls = new List<int>();
    var rnd = new Random(1);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    for (int i = 0; i < n; i++)
    {
        var world = FakeWorld.Create();
        gen.GrowTree(world, new BlockPos(5000, 100, 5000, 0), new TreeGenParams { size = NewTreeSize(sp, rnd), skipForestFloor = true }, new NormalRandom(i + 1));
        var fw = (FakeWorld)(object)world;
        hs.Add(fw.MaxY - 100); bs.Add(fw.Count); cs.Add(Math.Max(fw.MaxX - fw.MinX, fw.MaxZ - fw.MinZ) + 1); ls.Add(fw.LogsAt(101));
    }
    hs.Sort(); cs.Sort(); bs.Sort(); ls.Sort();
    ownRows.Add($"| {sp.Code.Substring(5)} (added species) | {hs[n / 2]} / {hs[n * 9 / 10]} / {hs[^1]} | {cs[n / 2]} / {cs[n * 9 / 10]} | {ls[n / 2]} ({ls[^1]}) | {bs[n / 2]} | {sw.Elapsed.TotalMilliseconds / n:0.0} |");
}
if (ownRows.Count > 0)
{
    Console.WriteLine("The mod's own generators (used with RealisticShapes): height median / p90 / max, crown median / p90, trunk blocks at the base median (max), blocks per tree, ms per tree");
    Console.WriteLine();
    Console.WriteLine("| Generator | Height | Crown | Trunk at the base | Blocks per tree | ms per tree |");
    Console.WriteLine("| --- | --- | --- | --- | --- | --- |");
    foreach (var row in ownRows) Console.WriteLine(row);
    Console.WriteLine();
}

// Chopping: the axe must take down the mod's own trees whole. It finds a tree's leaves by the leaf number the
// game gives each tree, so a generator that places other leaves leaves its crown hanging in the air.
var failures = new List<string>();
{
    const double maxLeftMedian = 5, maxLeftP90 = 10; // percent of a tree's blocks; the axe never reaches a willow's lowest curtain ends
    Console.WriteLine("Chopping, with the game's own axe code: blocks left standing after the trunk is cut, % of the tree (trees within the axe's limit of 2500 blocks).");
    Console.WriteLine();
    Console.WriteLine("| Generator | Blocks per tree | Left median / p90 | Trees with logs left above the stump | Trees over the axe's limit (left median) | Chopping time (x one log) |");
    Console.WriteLine("| --- | --- | --- | --- | --- | --- |");
    foreach (var (name, wood, create) in new List<(string, string, System.Func<ITreeGenerator, TreeGenConfig, ITreeGenerator>)>
    {
        ("englishoak", "oak", null), ("englishoak", "oak", (g, c) => OakGenerator.TryCreate(g, c, 1f)),
        ("englishoak", "oak", (g, c) => OakGenerator.TryCreate(g, c, 1f, 1f, BranchCheck.Ids(branchBlocks))),
        ("willow", "willow", null), ("willow", "willow", (g, c) => WillowGenerator.TryCreate(g, c, 1f)),
    })
    {
        string file = Path.Combine(wg, "treegen", name + ".json");
        if (!File.Exists(file)) continue;
        var types = ChopCheck.Blocks(vs, wood);
        var c = Load(file);
        ChopCheck.Resolve(c, types);
        if (wood == "oak") foreach (var kv in branchBlocks) types[kv.Key] = kv.Value;
        var ffs = (ForestFloorSystem)RuntimeHelpers.GetUninitializedObject(typeof(ForestFloorSystem));
        ITreeGenerator gen = new TreeGen(c, 0, ffs);
        if (create != null) gen = create(gen, c);
        bool slim = create != null && gen is OakGenerator { HasSlimBranches: true };
        string label = name + (create == null ? " (game, unscaled)" : name != "englishoak" || slim ? " (mod generator)" : " (mod generator, SlimBranches off)");
        var r = ChopCheck.Run(gen, types, q => sizes.Draw(name, q), Math.Min(n, 200));
        Console.WriteLine($"| {label} | {r.Blocks} | {r.LeftMedian:0.0} / {r.LeftP90:0.0} | {100.0 * r.LogsLeftTrees / Math.Max(1, r.Trees - r.OverLimit):0}% | {100.0 * r.OverLimit / Math.Max(1, r.Trees):0}% ({r.OverLeftMedian:0}%) | {r.Effort:0} |");
        if (create != null && (r.LogsLeftTrees > 0 || r.LeftMedian > maxLeftMedian || r.LeftP90 > maxLeftP90))
            failures.Add($"{label}: chopping leaves {r.LeftMedian:0.0}% (median) / {r.LeftP90:0.0}% (p90) of the tree standing, limit {maxLeftMedian}% / {maxLeftP90}%; {r.LogsLeftTrees} trees keep logs above the stump, limit 0");
    }
    foreach (var sp in NewTrees.All)
    {
        var types = ChopCheck.Blocks(vs, sp.Wood ?? (sp.Source == "game:fir" ? "pine" : sp.Source == "game:redwoodpine" ? "redwood" : sp.Source.Substring(5)));
        var c = Load(Path.Combine(wg, "treegen", sp.Source.Substring(5) + ".json"));
        if (sp.OwnBlocks() is { } ownBlocks) c.treeBlocks = ownBlocks;
        ChopCheck.Resolve(c, types);
        c.treeBlocks.otherLogBlockId = 0; // a resin log fells like a plain one, and isn't among these blocks
        string label = sp.Code.Substring(5) + " (added species)";
        var r = ChopCheck.Run(NewTree(sp, c), types, q => NewTreeSize(sp, q), Math.Min(n, 200), sp.Form is MangroveForm { PropRoots: true });
        Console.WriteLine($"| {label} | {r.Blocks} | {r.LeftMedian:0.0} / {r.LeftP90:0.0} | {100.0 * r.LogsLeftTrees / Math.Max(1, r.Trees - r.OverLimit):0}% | {100.0 * r.OverLimit / Math.Max(1, r.Trees):0}% ({r.OverLeftMedian:0}%) | {r.Effort:0} |");
        if (r.LogsLeftTrees > 0 || r.OverLogsLeft > 0 || r.LeftMedian > maxLeftMedian || r.LeftP90 > maxLeftP90)
            failures.Add($"{label}: chopping leaves {r.LeftMedian:0.0}% (median) / {r.LeftP90:0.0}% (p90) of the tree standing, limit {maxLeftMedian}% / {maxLeftP90}%; {r.LogsLeftTrees + r.OverLogsLeft} trees keep logs above the stump, limit 0");
    }
    Console.WriteLine();
}

// Heights: the median tree must still be close to its real-life target (tools/targets.json).
foreach (var (name, target) in Calibration.Targets(tools).height)
{
    if (!medians.TryGetValue(name, out int median)) continue;
    if (Math.Abs(median - target) > Math.Max(1.5, 0.1 * target)) failures.Add($"{name}: median height {median}, target {target}");
}
// Sizes: tools/sizes.json must match what this game version gives, or the heights above mean nothing. Versions
// differ in spawn weights (river birch, Norway maple), so allow for that.
foreach (var (name, p) in Sizes.Measure(props, 300000).All)
    if (Math.Abs(p[50] / sizes.Median(name) - 1) > 0.2) failures.Add($"{name}: the game's median size is {p[50]:0.00}, tools/sizes.json has {sizes.Median(name):0.00}; recalibrate");

// Crown widths used for spacing: must match what the trees really grow (ownRows covers the oak and willow).
foreach (var (name, crown) in crownMedians)
    if (Defaults.CrownWidths.TryGetValue("game:" + name, out float used) && Math.Abs(used - crown) > Math.Max(2, 0.15 * crown))
        failures.Add($"{name}: crown {crown} blocks wide, but spacing uses {used} (crownWidth in tools/widths.json)");

// An existing config file: old defaults are replaced once, the player's own values and later choices stay.
{
    var old = new TreeHeightConfig { ConfigVersion = 0 };
    old.Generators["game:walnut"] = 2.26f; old.Generators["game:larch"] = 1.23f;
    var api = Stub.Of<ICoreServerAPI>(m => m == "get_Logger" ? ConsoleLogger.Create() : null);
    var update = modType.GetMethod("UpdateConfig", BindingFlags.NonPublic | BindingFlags.Static);
    update.Invoke(null, new object[] { api, old });
    if (old.Generators["game:walnut"] != Defaults.Factors["game:walnut"]) failures.Add("An old default in a config file isn't updated");
    if (old.Generators["game:larch"] != 1.23f) failures.Add("A player's own config value is overwritten");
    old.Generators["game:walnut"] = 2.26f;
    update.Invoke(null, new object[] { api, old });
    if (old.Generators["game:walnut"] != 2.26f) failures.Add("A config file is updated more than once");

    // 1.0 used to mean "leave this tree as the game has it"; files from then get the defaults back.
    var kept = new TreeHeightConfig { ConfigVersion = 1 };
    kept.Generators["englishoak"] = 1f; kept.Generators["somemod:tree"] = 1f; kept.Generators["game:walnut"] = 2.26f; kept.CrownFactors["game:willow"] = 1f;
    update.Invoke(null, new object[] { api, kept });
    if (kept.Generators["englishoak"] != Defaults.Factors["game:englishoak"] || kept.CrownFactors["game:willow"] != Defaults.CrownFactors["game:willow"]) failures.Add("A 1.0 from an older config file isn't set back to the default");
    if (kept.Generators["somemod:tree"] != 1f || kept.Generators["game:dwarfbirch"] != 1f) failures.Add("A 1.0 that isn't the old option is overwritten");
    if (kept.Generators["game:walnut"] != 2.26f) failures.Add("Old defaults are updated again in a newer config file");
}

// 1.0 is a factor like any other, so GlobalMultiplier applies to it; only the shrubs the mod doesn't change are skipped.
{
    var table = (Dictionary<string, float>)modType.GetField("factors", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    float walnut = table["game:walnut"];
    table["game:walnut"] = 1f; cfg.GlobalMultiplier = 0.5f;
    foreach (var (name, expect) in new[] { ("walnut", true), ("dwarfbirch", false), ("sugarmaplesmall", false) })
        if ((bool)modType.GetMethod("Scale", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), Load(Path.Combine(wg, "treegen", name + ".json")) }) != expect)
            failures.Add($"{name} at 1.0 with GlobalMultiplier 0.5: expected it to be {(expect ? "scaled" : "left alone")}");
    table["game:walnut"] = walnut; cfg.GlobalMultiplier = 1f;
}

// The added species in worldgen: the Harmony postfix's target must exist, and the game's own picker must choose
// them where their climate is, not where it isn't.
{
    if (HarmonyLib.AccessTools.Method(typeof(WgenTreeSupplier), "LoadTrees") == null) failures.Add("WgenTreeSupplier.LoadTrees not found: the added species would never spawn");
    ClimateCheck.Run(vs, props, failures);
}

// The oak's slim branches: shapes, joints, standing on them, chopping one of two oaks.
{
    var types = ChopCheck.Blocks(vs, "oak");
    var c = Load(Path.Combine(wg, "treegen", "englishoak.json"));
    ChopCheck.Resolve(c, types);
    foreach (var kv in branchBlocks) types[kv.Key] = kv.Value;
    var ffs = (ForestFloorSystem)RuntimeHelpers.GetUninitializedObject(typeof(ForestFloorSystem));
    BranchCheck.Run(vs, tools, OakGenerator.TryCreate(new TreeGen(c, 0, ffs), c, 1f, 1f, BranchCheck.Ids(branchBlocks)), OakGenerator.TryCreate(new TreeGen(c, 0, ffs), c, 1f), types, q => sizes.Draw("englishoak", q), failures);
}

// Slim branches on every other species.
{
    var all = new List<BranchCheck.Species>();
    ForestFloorSystem Floor() => (ForestFloorSystem)RuntimeHelpers.GetUninitializedObject(typeof(ForestFloorSystem));
    foreach (var file in Directory.GetFiles(Path.Combine(wg, "treegen"), "*.json").OrderBy(f => f))
    {
        string name = Path.GetFileNameWithoutExtension(file);
        if (name == "englishoak") continue; // done above
        var c = Load(file);
        var log = c.treeBlocks.logBlockCode;
        if (log.FirstCodePart() != "log" || !SlimTreeGenerator.HasLimbs(c)) continue;
        string wood = log.Path.Split('-')[2];
        var types = ChopCheck.Blocks(vs, wood, c.treeBlocks.leavesBlockCode.Path.Split('-')[2]);
        ChopCheck.Resolve(c, types);
        c.treeBlocks.otherLogBlockCode = null; // a resin log fells like a plain one, and isn't among these blocks
        foreach (string step in new[] { "Scale", "ShapeBeforeWidths", "ApplyWidths", "ShapeAfterWidths" })
            if (name != "willow") modType.GetMethod(step, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
        var branches = BranchCheck.Blocks(tools, wood);
        foreach (var kv in branches) types[kv.Key] = kv.Value;
        var ids = BranchCheck.Ids(branches);
        ITreeGenerator before = new TreeGen(c, 0, Floor()), slim = name == "willow" ? WillowGenerator.TryCreate(before, c, 1f, 1f, ids) : SlimTreeGenerator.TryCreate(before, c, ids);
        if (name == "willow") before = WillowGenerator.TryCreate(before, c, 1f);
        all.Add(new(name, slim, before, types, q => sizes.Draw(name, q), false));
    }
    foreach (var sp in NewTrees.All)
    {
        string wood = sp.Wood ?? (sp.Source == "game:fir" ? "pine" : "redwood");
        var types = ChopCheck.Blocks(vs, wood);
        var c = Load(Path.Combine(wg, "treegen", sp.Source.Substring(5) + ".json"));
        if (sp.OwnBlocks() is { } own) c.treeBlocks = own;
        ChopCheck.Resolve(c, types);
        c.treeBlocks.otherLogBlockId = 0;
        var branches = BranchCheck.Blocks(tools, wood);
        foreach (var kv in branches) types[kv.Key] = kv.Value;
        var slim = NewTree(sp, c);
        slim.UseSlimBranches(BranchCheck.Ids(branches));
        all.Add(new(sp.Code.Substring(5), slim, NewTree(sp, c), types, q => NewTreeSize(sp, q), sp.Form is MangroveForm { PropRoots: true }));
    }
    BranchCheck.RunAll(all, Math.Min(n, 60), failures);
}

// Mangroves standing in water on a sloping bottom.
MangroveCheck.Run(vs, sp => NewTree(sp, Load(Path.Combine(wg, "treegen", sp.Source.Substring(5) + ".json"))), failures);

// Crown spacing in worldgen (CrownSpacing): the Harmony postfix must apply to this game version, and a
// dense temperate forest laid out the way the game does it (random spots per 32x32 chunk) should thin out
// to old-growth densities: about 340 trees per ha in all, about 75 big ones (European old-growth medians,
// Burrascano et al. 2013), with crowns still overlapping irregularly.
{
    var h = new HarmonyLib.Harmony("realistictreeheights.enginecheck");
    h.Patch(HarmonyLib.AccessTools.Method(typeof(WgenTreeSupplier), nameof(WgenTreeSupplier.GetRandomGenForClimate)),
        postfix: new HarmonyLib.HarmonyMethod(typeof(Spacing), nameof(Spacing.AfterGetRandomGen)));
    h.UnpatchAll(h.Id);
    Console.WriteLine("Spacing: Harmony postfix on WgenTreeSupplier.GetRandomGenForClimate applies.");
    Console.WriteLine();
    var mix = new[] { "englishoak", "walnut", "silverbirch", "sugarmaple", "norwaymaple", "scotspine", "riverbirch", "larch", "fir" };
    Console.WriteLine("Dense temperate forest, 16x16 chunks, 70 +- 40 spots per chunk, all kept (forest map at 255). Big = crown at least 12 blocks wide. Big crowns merged = share of big trees with another big tree closer than half the sum of their radii. Clark-Evans: 1 random, below 1 clumped, above 1 evenly spaced.");
    Console.WriteLine();
    Console.WriteLine("| CrownSpacing | Trees per ha | Big trees per ha | Median distance to nearest tree | Big crowns merged | Clark-Evans |");
    Console.WriteLine("| --- | --- | --- | --- | --- | --- |");
    foreach (float sp in new[] { 0f, 0.4f, 0.55f, 0.7f, 1f })
    {
        Spacing.Init(null, sp, _ => 1f);
        var rnd = new Random(7);
        var placed = new List<(int x, int z, float r)>();
        int chunks = 16;
        for (int cx = 0; cx < chunks; cx++)
            for (int cz = 0; cz < chunks; cz++)
            {
                double g = 0; for (int k = 0; k < 3; k++) g += rnd.NextDouble();
                int count = Math.Max(0, (int)(70 + 40 * (g / 3 * 2 - 1)));
                for (int i = 0; i < count; i++)
                {
                    int x = cx * 32 + rnd.Next(32), z = cz * 32 + rnd.Next(32);
                    string gen = mix[rnd.Next(mix.Length)];
                    float r = Spacing.Radius("game:" + gen, sizes.Draw(gen, rnd));
                    if (Spacing.TryReserve(x, z, r, (float)rnd.NextDouble())) placed.Add((x, z, r));
                }
            }
        // Leave out a 2-chunk border, where neighbours are missing.
        var inner = placed.Where(t => t.x >= 64 && t.x < (chunks - 2) * 32 && t.z >= 64 && t.z < (chunks - 2) * 32).ToList();
        var nn = new List<double>(); int big = 0, merged = 0;
        foreach (var a in inner)
        {
            double best = double.MaxValue; bool m = false;
            foreach (var b in placed)
            {
                if (a == b) continue;
                double dist = Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
                if (dist < best) best = dist;
                if (a.r >= 6 && b.r >= 6 && dist < 0.5 * (a.r + b.r)) m = true;
            }
            nn.Add(best);
            if (a.r >= 6) { big++; if (m) merged++; }
        }
        nn.Sort();
        double ha = (chunks - 4) * 32.0 * (chunks - 4) * 32.0 / 10000.0;
        double ce = nn.Average() / (0.5 / Math.Sqrt(inner.Count / ha / 10000.0));
        Console.WriteLine($"| {(sp == 0 ? "0 (game)" : sp.ToString("0.0#"))} | {inner.Count / ha:0} | {big / ha:0} | {nn[nn.Count / 2]:0.0} m | {100.0 * merged / Math.Max(1, big):0}% | {ce:0.00} |");
    }
    Spacing.Clear();
    Console.WriteLine();
}

// Another tree mod already made these trees taller: the result should still land near the same height.
foreach (var (name, sizeMul, loss) in new[] { ("englishoak", 1.6f, 0.08f), ("scotspine", 1.3f, 0.044f), ("redwoodpine", 1.82f, 0.03f) })
{
    string file = Path.Combine(wg, "treegen", name + ".json");
    var c = Load(file); c.sizeMultiplier = sizeMul; foreach (var t in c.trunks) t.widthloss = loss;
    var v = Measure(c, name, sizes, n);
    modType.GetMethod("Scale", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new AssetLocation("game", name), c });
    var s = Measure(c, name, sizes, n);
    Console.WriteLine($"| {name} (other mod: sizeMultiplier {sizeMul}, widthloss {loss}) | {v.med} / {v.p90} / {v.max} | {s.med} / {s.p90} / {s.max} | {v.blocks} -> {s.blocks} |");
}

foreach (var f in failures) Console.Error.WriteLine("FAILED: " + f);
return failures.Count == 0 ? 0 : 1;

static AddedTreeGenerator NewTree(NewTrees.Species sp, TreeGenConfig source) =>
    sp.Form.Create(new TreeGen(source, 0, (ForestFloorSystem)RuntimeHelpers.GetUninitializedObject(typeof(ForestFloorSystem))), source, 1f);

static float NewTreeSize(NewTrees.Species sp, Random rnd) => sp.Climate.MinSize + (float)rnd.NextDouble() * (sp.Climate.MaxSize - sp.Climate.MinSize);

// The repo's tools folder: the one above this project, wherever it is run from.
static string ToolsDir()
{
    var d = new DirectoryInfo(AppContext.BaseDirectory);
    while (d != null && !File.Exists(Path.Combine(d.FullName, "targets.json"))) d = d.Parent;
    return d?.FullName ?? throw new FileNotFoundException("targets.json not found above " + AppContext.BaseDirectory);
}

static TreeGenConfig Load(string file)
{
    var c = JsonConvert.DeserializeObject<TreeGenConfig>(File.ReadAllText(file));
    typeof(TreeGenConfig).GetMethod("Init", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { new AssetLocation("x"), ConsoleLogger.Create() });
    var b = c.treeBlocks;
    // Field names differ between game versions (1.22.7 has no topLeavesBlockId), so set what exists.
    foreach (var (f, v) in new[] { ("logBlockId", 1), ("otherLogBlockId", 1), ("leavesBlockId", 2), ("topLeavesBlockId", 2), ("leavesBranchyBlockId", 2) })
        typeof(TreeGenBlocks).GetField(f)?.SetValue(b, v);
    b.trunkSegmentBlockIds = new[] { 1, 1, 1, 1 };
    typeof(TreeGenBlocks).GetField("leavesByLevel", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public).SetValue(b, new[] { new[] { 2 } });
    return c;
}

static Measured Measure(TreeGenConfig c, string name, Sizes sizes, int n)
{
    var ffs = (ForestFloorSystem)RuntimeHelpers.GetUninitializedObject(typeof(ForestFloorSystem));
    var gen = new TreeGen(c, 0, ffs);
    var rnd = new Random(1);
    int cx = 5000 + (int)Math.Floor(c.trunks[0].dx), cz = 5000 + (int)Math.Floor(c.trunks[0].dz);
    var coreShares = new List<double>();
    var heights = new List<int>(); var blocks = new List<int>(); var crowns = new List<int>(); var bases = new List<int>();
    for (int i = 0; i < n; i++)
    {
        float size = sizes.Draw(name, rnd);
        var world = FakeWorld.Create();
        gen.GrowTree(world, new BlockPos(5000, 100, 5000, 0), new TreeGenParams { size = size, skipForestFloor = true }, new NormalRandom(i + 1));
        var fw = (FakeWorld)(object)world;
        heights.Add(fw.MaxY < 0 ? 0 : fw.MaxY - 100); blocks.Add(fw.Count);
        crowns.Add(fw.Count == 0 ? 0 : Math.Max(fw.MaxX - fw.MinX, fw.MaxZ - fw.MinZ) + 1);
        bases.Add(fw.LogsAt(101));
        int logTop = fw.ColumnTop(cx, cz, 101);
        int coreTop = Math.Min(Math.Min(fw.ColumnTop(cx, cz, 101), fw.ColumnTop(cx + 1, cz, 101)), Math.Min(fw.ColumnTop(cx, cz + 1, 101), fw.ColumnTop(cx + 1, cz + 1, 101)));
        if (coreTop >= 101 && logTop >= 101) coreShares.Add((coreTop - 100.0) / (logTop - 100.0));
    }
    coreShares.Sort();
    string core = coreShares.Count == 0 ? "-" : $"{100 * coreShares.Count / n}% of trees, {coreShares[coreShares.Count / 2]:P0} up";
    heights.Sort(); blocks.Sort(); crowns.Sort(); bases.Sort();
    return new Measured(heights[n / 2], heights[n * 9 / 10], heights[^1], blocks[n / 2], crowns[n / 2], bases[n / 2], bases[^1], core);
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
    /// <summary>Top of the unbroken run of logs in column (x, z) from y up, or y - 1 if there is no log at y.</summary>
    public int ColumnTop(int x, int z, int y)
    {
        while (ids.TryGetValue((x, y, z), out int id) && id == 1) y++;
        return y - 1;
    }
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
