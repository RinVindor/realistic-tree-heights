using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using RealisticTreeHeights;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

/// <summary>
/// Asks the game's own WgenTreeSupplier which tree it would grow in a range of climates, with the mod's added
/// species in its list, and prints their share. A 256-block-high world with sea level at 110.
/// </summary>
public static class ClimateCheck
{
    public const int SeaLevel = 110, WorldHeight = 256;
    private const int Picks = 20000;

    /// <summary>The game's tree picker with these variants in its list, and the (empty) generators it answers with.</summary>
    public static (WgenTreeSupplier supplier, Vintagestory.API.Datastructures.OrderedDictionary<AssetLocation, ITreeGenerator> registry) Supplier(TreeVariant[] all)
    {
        TerraGenConfig.seaLevel = SeaLevel;
        var registry = new Vintagestory.API.Datastructures.OrderedDictionary<AssetLocation, ITreeGenerator>();
        var api = Stub.Of<ICoreServerAPI>(m => m == "get_World" ? Stub.Of<IServerWorldAccessor>(w => w == "get_TreeGenerators" ? registry : null)
            : m == "get_WorldManager" ? Stub.Of<IWorldManagerAPI>(w => w == "get_MapSizeY" ? WorldHeight : null) : null);
        foreach (var t in all) registry[t.Generator] = Stub.Of<ITreeGenerator>(_ => null);

        var supplier = (WgenTreeSupplier)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(WgenTreeSupplier));
        void Set(object o, string f, object v) => o.GetType().GetField(f, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).SetValue(o, v);
        var util = (TreeGeneratorsUtil)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(TreeGeneratorsUtil));
        Set(util, "sapi", api);
        Set(supplier, "api", api);
        Set(supplier, "treeGenerators", util);
        Set(supplier, "treeGenProps", new TreeGenProperties { TreeGens = all, vinesMinRain = 0.5f, vinesMinTemp = 15 });
        Set(supplier, "worldheight", (float)WorldHeight);
        Set(supplier, "distances", new Dictionary<TreeVariant, float>());
        return (supplier, registry);
    }

    public static void Run(string vs, JObject props, List<string> failures)
    {
        var game = props["treegens"].Select(t => t.ToObject<TreeVariant>()).ToList();
        var all = game.Concat(NewTrees.Variants(_ => 1f)).ToArray();
        var (supplier, registry) = Supplier(all);

        Console.WriteLine($"The added species in worldgen: share of the trees the game's own code picks in dense forest ({Picks} picks per row; world 256 high, sea level 110).");
        Console.WriteLine();
        Console.WriteLine("| Climate (at ground level) | " + string.Join(" | ", NewTrees.All.Select(s => s.Code.Substring(5))) + " | Most common game trees |");
        Console.WriteLine("| --- | " + string.Join(" | ", NewTrees.All.Select(_ => "---")) + " | --- |");
        foreach (var (label, temp, rain, y, expect, water) in new (string, int, int, int, string[], bool)[]
        {
            ("Warm, very wet lowland (14 C, rain 215)", 14, 215, 122, new[] { "game:sugi" }, false),
            ("Mild, wet hills (12 C, rain 180)", 12, 180, 140, new[] { "game:sugi", "game:hinoki", "game:momifir" }, false),
            ("Cool, moderately wet mountainside (9 C, rain 140)", 9, 140, 160, new[] { "game:giantsequoia" }, false),
            ("Temperate lowland (10 C, rain 120)", 10, 120, 116, new string[0], false),
            ("Taiga (-6 C, rain 140)", -6, 140, 125, null, false),
            ("Dry steppe (12 C, rain 60)", 12, 60, 125, null, false),
            ("Tropics (30 C, rain 220)", 30, 220, 125, null, false),
            ("Shallow water in the tropics (28 C, rain 200)", 28, 200, 110, new[] { "game:redmangrove" }, true),
            ("Shallow water, temperate (12 C, rain 200)", 12, 200, 110, null, true),
            ("Mountain lake in the tropics (28 C, rain 200)", 28, 200, 150, null, true),
        })
        {
            // The climate map holds sea level values that the game adjusts for height: search the ones that give this ground climate.
            int t = Enumerable.Range(0, 256).OrderBy(v => Math.Abs(Climate.GetScaledAdjustedTemperature(v, y - SeaLevel) - temp)).First();
            int r = Enumerable.Range(0, 256).OrderBy(v => Math.Abs(Climate.GetRainFall(v, y) - rain)).First();
            var rnd = new LCGRandom(5);
            rnd.InitPositionSeed(1, 1);
            var count = new Dictionary<string, int>();
            int total = 0;
            for (int i = 0; i < Picks; i++)
            {
                var picked = supplier.GetRandomGenForClimate(rnd, all, t << 16 | r << 8, 210, y, water);
                if (picked == null) continue;
                string code = registry.First(kv => ReferenceEquals(kv.Value, picked.treeGen)).Key.ToString();
                count[code] = count.TryGetValue(code, out int c) ? c + 1 : 1;
                total++;
            }
            double Share(string code) => total == 0 ? 0 : 100.0 * (count.TryGetValue(code, out int c) ? c : 0) / total;
            var top = count.Where(kv => !NewTrees.Contains(kv.Key)).OrderByDescending(kv => kv.Value).Take(3).Select(kv => $"{kv.Key.Substring(5)} {Share(kv.Key):0}%");
            Console.WriteLine($"| {label} | " + string.Join(" | ", NewTrees.All.Select(s => $"{Share(s.Code):0.0}%")) + $" | {string.Join(", ", top)} |");
            foreach (var s in NewTrees.All)
            {
                if (expect == null && Share(s.Code) > 0) failures.Add($"{s.Code} spawns in the wrong climate: {label}");
                if (expect != null && expect.Contains(s.Code) && Share(s.Code) <= 0) failures.Add($"{s.Code} never spawns in its climate: {label}");
            }
        }
        Console.WriteLine();
    }
}

/// <summary>An interface that answers calls by method name and returns defaults for the rest.</summary>
public class Stub : DispatchProxy
{
    private System.Func<string, object> answer;
    public static T Of<T>(System.Func<string, object> answer) where T : class
    {
        var s = Create<T, Stub>();
        ((Stub)(object)s).answer = answer;
        return s;
    }
    protected override object Invoke(MethodInfo m, object[] a) => answer(m.Name)
        ?? (m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null);
}
