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
/// Gives the two mangroves their own wood: logs, planks, furniture, boats, leaves, seeds, saplings and everything
/// else the game makes per wood type. The game builds most of those from one list, <c>worldproperties/block/wood</c>.
/// The files that also name woods one by one (roofs, crates, recipes, ...) are given the mangroves wherever they
/// name <see cref="Kin"/>, a wood just as hard and dense. Doing that by rule instead of with JSON patches covers both game
/// versions, whose files differ. Textures, shapes and names are in the mod's <c>assets</c> folder.
/// Runs on the server, after JSON patches (0.05) and before the game reads its block and item files (0.2);
/// clients get the finished blocks and items from the server.
/// </summary>
public class MangroveWood : ModSystem
{
    public static readonly string[] Woods = { "redmangrove", "blackmangrove" };

    /// <summary>The game's wood whose properties the mangroves share: burn time, strength, tool durability.</summary>
    public const string Kin = "ebony";

    private const string WoodList = "worldproperties/block/wood.json";
    private static readonly string[] Folders = { "blocktypes/", "itemtypes/", "recipes/" };

    /// <summary>Named after a wood without being made for every wood: story props, clothes and loot.</summary>
    private static readonly string[] SkippedFiles = { "clutter", "wearable/", "clothes/", "itemtypes/meta/" };

    /// <summary>Where the game's general value suits mangroves better: they seed freely, grow up fast, and their seed has its own shape.</summary>
    private static readonly HashSet<string> SkippedMaps = new() { "quantityByType", "matureDaysByType", "guiTransformByType", "groundTransformByType" };

    /// <summary>The kin as a whole word, so not in "agedebony".</summary>
    private static readonly Regex KinWord = new($"(?<![A-Za-z]){Kin}(?![A-Za-z])", RegexOptions.Compiled);

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    public override double ExecuteOrder() => 0.1;

    public override void AssetsLoaded(ICoreAPI api)
    {
        var list = api.Assets.TryGet(new AssetLocation("game", WoodList));
        if (list == null || !Edit(api, list, AddToWoodList))
        {
            api.Logger.Warning("[RealisticTreeHeights] The game's list of woods couldn't be read: the mangroves get {0} wood instead of their own.", Kin);
            return;
        }
        int files = Folders.SelectMany(f => api.Assets.GetMany(f, "game"))
            .Count(a => !SkippedFiles.Any(a.Location.Path.Contains) && KinWord.IsMatch(a.ToText()) && Edit(api, a, AddTwins));
        api.Logger.Notification("[RealisticTreeHeights] Added red and black mangrove wood ({0} files that name woods extended).", files);
    }

    private static bool Edit(ICoreAPI api, IAsset asset, System.Func<JToken, bool> edit)
    {
        try
        {
            var json = asset.ToObject<JToken>();
            if (!edit(json)) return false;
            asset.Data = Encoding.UTF8.GetBytes(json.ToString());
            asset.IsPatched = true;
            return true;
        }
        catch (Exception e)
        {
            api.Logger.Warning("[RealisticTreeHeights] Couldn't add mangrove wood to {0}: {1}", asset.Location, e.Message);
            return false;
        }
    }

    public static bool AddToWoodList(JToken root)
    {
        if (root["variants"] is not JArray variants) return false;
        // The property's name is "Code" in the game's file; the game ignores case.
        var known = variants.OfType<JObject>().Select(v => (string)v.GetValue("code", StringComparison.OrdinalIgnoreCase)).ToHashSet();
        foreach (var wood in Woods)
            if (!known.Contains(wood)) variants.Add(new JObject { ["Code"] = wood, ["treeType"] = "Tropical" });
        return true;
    }

    /// <summary>
    /// Adds an entry per mangrove next to every entry for <see cref="Kin"/>: keys of objects, texts in lists, and
    /// stacks in the creative inventory. In a regular expression (it starts with @) they join the alternatives.
    /// </summary>
    /// <returns>Whether anything changed.</returns>
    public static bool AddTwins(JToken token)
    {
        bool changed = false;
        if (token is JObject obj)
        {
            foreach (var p in obj.Properties().ToList())
            {
                if (SkippedMaps.Contains(p.Name)) continue;
                changed |= AddTwins(p.Value);
                if (!KinWord.IsMatch(p.Name)) continue;
                if (p.Name.StartsWith('@'))
                {
                    string joined = Joined(p.Name);
                    if (obj.ContainsKey(joined)) continue;
                    p.Replace(new JProperty(joined, p.Value));
                    changed = true;
                    continue;
                }
                foreach (var wood in Woods)
                {
                    string name = KinWord.Replace(p.Name, wood);
                    if (obj.ContainsKey(name)) continue; // set by a patch of the player's or of another mod
                    p.AddBeforeSelf(new JProperty(name, Twin(p.Value, wood)));
                    changed = true;
                }
            }
        }
        else if (token is JArray array)
        {
            bool stacks = (array.Parent as JProperty)?.Name == "stacks";
            foreach (var item in array.ToList())
            {
                if (item.Type != JTokenType.String && !(stacks && item is JObject))
                {
                    changed |= AddTwins(item);
                    continue;
                }
                if (!KinWord.IsMatch(item.ToString())) continue;
                if (item.Type == JTokenType.String && ((string)item).StartsWith('@')) item.Replace(Joined((string)item));
                else
                    foreach (var wood in Woods)
                    {
                        var twin = Twin(item, wood);
                        if (!array.Any(t => JToken.DeepEquals(t, twin))) item.AddBeforeSelf(twin);
                    }
                changed = true;
            }
        }
        return changed;
    }

    private static string Joined(string regex) => KinWord.Replace(regex, Kin + "|" + string.Join("|", Woods));

    private static JToken Twin(JToken token, string wood)
    {
        var copy = token.DeepClone();
        if (copy is JValue { Type: JTokenType.String } text) return KinWord.Replace((string)text, wood);
        if (copy is JContainer container)
            foreach (var v in container.DescendantsAndSelf().OfType<JValue>().Where(v => v.Type == JTokenType.String).ToList())
                v.Value = KinWord.Replace((string)v, wood);
        return copy;
    }
}
