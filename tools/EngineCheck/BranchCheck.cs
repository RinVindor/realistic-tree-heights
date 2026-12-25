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
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;
using Vintagestory.ServerMods;

/// <summary>
/// The slim branches (BlockTreeBranch): the generated block file and shapes against the code's directions, whole oaks
/// (every piece joined to the trunk), the player on the limbs, and chopping beside another oak.
/// ENGINECHECK_DUMP=folder writes a few oaks' blocks as CSV, for drawing them.
/// </summary>
public static class BranchCheck
{
    private const int FirstId = 1000;
    private const float PlayerWidth = 0.6f, PlayerHeight = 1.85f, StepHeight = 0.6f; // entities/humanoid/player.json, EntityBehaviorControlledPhysics

    private static string Assets(string tools) => Path.Combine(tools, "../assets/realistictreeheights");

    /// <summary>The branch blocks of a wood as the game would load them from the mod's block file, ids from 1000.</summary>
    public static Dictionary<int, Block> Blocks(string tools, string wood)
    {
        var file = JObject.Parse(File.ReadAllText(Path.Combine(Assets(tools), "blocktypes/treebranch.json")));
        var d = new Dictionary<int, Block>();
        int id = FirstId;
        foreach (int size in BlockTreeBranch.Sizes)
            foreach (var dir in BlockTreeBranch.Directions)
            {
                var code = new AssetLocation("realistictreeheights", $"treebranch-{wood}-{size}-{dir.code}");
                JToken Of(JToken holder, string name) => holder[name] ?? ((JObject)holder[name + "ByType"]).Properties().FirstOrDefault(p => WildcardUtil.Match(p.Name, code.Path))?.Value;
                var b = new BlockTreeBranch
                {
                    BlockId = id, Code = code, Replaceable = (int)Of(file, "replaceable"),
                    BlockMaterial = Enum.Parse<EnumBlockMaterial>((string)Of(file, "blockmaterial")),
                    Attributes = new JsonObject(new JObject
                    {
                        ["treeFellingGroupCode"] = ((string)Of(file["attributes"], "treeFellingGroupCode")).Replace("{wood}", wood),
                        ["treeFellingGroupSpreadIndex"] = Of(file["attributes"], "treeFellingGroupSpreadIndex"),
                    }),
                };
                typeof(BlockTreeBranch).GetMethod("ReadVariant", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, null);
                d[id++] = b;
            }
        return d;
    }

    /// <summary>Slim branch ids for a generator, for the blocks from <see cref="Blocks"/>.</summary>
    public static int[] Ids(Dictionary<int, Block> blocks) => BlockTreeBranch.Ids(code => blocks.Values.FirstOrDefault(b => b.Code.Equals(code)), blocks.Values.First().Code.Path.Split('-')[1]);

    public static void Run(string vs, string tools, OakGenerator oak, OakGenerator oldOak, Dictionary<int, Block> types, System.Func<Random, float> size, List<string> failures)
    {
        CheckShapes(tools, failures);
        var r = Grow("englishoak", oak, types, size, 100, failures);
        Console.WriteLine($"Slim branches, 100 oaks: {r.Branches} branch blocks (median), {r.Landable} of them a player can land on (6/16 or thicker, not upright, room to stand). {r.Steep} of {r.Joints} joints need a jump (another branch is in the way).");
        if (r.Steep > r.Joints / 50) failures.Add($"Slim oak: a player can't walk over {r.Steep} of {r.Joints} joints");
        if (r.LandableP10 < 10) failures.Add($"Slim oak: few places to land ({r.LandableP10} at the 10th percentile)");

        // Two oaks with crowns that meet: chopping one must leave the other's trunk, and nearly all of its branches.
        foreach (var gen in new[] { oldOak, oak }) ChopPairs(gen, types, size, failures);
        Console.WriteLine();
    }

    /// <param name="Reach">Median distance of the places to land from where the tree stands.</param>
    public readonly record struct Grown(int Branches, int Landable, int LandableP10, double Reach, int Joints, int Steep, int Blocks, int Height, int Crown, int SolidLeaves, double Ms);

    /// <summary>Grows trees and checks every slim branch: joined to the trunk or a branch at least as thick, and a player lands on it.</summary>
    public static Grown Grow(string name, ITreeGenerator gen, Dictionary<int, Block> types, System.Func<Random, float> size, int n, List<string> failures)
    {
        var rnd = new Random(1);
        var landable = new List<int>(); var branches = new List<int>(); var blocks = new List<int>(); var heights = new List<int>(); var crowns = new List<int>(); var solid = new List<int>();
        var reach = new List<double>(); var ms = new List<double>();
        int empty = 0, loose = 0, joints = 0, steep = 0, trapped = 0;
        string dump = Environment.GetEnvironmentVariable("ENGINECHECK_DUMP");
        for (int i = 0; i < n; i++)
        {
            var (ba, w) = World(types);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            gen.GrowTree(ba, new BlockPos(5000, 100, 5000, 0), new TreeGenParams { size = size(rnd), skipForestFloor = true }, new NormalRandom(i + 1));
            ms.Add(clock.Elapsed.TotalMilliseconds);
            if (w.Placed.Count == 0) { empty++; continue; }
            blocks.Add(w.Placed.Count);
            heights.Add(w.Placed.Keys.Max(k => k.y) - 100);
            crowns.Add(Math.Max(w.Placed.Keys.Max(k => k.x) - w.Placed.Keys.Min(k => k.x), w.Placed.Keys.Max(k => k.z) - w.Placed.Keys.Min(k => k.z)) + 1);
            solid.Add(w.Placed.Values.Count(id => id == 3 || id > 20 && id < 30));
            var pieces = w.Placed.Where(kv => kv.Value >= FirstId).ToDictionary(kv => kv.Key, kv => (BlockTreeBranch)types[kv.Value]);
            branches.Add(pieces.Count);
            int land = 0;
            foreach (var (k, b) in pieces)
            {
                var dir = BlockTreeBranch.Directions[b.Parent];
                var from = (x: k.x + dir.x, y: k.y + dir.y, z: k.z + dir.z);
                bool wood = w.Placed.TryGetValue(from, out int id) && (id == 1 || id >= FirstId && ((BlockTreeBranch)types[id]).Thickness >= b.Thickness);
                if (!wood) loose++;
                if (b.Thickness < 6 || dir.x == 0 && dir.z == 0) continue;
                double? y = Land(ba, k.x + 0.5, k.y + 1.99, k.z + 0.5);
                if (y == null) continue;
                land++;
                reach.Add(Math.Sqrt((k.x - 5000) * (k.x - 5000) + (k.z - 5000) * (k.z - 5000)));
                if (y < k.y + 0.5) trapped++; // fell past the wood instead of landing on it
                // Up to the parent piece in quarter steps: each must be low enough to walk up, unless another branch is in the way.
                if (pieces.TryGetValue(from, out var p) && p.Thickness >= 6)
                {
                    joints++;
                    double at = y.Value;
                    for (int s = 1; s <= 4; s++)
                    {
                        double t = s / 4.0, next = Top(ba, k.x + 0.5 + dir.x * t, k.y + dir.y * t, k.z + 0.5 + dir.z * t) ?? -1;
                        if (next < 0 || next - at > StepHeight) { if (dir.y >= 0 || next < 0) steep++; break; }
                        at = next;
                    }
                }
            }
            landable.Add(land);
            if (dump != null && i < 12) File.WriteAllLines(Path.Combine(dump, $"{name}-{i}.csv"), w.Placed.Select(kv => $"{kv.Key.x - 5000},{kv.Key.y - 100},{kv.Key.z - 5000},{(kv.Value >= FirstId ? types[kv.Value].Code.Path : kv.Value == 1 ? "log" : "leaves")}"));
        }
        if (empty > n / 20) { failures.Add($"{name}: {empty} of {n} trees grew nothing"); return default; }
        n -= empty;
        foreach (var l in new[] { landable, branches, blocks, heights, crowns, solid }) l.Sort();
        reach.Sort(); ms.Sort();
        if (loose > 0) failures.Add($"{name}, slim branches: {loose} branch blocks not joined to a trunk or a branch at least as thick");
        if (trapped > 0) failures.Add($"{name}, slim branches: a player falls past the wood on {trapped} branch blocks");
        return new Grown(branches[n / 2], landable[n / 2], landable[n / 10], reach.Count == 0 ? 0 : reach[reach.Count / 2], joints, steep, blocks[n / 2], heights[n / 2], crowns[n / 2], solid[n / 2], ms[n / 2]);
    }

    /// <summary>One tree species, grown with and without slim branches.</summary>
    public sealed record Species(string Name, ITreeGenerator Slim, ITreeGenerator Before, Dictionary<int, Block> Types, System.Func<Random, float> Size, bool PropRoots);

    /// <summary>Every species with slim branches: size as before, joints, places to land, and chopping.</summary>
    public static void RunAll(IEnumerable<Species> all, int n, List<string> failures)
    {
        Console.WriteLine("Slim branches on every species, compared with the same tree without them (before -> now). Landable: 6/16 or thicker, not upright, with room to stand. Reach: median distance of those from the trunk. Left: blocks still standing after chopping, trees within the axe's limit.");
        Console.WriteLine();
        Console.WriteLine("| Generator | Height | Crown | Blocks per tree | Solid leaf blocks | Branch blocks | Landable median / p10 | Reach | Joints in the way | ms per tree | Left median / p90 | Chopping time |");
        Console.WriteLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        var rows = System.Threading.Tasks.Task.WhenAll(all.Select(s => System.Threading.Tasks.Task.Run(() =>
        {
            var problems = new List<string>();
            var a = Grow(s.Name, s.Before, s.Types, s.Size, n, problems);
            var b = Grow(s.Name, s.Slim, s.Types, s.Size, n, problems);
            var ca = ChopCheck.Run(s.Before, s.Types, s.Size, n, s.PropRoots);
            var cb = ChopCheck.Run(s.Slim, s.Types, s.Size, n, s.PropRoots);
            if (Math.Abs(a.Height - b.Height) > Math.Max(1, a.Height / 20)) problems.Add($"{s.Name}: slim branches change the height from {a.Height} to {b.Height}");
            if (Math.Abs(a.Crown - b.Crown) > Math.Max(1, a.Crown / 10)) problems.Add($"{s.Name}: slim branches change the crown from {a.Crown} to {b.Crown}");
            if (b.Branches == 0) problems.Add($"{s.Name}: no slim branches");
            if (cb.LogsLeftTrees > ca.LogsLeftTrees + n / 20 || cb.LeftP90 > Math.Max(10, ca.LeftP90 + 2)) problems.Add($"{s.Name}: chopping leaves {cb.LeftMedian:0.0}% / {cb.LeftP90:0.0}% of the tree standing ({ca.LeftMedian:0.0}% / {ca.LeftP90:0.0}% without slim branches), {cb.LogsLeftTrees} trees keep logs ({ca.LogsLeftTrees})");
            return (row: $"| {s.Name} | {a.Height} -> {b.Height} | {a.Crown} -> {b.Crown} | {a.Blocks} -> {b.Blocks} | {a.SolidLeaves} -> {b.SolidLeaves} | {b.Branches} | {b.Landable} / {b.LandableP10} | {b.Reach:0.0} | {b.Steep} of {b.Joints} | {a.Ms:0.0} -> {b.Ms:0.0} | {ca.LeftMedian:0.0} / {ca.LeftP90:0.0} -> {cb.LeftMedian:0.0} / {cb.LeftP90:0.0} | {ca.Effort:0} -> {cb.Effort:0} |", problems);
        }))).Result;
        foreach (var (row, problems) in rows) { Console.WriteLine(row); failures.AddRange(problems); }
        Console.WriteLine();
    }

    private static void ChopPairs(OakGenerator oak, Dictionary<int, Block> types, System.Func<Random, float> size, List<string> failures)
    {
        var rnd = new Random(2);
        var axe = (ItemAxe)RuntimeHelpers.GetUninitializedObject(typeof(ItemAxe));
        var lost = new List<double>(); var stays = new List<double>(); int trunkHit = 0;
        for (int i = 0; i < 60; i++)
        {
            var (ba, w) = World(types);
            oak.GrowTree(ba, new BlockPos(5000, 100, 5000, 0), new TreeGenParams { size = size(rnd), skipForestFloor = true }, new NormalRandom(i + 1));
            var first = new Dictionary<(int x, int y, int z), int>(w.Placed);
            oak.GrowTree(ba, new BlockPos(5010, 100, 5000, 0), new TreeGenParams { size = size(rnd), skipForestFloor = true }, new NormalRandom(i + 501));
            bool Wood(int id) => id == 1 || id >= FirstId;
            var mine = w.Placed.Where(kv => Wood(kv.Value) && first.TryGetValue(kv.Key, out int was) && was == kv.Value).Select(kv => kv.Key).ToHashSet();
            var other = w.Placed.Where(kv => Wood(kv.Value) && !mine.Contains(kv.Key)).Select(kv => kv.Key).ToHashSet();
            var foot = mine.Where(k => w.Placed[k] == 1 && k.y == 102).OrderBy(k => Math.Abs(k.x - 5000) + Math.Abs(k.z - 5000)).First();
            var world = DispatchProxy.Create<IWorldAccessor, ChopWorld>();
            ((ChopWorld)(object)world).Blocks = ba;
            var felled = axe.FindTree(world, new BlockPos(foot.x, foot.y, foot.z, 0), out _, out _).Select(p => (x: p.X, y: p.Y, z: p.Z)).ToHashSet();
            if (other.Any(k => w.Placed[k] == 1 && felled.Contains(k))) trunkHit++;
            lost.Add(100.0 * other.Count(felled.Contains) / other.Count);
            stays.Add(100.0 * mine.Count(k => k.y > 102 && w.Placed[k] >= FirstId && !felled.Contains(k)) / mine.Count);
        }
        lost.Sort(); stays.Sort();
        Console.WriteLine($"Chopping an oak 10 blocks from another ({(oak.HasSlimBranches ? "slim branches" : "SlimBranches off")}): {trunkHit} of 60 neighbours lose trunk logs, {lost[30]:0.0}% (median) / {lost[54]:0.0}% (p90) of the neighbour's wood falls too; {stays[30]:0.0}% / {stays[54]:0.0}% of the oak's own wood stays up as branches.");
        if (oak.HasSlimBranches && trunkHit > 6) failures.Add($"Slim oak: chopping takes trunk logs of the next oak in {trunkHit} of 60 pairs");
    }

    private static (IBlockAccessor, BlockWorld) World(Dictionary<int, Block> types)
    {
        var ba = DispatchProxy.Create<IBlockAccessor, BlockWorld>();
        var w = (BlockWorld)(object)ba;
        w.Types = types;
        return (ba, w);
    }

    private static IEnumerable<(Cuboidf box, int x, int y, int z)> Solid(IBlockAccessor ba, double x1, double y1, double z1, double x2, double y2, double z2)
    {
        for (int x = (int)Math.Floor(x1); x <= (int)Math.Floor(x2); x++)
            for (int y = (int)Math.Floor(y1); y <= (int)Math.Floor(y2); y++)
                for (int z = (int)Math.Floor(z1); z <= (int)Math.Floor(z2); z++)
                {
                    var pos = new BlockPos(x, y, z, 0);
                    var b = ba.GetBlock(pos);
                    if (b.Id == 0 || b.BlockMaterial == EnumBlockMaterial.Leaves && b is not BlockTreeBranch && !b.Code.Path.StartsWith("leavesbranchy")) continue; // plain leaves aren't solid
                    foreach (var c in b.GetCollisionBoxes(ba, pos)) yield return (c, x, y, z);
                }
    }

    /// <summary>Drops a player at most two blocks with the game's own collision code. Null if there is no room for them there.</summary>
    private static double? Land(IBlockAccessor ba, double x, double y, double z)
    {
        double r = PlayerWidth / 2;
        var body = new Cuboidd(x - r, y, z - r, x + r, y + PlayerHeight, z + r);
        var near = Solid(ba, x - r, y - 3, z - r, x + r, y + PlayerHeight, z + r).Select(s => new Cuboidd(s.x + s.box.X1, s.y + s.box.Y1, s.z + s.box.Z1, s.x + s.box.X2, s.y + s.box.Y2, s.z + s.box.Z2)).ToList();
        if (near.Any(c => c.Intersects(body))) return null;
        double fall = -2;
        var dir = EnumPushDirection.None;
        foreach (var c in near) fall = c.pushOutY(body, fall, ref dir);
        return y + fall;
    }

    /// <summary>The highest solid point under a player around height y (within a block of it), or null.</summary>
    private static double? Top(IBlockAccessor ba, double x, double y, double z)
    {
        double r = PlayerWidth / 2 - 0.01;
        double best = double.MinValue;
        foreach (var (c, bx, by, bz) in Solid(ba, x - r, y, z - r, x + r, y + 0.99, z + r))
            if (bx + c.X1 < x + r && bx + c.X2 > x - r && bz + c.Z1 < z + r && bz + c.Z2 > z - r) best = Math.Max(best, by + c.Y2);
        return best == double.MinValue ? null : best;
    }

    /// <summary>Each variant's shape must reach from the middle of its block to the middle of its parent, by the game's own matrices.</summary>
    private static void CheckShapes(string tools, List<string> failures)
    {
        var file = JObject.Parse(File.ReadAllText(Path.Combine(Assets(tools), "blocktypes/treebranch.json")));
        var byType = (JObject)file["shapeByType"];
        var parents = file["variantgroups"].First(g => (string)g["code"] == "parent")["states"].Select(s => (string)s).ToHashSet();
        if (!parents.SetEquals(BlockTreeBranch.Directions.Select(d => d.code))) failures.Add("treebranch.json: directions differ from BlockTreeBranch.Directions");
        int wrong = 0;
        foreach (int size in BlockTreeBranch.Sizes)
            foreach (var dir in BlockTreeBranch.Directions)
            {
                string path = $"treebranch-oak-{size}-{dir.code}";
                var use = byType.Properties().First(p => WildcardUtil.Match(p.Name, path)).Value;
                string name = ((string)use["base"]).Split(':')[1].Replace("{size}", size.ToString());
                var shape = JsonConvert.DeserializeObject<Shape>(File.ReadAllText(Path.Combine(Assets(tools), "shapes", name + ".json")));
                double yaw = ((double?)use["rotateY"] ?? 0) * Math.PI / 180;
                var last = shape.Elements[^1];
                var m = last.GetLocalTransformMatrix(0);
                // The middle of the end face, less the bit that reaches into the next piece.
                double over = size * 0.21;
                var v = new[] { (float)((last.To[0] - last.From[0] - over) / 16), (float)((last.To[1] - last.From[1]) / 32), (float)((last.To[2] - last.From[2]) / 32), 1f };
                double Row(int r) => m[r] * v[0] + m[4 + r] * v[1] + m[8 + r] * v[2] + m[12 + r] - 0.5;
                double x = Row(0), y = Row(1), z = Row(2);
                (x, z) = (x * Math.Cos(yaw) + z * Math.Sin(yaw), -x * Math.Sin(yaw) + z * Math.Cos(yaw)); // the block's rotateY
                if (Math.Abs(x - dir.x) + Math.Abs(y - dir.y) + Math.Abs(z - dir.z) > 0.01) { wrong++; if (wrong < 4) failures.Add($"{path}: the shape ends at ({x:0.00}, {y:0.00}, {z:0.00})"); }
            }
        if (wrong == 0) Console.WriteLine($"Slim branches: all {BlockTreeBranch.Sizes.Length * BlockTreeBranch.Directions.Length} shapes reach the middle of the block they grow from.");
    }
}
