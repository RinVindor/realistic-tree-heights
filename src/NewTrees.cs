using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Tree species the game doesn't have: sugi, hinoki, momi fir, giant sequoia and two mangroves. They are registered as
/// generators next to the game's own (so <c>/wgen tree sugi</c> works) and added to the list worldgen
/// picks from. Each has its own wood, leaves and seeds (<see cref="AddedWood"/>).
/// </summary>
public static class NewTrees
{
    /// <param name="Code">Generator code, in the game's domain because /wgen tree only looks there.</param>
    /// <param name="Source">The game's generator that lends its forest floor, and its blocks if the species' own are missing.</param>
    /// <param name="Wood">The species' own wood type.</param>
    /// <param name="CoastOnly">Not in the game's worldgen list: only <see cref="MangroveCoast"/> plants it, at sizes from Climate.</param>
    public sealed record Species(string Code, string Source, TreeForm Form, TreeVariant Climate, string Wood, bool CoastOnly = false)
    {
        /// <summary>The blocks the tree is made of, not resolved to ids yet.</summary>
        public TreeGenBlocks OwnBlocks() => new()
        {
            logBlockCode = new AssetLocation($"game:log-grown-{Wood}-ud"),
            leavesBlockCode = new AssetLocation($"game:leaves-grown-{Wood}"),
            leavesBranchyBlockCode = new AssetLocation($"game:leavesbranchy-grown-{Wood}"),
            otherLogBlockCode = Form is ConiferForm { Resin: true } ? new AssetLocation($"game:log-resin-{Wood}-ud") : null,
        };
    }

    // Climate is in the game's units, as in treengenproperties.json: yearly mean temperature in degrees C,
    // rain, fertility and forest 0-255, height as a share of the world height (sea level is about 0.43).
    // SuitabilitySizeBonus is 0: the game adds that bonus by spawn weight, which would make rare trees
    // larger than MaxSize. Size 1 is a tree of the form's TypicalHeight.
    public static readonly Species[] All =
    {
        // Cryptomeria japonica. 30-50 m, straight trunk of 1-2 m, narrow cone of dense, tufted foliage.
        // Wet, fertile lowland and valleys.
        new("game:sugi", "game:redwoodpine", new ConiferForm
        {
            TypicalHeight = 36, MaxHeight = 52, TrunkDiameter = 1.6f, TrunkPower = 1.2f,
            ClearTrunkMin = 0.2f, ClearTrunkMax = 0.36f, CrownRadius = 0.125f, CrownPower = 1.05f,
            RingSpacing = 2.1f, BranchesPerRadius = 1.4f, Rise = 0.3f, Droop = 0.5f, Spray = 0.38f, Fill = 0.7f,
        }, Where(80, 0.55f, 1.4f, temp: (8, 18), rain: (160, 255), fert: (60, 255), forest: (80, 255), height: (0.4f, 0.85f)), Wood: "sugi"),

        // Chamaecyparis obtusa. 20-35 m, slender trunk up to 1 m, narrow crown with a rounded top and flat,
        // drooping sprays. Drier, poorer ground and ridges.
        new("game:hinoki", "game:fir", new ConiferForm
        {
            TypicalHeight = 25, MaxHeight = 36, TrunkDiameter = 0.8f, TrunkPower = 1.2f,
            ClearTrunkMin = 0.25f, ClearTrunkMax = 0.4f, CrownRadius = 0.13f, CrownPower = 0.5f,
            RingSpacing = 2.2f, BranchesPerRadius = 1.2f, Rise = 0.05f, Droop = 0.5f, Spray = 0.5f, Fill = 0.3f,
        }, Where(50, 0.55f, 1.4f, temp: (7, 17), rain: (140, 215), fert: (20, 170), forest: (60, 255), height: (0.45f, 1f)), Wood: "hinoki"),

        // Abies firma. 30-50 m, trunk of 1-2 m, broad crown of long level branches in clear tiers.
        // Low mountains, mixed in with broadleaved trees.
        new("game:momifir", "game:fir", new ConiferForm
        {
            TypicalHeight = 35, MaxHeight = 50, TrunkDiameter = 1.5f, TrunkPower = 1.2f,
            ClearTrunkMin = 0.18f, ClearTrunkMax = 0.32f, CrownRadius = 0.165f, CrownPower = 0.7f,
            RingSpacing = 2.7f, BranchesPerRadius = 1.3f, Rise = 0.12f, Droop = 0.05f, Spray = 0.45f, Fill = 0.2f,
            Resin = true,
        }, Where(40, 0.55f, 1.4f, temp: (8, 18), rain: (130, 220), fert: (40, 255), forest: (60, 255), height: (0.42f, 0.9f)), Wood: "momifir"),

        // Sequoiadendron giganteum. About 76 m when mature, trunk of 3-6 m over a flared foot, bare for the
        // first third to half; a dense cone until about 55 m. Rare, on cool mountain slopes.
        new("game:giantsequoia", "game:redwoodpine", new ConiferForm
        {
            TypicalHeight = 76, MaxHeight = 92, TrunkDiameter = 5f, TrunkPower = 2f, Flare = 1.7f, FlareHeight = 3.5f,
            ClearTrunkMin = 0.36f, ClearTrunkMax = 0.5f, CrownRadius = 0.135f, CrownPower = 0.85f,
            RingSpacing = 2.2f, BranchesPerRadius = 1.3f, Rise = 0.15f, Droop = 0.25f, Spray = 0.4f, Fill = 0.6f,
            OldFromHeight = 55,
        }, Where(6, 0.65f, 1.2f, temp: (5, 13), rain: (110, 170), fert: (50, 255), forest: (120, 255), height: (0.49f, 0.72f)), Wood: "giantsequoia"),

        // Rhizophora mangle. 10-15 m on open coasts, 20-25 m along sheltered water, slender trunk on arching prop
        // roots, narrow irregular crown. MangroveCoast plants it in the sea; this climate is for the edges of
        // tropical fresh water at sea level, where the game has no tree of its own.
        new(MangroveCoast.Red, "game:purpleheart", new MangroveForm
        {
            TypicalHeight = 14, MaxHeight = 25, PropRoots = true, CrownBase = 0.45f, LimbBase = 0.42f, CrownRadius = 0.25f,
        }, Where(60, 0.55f, 1.45f, temp: (23, 40), rain: (110, 255), fert: (0, 255), forest: (40, 255), height: (0.42f, 0.44f), EnumTreeHabitat.Water), Wood: "redmangrove"),

        // Avicennia germinans. 10-15 m, short trunk that soon splits into a broad, rounded crown. Low ground behind
        // the red mangroves, so only MangroveCoast plants it.
        new(MangroveCoast.Black, "game:ebony", new MangroveForm
        {
            TypicalHeight = 11, MaxHeight = 16, CrownBase = 0.36f, LimbBase = 0.24f, CrownRadius = 0.42f,
        }, Where(0, 0.5f, 1.4f, temp: (19, 40), rain: (0, 255), fert: (0, 255), forest: (0, 255), height: (0.4f, 0.46f)), Wood: "blackmangrove", CoastOnly: true),
    };

    private static TreeVariant Where(float weight, float minSize, float maxSize, (int min, int max) temp, (int min, int max) rain,
        (int min, int max) fert, (int min, int max) forest, (float min, float max) height,
        EnumTreeHabitat habitat = EnumTreeHabitat.Land) => new()
    {
        Habitat = habitat, Weight = weight, MinSize = minSize, MaxSize = maxSize, SuitabilitySizeBonus = 0,
        MinTemp = temp.min, MaxTemp = temp.max, MinRain = rain.min, MaxRain = rain.max, MinFert = fert.min, MaxFert = fert.max,
        MinForest = forest.min, MaxForest = forest.max, MinHeight = height.min, MaxHeight = height.max,
    };

    public static bool Contains(string key) => Find(key) != null;

    public static Species Find(string key) => Array.Find(All, s => s.Code == key);

    /// <summary>
    /// The variants to append to the game's worldgen tree list. <paramref name="abundance"/> is how common a
    /// species is compared with the default; 0 leaves it out (a weight of 0 would not: the game picks such a
    /// tree when nothing else fits).
    /// </summary>
    public static List<TreeVariant> Variants(System.Func<string, float> abundance)
    {
        var list = new List<TreeVariant>();
        foreach (var s in All)
        {
            float k = abundance(s.Code);
            if (s.CoastOnly || !(k > 0)) continue;
            var c = s.Climate;
            var t = new TreeVariant
            {
                Generator = new AssetLocation(s.Code), Weight = c.Weight * Math.Min(k, 100f), Habitat = c.Habitat,
                MinSize = c.MinSize, MaxSize = c.MaxSize, SuitabilitySizeBonus = c.SuitabilitySizeBonus,
                MinTemp = c.MinTemp, MaxTemp = c.MaxTemp, MinRain = c.MinRain, MaxRain = c.MaxRain, MinFert = c.MinFert, MaxFert = c.MaxFert,
                MinForest = c.MinForest, MaxForest = c.MaxForest, MinHeight = c.MinHeight, MaxHeight = c.MaxHeight,
            };
            t.AfterDeserialization(default(StreamingContext)); // works out the middle and range the game compares with
            list.Add(t);
        }
        return list;
    }
}
