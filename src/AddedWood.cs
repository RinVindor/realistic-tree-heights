using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace RealisticTreeHeights;

/// <summary>
/// Gives the species the mod adds their own wood: logs, planks, furniture, boats, leaves, seeds, saplings and everything
/// else the game makes per wood type. The game builds most of those from one list, <c>worldproperties/block/wood</c>.
/// The files that also name woods one by one (roofs, crates, recipes, ...) are given each new wood wherever they
/// name its <see cref="Wood.Kin"/>, the game's most similar wood. Doing that by rule instead of with JSON patches covers
/// both game versions, whose files differ. Textures, shapes and names are in the mod's <c>assets</c> folder.
/// Runs on the server, after JSON patches (0.05) and before the game reads its block and item files (0.2);
/// clients get the finished blocks and items from the server.
/// </summary>
public class AddedWood : ModSystem
{
    /// <param name="Code">The wood's name in block codes; also the code of the tree its saplings grow into.</param>
    /// <param name="Kin">The game's wood whose properties it shares: burn time, strength, leaf colour, what can be made from it.</param>
    /// <param name="TreeType">As in the game's list of woods.</param>
    /// <param name="SeedKin">The game's wood whose seed chance and sapling growth time it shares; null for the game's general values.</param>
    /// <param name="Resin">Whether some trunks leak resin, as the game's pines do.</param>
    public sealed record Wood(string Code, string Kin, string TreeType, string SeedKin = null, bool Resin = false);

    // Ebony is as hard and dense as mangrove wood, but mangroves seed freely and grow up fast. The conifers are softwoods.
    // Small conifers seed like the game's larch; the giant sequoia, like its redwood, has very many leaves and grows slowly.
    public static readonly Wood[] Woods =
    {
        new("redmangrove", "ebony", "Tropical"),
        new("blackmangrove", "ebony", "Tropical"),
        new("sugi", "redwood", "Conifer", "larch"),
        new("hinoki", "redwood", "Conifer", "larch"),
        new("momifir", "redwood", "Conifer", "larch", Resin: true),
        new("giantsequoia", "redwood", "Conifer", "redwood"),
    };

    private const string WoodList = "worldproperties/block/wood.json";
    private static readonly string[] Folders = { "blocktypes/", "itemtypes/", "recipes/" };

    /// <summary>Logs with resin exist only for the woods this file names.</summary>
    private const string ResinLogs = "log-withresin.json";
    private const string ResinKin = "pine";

    /// <summary>
    /// Named after a wood without being made for every wood: story props, clothes and loot, and the quarter trunks that only
    /// the game's redwood has.
    /// </summary>
    private static readonly string[] SkippedFiles = { "clutter", "wearable/", "clothes/", "itemtypes/meta/", "log-section" };

    /// <summary>Recipes that use those quarter trunks.</summary>
    private const string QuarterTrunk = "logsection-";

    /// <summary>Where the game's general value suits the added woods better: their leaves have their own textures, their seeds their own shape.</summary>
    private static readonly HashSet<string> SkippedMaps = new() { "guiTransformByType", "groundTransformByType", "largeleavesByType", "smallleavesByType" };

    /// <summary>Follow <see cref="Wood.SeedKin"/>: the seed chance and how long a sapling takes.</summary>
    private static readonly HashSet<string> SeedMaps = new() { "quantityByType", "matureDaysByType" };

    /// <summary>Which tree a sapling grows into.</summary>
    private const string SaplingTree = "treeGenByType";

    /// <summary>Shapes of leaf blocks that are shared with the kin, so their name stays.</summary>
    private const string LeafShape = "plant/leaves/branchy-";

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    public override double ExecuteOrder() => 0.1;

    public override void AssetsLoaded(ICoreAPI api)
    {
        var list = api.Assets.TryGet(new AssetLocation("game", WoodList));
        if (list == null || !Edit(api, list, AddToWoodList))
        {
            api.Logger.Warning("[RealisticTreeHeights] The game's list of woods couldn't be read: the added trees get wood of the game's instead of their own.");
            return;
        }
        int files = Folders.SelectMany(f => api.Assets.GetMany(f, "game"))
            .Count(a => !SkippedFiles.Any(a.Location.Path.Contains) && Edit(api, a, a.Location.Path.EndsWith(ResinLogs) ? AddResinLogs : AddTwins));
        api.Logger.Notification("[RealisticTreeHeights] Added {0} woods ({1} files that name woods extended).", Woods.Length, files);
    }

    private static bool Edit(ICoreAPI api, IAsset asset, System.Func<JToken, bool> edit)
    {
        try
        {
            if (!asset.Location.Path.EndsWith(WoodList) && !AnyKin.IsMatch(asset.ToText())) return false;
            var json = asset.ToObject<JToken>();
            if (!edit(json)) return false;
            asset.Data = Encoding.UTF8.GetBytes(json.ToString());
            asset.IsPatched = true;
            return true;
        }
        catch (Exception e)
        {
            api.Logger.Warning("[RealisticTreeHeights] Couldn't add the mod's woods to {0}: {1}", asset.Location, e.Message);
            return false;
        }
    }

    public static bool AddToWoodList(JToken root)
    {
        if (root["variants"] is not JArray variants) return false;
        // The property's name is "Code" in the game's file; the game ignores case.
        var known = variants.OfType<JObject>().Select(v => (string)v.GetValue("code", StringComparison.OrdinalIgnoreCase)).ToHashSet();
        foreach (var wood in Woods)
            if (!known.Contains(wood.Code)) variants.Add(new JObject { ["Code"] = wood.Code, ["treeType"] = wood.TreeType });
        return true;
    }

    /// <summary>Adds each wood to a file next to every mention of its kin.</summary>
    /// <returns>Whether anything changed.</returns>
    public static bool AddTwins(JToken root)
    {
        bool changed = false;
        foreach (var group in Woods.GroupBy(w => w.Kin)) changed |= AddTwins(root, new Kin(group.Key), group.ToArray());
        return changed;
    }

    /// <summary>The same for the game's logs with resin.</summary>
    public static bool AddResinLogs(JToken root) => AddTwins(root, new Kin(ResinKin), Woods.Where(w => w.Resin).ToArray());

    /// <summary>Any wood that a file could be extended for.</summary>
    private static readonly Regex AnyKin = new(string.Join("|", Woods.Select(w => w.Kin).Append(ResinKin).Distinct()), RegexOptions.Compiled);

    /// <summary>A wood of the game's as a whole word, so "ebony" isn't found in "agedebony".</summary>
    private sealed class Kin
    {
        private readonly string name;
        private readonly Regex word;

        public Kin(string name)
        {
            this.name = name;
            word = new Regex($"(?<![A-Za-z]){name}(?![A-Za-z])", RegexOptions.Compiled);
        }

        public bool In(string text) => word.IsMatch(text);
        public string Replace(string text, string wood) => text.Contains(LeafShape) ? text : word.Replace(text, wood);
        /// <summary>In a regular expression (it starts with @) the woods join the alternatives.</summary>
        public string Join(string regex, Wood[] woods) => word.Replace(regex, name + "|" + string.Join("|", woods.Select(w => w.Code)));

        public JToken Twin(JToken token, string wood)
        {
            var copy = token.DeepClone();
            if (copy is JValue { Type: JTokenType.String } text) return Replace((string)text, wood);
            if (copy is JContainer container)
                foreach (var v in container.DescendantsAndSelf().OfType<JValue>().Where(v => v.Type == JTokenType.String).ToList())
                    v.Value = Replace((string)v, wood);
            return copy;
        }
    }

    /// <summary>
    /// Adds an entry per wood next to every entry for the kin: keys of objects, texts in lists, and stacks in the creative
    /// inventory. New entries go before the kin's, because in a ...ByType map the first match wins.
    /// </summary>
    private static bool AddTwins(JToken token, Kin kin, Wood[] woods)
    {
        bool changed = false;
        if (token is JObject obj)
        {
            foreach (var p in obj.Properties().ToList())
            {
                if (SkippedMaps.Contains(p.Name)) continue;
                if (SeedMaps.Contains(p.Name))
                {
                    foreach (var group in woods.Where(w => w.SeedKin != null).GroupBy(w => w.SeedKin))
                        if (p.Value is JObject map)
                            foreach (var entry in map.Properties().ToList()) changed |= AddKeys(map, entry, new Kin(group.Key), group.ToArray());
                    continue;
                }
                changed |= AddTwins(p.Value, kin, woods);
                changed |= AddKeys(obj, p, kin, woods);
            }
        }
        else if (token is JArray array)
        {
            bool stacks = (array.Parent as JProperty)?.Name == "stacks";
            foreach (var item in array.ToList())
            {
                if (item.Type != JTokenType.String && !(stacks && item is JObject))
                {
                    if (!item.ToString().Contains(QuarterTrunk)) changed |= AddTwins(item, kin, woods);
                    continue;
                }
                if (!kin.In(item.ToString())) continue;
                if (item.Type == JTokenType.String && ((string)item).StartsWith('@')) item.Replace(kin.Join((string)item, woods));
                else
                    foreach (var wood in woods)
                    {
                        var twin = kin.Twin(item, wood.Code);
                        if (!array.Any(t => JToken.DeepEquals(t, twin))) item.AddBeforeSelf(twin);
                    }
                changed = true;
            }
        }
        return changed;
    }

    /// <summary>Adds the woods' own entries for one property of an object, if its name has the kin in it.</summary>
    private static bool AddKeys(JObject obj, JProperty p, Kin kin, Wood[] woods)
    {
        if (!kin.In(p.Name)) return false;
        if (p.Name.StartsWith('@'))
        {
            string joined = kin.Join(p.Name, woods);
            if (obj.ContainsKey(joined)) return false;
            p.Replace(new JProperty(joined, p.Value));
            return true;
        }
        bool changed = false;
        foreach (var wood in woods)
        {
            string name = kin.Replace(p.Name, wood.Code);
            if (obj.ContainsKey(name)) continue; // set by a patch of the player's or of another mod
            var value = (obj.Parent as JProperty)?.Name == SaplingTree ? wood.Code : kin.Twin(p.Value, wood.Code);
            p.AddBeforeSelf(new JProperty(name, value));
            changed = true;
        }
        return changed;
    }
}
