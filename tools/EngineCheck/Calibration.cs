using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RealisticTreeHeights;
using Vintagestory.API.Common;
using Vintagestory.ServerMods.NoObf;

public readonly record struct Measured(int med, int p90, int max, int blocks, int crown, int baseMed, int baseMax, string core);

/// <summary>
/// Finds the height and crown factors that bring each tree's median to its real-life target, by growing trees
/// with the game's own TreeGen and the mod's own changes, at the sizes worldgen gives. Writes them to
/// factors.json and widths.json; entries without a target are kept. Run tools/gen_defaults.py afterwards.
/// </summary>
public static class Calibration
{
    public static (Dictionary<string, double> height, Dictionary<string, double> crown, Dictionary<string, string> same) Targets(string tools)
    {
        var t = JObject.Parse(File.ReadAllText(Path.Combine(tools, "targets.json")));
        return (t["height"].ToObject<Dictionary<string, double>>(), t["crown"].ToObject<Dictionary<string, double>>(), t["sameHeightFactor"].ToObject<Dictionary<string, string>>());
    }

    public static void Run(string tools, string treegen, Sizes sizes, int n, System.Func<string, TreeGenConfig> load, System.Func<TreeGenConfig, string, Measured> measure)
    {
        var (heights, crowns, same) = Targets(tools);
        string factorsFile = Path.Combine(tools, "factors.json"), widthsFile = Path.Combine(tools, "widths.json");
        var factors = JObject.Parse(File.ReadAllText(factorsFile));
        var widths = JObject.Parse(File.ReadAllText(widthsFile));

        foreach (var name in sizes.All.Keys.Where(k => widths["typicalSize"][k] != null && !NewTrees.Contains("game:" + k)))
            widths["typicalSize"][name] = sizes.Median(name);
        widths["typicalSize"]["oldkapok"] = sizes.Median("oldkapok");
        foreach (var kv in (JObject)widths["typicalSize"]) Defaults.TypicalSizes["game:" + kv.Key] = (float)kv.Value;

        var mod = typeof(RealisticTreeHeightsModSystem);
        const BindingFlags priv = BindingFlags.NonPublic | BindingFlags.Static;
        var heightFactors = (Dictionary<string, float>)mod.GetField("factors", priv).GetValue(null);
        var crownFactors = (Dictionary<string, float>)mod.GetField("crownFactors", priv).GetValue(null);
        var locker = new object();
        Measured Grow(string name, double height, double crown)
        {
            var c = load(Path.Combine(treegen, name + ".json"));
            lock (locker) // the mod reads its factors from static tables
            {
                heightFactors["game:" + name] = (float)height;
                crownFactors["game:" + name] = (float)crown;
                var arg = new object[] { new AssetLocation("game", name), c };
                foreach (var step in new[] { "Scale", "ShapeBeforeWidths", "ApplyWidths", "ShapeAfterWidths" }) mod.GetMethod(step, priv).Invoke(null, arg);
            }
            return measure(c, name);
        }

        var names = Directory.GetFiles(treegen, "*.json").Select(Path.GetFileNameWithoutExtension).ToList();
        var found = new Dictionary<string, (double height, double crown, Measured m)>();
        Parallel.ForEach(names, name =>
        {
            double h = (double?)factors[name] ?? 1, c = (double?)widths["crown"][name] ?? 1;
            // Crowns get narrower as the tree gets taller and the other way round, a little: go over both twice.
            for (int round = 0; round < 2; round++)
            {
                if (heights.TryGetValue(name, out double height)) h = Solve(0.1, 15, height, f => Grow(name, f, c).med);
                if (crowns.TryGetValue(name, out double crown)) c = Solve(0.25, 6, crown, f => Grow(name, h, f).crown);
            }
            var m = Grow(name, h, c);
            lock (found) found[name] = (h, c, m);
        });

        Console.WriteLine("| Generator | Height factor, was | Height target | Median / p90 / max | Crown factor, was | Crown target | Crown | Blocks |");
        Console.WriteLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var name in names.OrderBy(x => x, StringComparer.Ordinal))
        {
            var (h, c, m) = found[name];
            Console.WriteLine($"| {name} | {h:0.##}, {factors[name]} | {(heights.TryGetValue(name, out double th) ? th : "-")} | {m.med} / {m.p90} / {m.max} | {c:0.##}, {widths["crown"][name] ?? 1} | {(crowns.TryGetValue(name, out double tc) ? tc : "-")} | {m.crown} | {m.blocks} |");
            if (heights.ContainsKey(name)) factors[name] = h;
            if (crowns.ContainsKey(name)) widths["crown"][name] = c;
            // The mod grows these two with its own generators: copy their crown medians from the table EngineCheck prints.
            if (name != "englishoak" && name != "willow") widths["crownWidth"][name] = m.crown;
        }
        foreach (var kv in same) factors[kv.Key] = factors[kv.Value];
        File.WriteAllText(factorsFile, JsonConvert.SerializeObject(factors, Formatting.Indented) + "\n");
        File.WriteAllText(widthsFile, JsonConvert.SerializeObject(widths, Formatting.Indented) + "\n");
    }

    /// <summary>
    /// The factor whose median is the target. Medians are whole blocks, so many factors give the same one:
    /// this takes the middle of that range.
    /// </summary>
    private static double Solve(double lo, double hi, double target, System.Func<double, double> median)
    {
        double Edge(double at)
        {
            double a = Math.Log(lo), b = Math.Log(hi);
            for (int i = 0; i < 9; i++)
            {
                double mid = (a + b) / 2;
                if (median(Math.Exp(mid)) < at) a = mid; else b = mid;
            }
            return (a + b) / 2;
        }
        return Math.Round(Math.Exp((Edge(target) + Edge(target + 0.6)) / 2), 2);
    }
}
