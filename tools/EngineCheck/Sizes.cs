using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using RealisticTreeHeights;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

/// <summary>
/// The sizes worldgen gives each tree, taken from the game's own WgenTreeSupplier. The game adds a bonus to a
/// tree's random size that is larger the lower its spawn weight and the worse the climate suits it, so the
/// sizes can't be read from treengenproperties.json alone. Stored as 101 percentiles per generator.
/// </summary>
public class Sizes
{
    private readonly Dictionary<string, float[]> percentiles;
    public Sizes(Dictionary<string, float[]> percentiles) => this.percentiles = percentiles;
    public Dictionary<string, float[]> All => percentiles;

    /// <summary>A generator worldgen never uses (oldkapok) gets the default MinSize 0.2 and MaxSize 1 with most of the default bonus, about
    /// the size of a planted sapling (0.6 to 1.1).</summary>
    private static readonly float[] Default = Enumerable.Range(0, 101).Select(i => 0.45f + 0.8f * i / 100f).ToArray();

    public float[] Of(string name) => percentiles.TryGetValue(name, out var p) ? p : Default;
    public float Median(string name) => Of(name)[50];
    public float Draw(string name, Random rnd)
    {
        var p = Of(name);
        double at = rnd.NextDouble() * 100;
        int i = Math.Min(99, (int)at);
        return p[i] + (p[i + 1] - p[i]) * (float)(at - i);
    }

    /// <summary>
    /// Asks the game which tree it would grow on many random spots. Temperature and rain are spread evenly over the
    /// climate map's range; heights lie mostly near sea level (median about 18 blocks above); forest spots are
    /// kept with chance forest squared, as worldgen does. A world 256 blocks high.
    /// </summary>
    /// <param name="heightPower">Higher puts more of the land near sea level.</param>
    public static Sizes Measure(JObject props, int picks, double heightPower = 2.5, int seed = 1)
    {
        var result = new Dictionary<string, float[]>();
        foreach (var list in new[] { "treegens", "shrubgens" })
        {
            var variants = props[list].Select(t => t.ToObject<TreeVariant>()).ToList();
            if (list == "treegens") variants.AddRange(NewTrees.Variants(_ => 1f));
            // A generator can be listed more than once; give every entry its own name to tell them apart.
            var names = variants.Select(v => v.Generator.Path).ToArray();
            for (int i = 0; i < variants.Count; i++) variants[i].Generator = new AssetLocation("game", "entry" + i);
            var all = variants.ToArray();
            var (supplier, registry) = ClimateCheck.Supplier(all);
            var index = new Dictionary<ITreeGenerator, int>(ReferenceEqualityComparer.Instance);
            for (int i = 0; i < all.Length; i++) index[registry[all[i].Generator]] = i;

            var sizes = all.Select(_ => new List<float>()).ToArray();
            var rnd = new Random(seed);
            var lcg = new LCGRandom(5);
            lcg.InitPositionSeed(seed, 1);
            for (int i = 0; i < picks; i++)
            {
                int forest;
                do forest = rnd.Next(256); while (rnd.NextDouble() > forest / 255.0 * forest / 255.0);
                int y = ClimateCheck.SeaLevel + 1 + (int)(100 * Math.Pow(rnd.NextDouble(), heightPower));
                var picked = supplier.GetRandomGenForClimate(lcg, all, rnd.Next(256) << 16 | rnd.Next(256) << 8, forest, y, rnd.Next(10) == 0);
                if (picked != null) sizes[index[picked.treeGen]].Add(picked.size);
            }
            for (int i = 0; i < all.Length; i++)
            {
                // The first entry is the generator's typical tree, except the old oak, whose second entry holds the big ones.
                bool main = names[i] == "oldenglishoak" ? Array.LastIndexOf(names, names[i]) == i : Array.IndexOf(names, names[i]) == i;
                if (!main || result.ContainsKey(names[i])) continue;
                // Too rare to have come up often: ask about this entry alone.
                for (int k = 0; sizes[i].Count < 1000 && k < 10 * picks; k++)
                {
                    int y = ClimateCheck.SeaLevel + 1 + (int)(100 * Math.Pow(rnd.NextDouble(), heightPower));
                    var picked = supplier.GetRandomGenForClimate(lcg, new[] { all[i] }, rnd.Next(256) << 16 | rnd.Next(256) << 8, rnd.Next(256), y, all[i].Habitat == EnumTreeHabitat.Water);
                    if (picked != null) sizes[i].Add(picked.size);
                }
                if (sizes[i].Count < 100) continue;
                sizes[i].Sort();
                result[names[i]] = Enumerable.Range(0, 101).Select(q => (float)Math.Round(sizes[i][(int)Math.Round(q / 100.0 * (sizes[i].Count - 1))], 3)).ToArray();
            }
        }
        return new Sizes(result);
    }

    /// <summary>The average of several game versions' sizes: spawn weights, and so sizes, differ a little between them.</summary>
    public static Sizes Average(IEnumerable<Sizes> versions)
    {
        var all = versions.ToList();
        return new Sizes(all.SelectMany(v => v.All.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToDictionary(k => k, k =>
        {
            var have = all.Where(v => v.All.ContainsKey(k)).Select(v => v.All[k]).ToList();
            return Enumerable.Range(0, 101).Select(i => (float)Math.Round(have.Average(p => p[i]), 3)).ToArray();
        }));
    }

    public static Sizes Load(string file) => new(JObject.Parse(File.ReadAllText(file)).ToObject<Dictionary<string, float[]>>());

    public void Save(string file) => File.WriteAllText(file, "{\n" + string.Join(",\n", percentiles.Select(kv =>
        $"  \"{kv.Key}\": [" + string.Join(", ", kv.Value.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]")) + "\n}\n");
}
