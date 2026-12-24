using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RealisticTreeHeights;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods.NoObf;

/// <summary>
/// Grows mangroves in a small sea with a sloping sand bottom (water 0 to 6 blocks deep) and checks that the tree
/// keeps its height above the surface, that no leaves hang in the water, that every root stands on the ground
/// and that the ground around it turned to mud. ENGINECHECK_DUMP=folder writes the trees' blocks as CSV, for drawing them.
/// </summary>
public static class MangroveCheck
{
    public static void Run(string vs, System.Func<NewTrees.Species, AddedTreeGenerator> create, List<string> failures)
    {
        string dump = Environment.GetEnvironmentVariable("ENGINECHECK_DUMP");
        Console.WriteLine("Mangroves in water 0 to 3 blocks deep over a sloping sand bottom: median height above the surface, 100 trees each.");
        Console.WriteLine();
        Console.WriteLine("| Species | On land | 1 deep | 2 deep | 3 deep | Mud blocks |");
        Console.WriteLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var sp in NewTrees.All.Where(s => s.Form is MangroveForm))
        {
            var gen = create(sp);
            var medians = new List<int>(); var mud = new List<int>();
            for (int depth = 0; depth <= 3; depth++)
            {
                var heights = new List<int>();
                for (int i = 0; i < 100; i++)
                {
                    var ba = DispatchProxy.Create<IBlockAccessor, SeaWorld>();
                    var w = (SeaWorld)(object)ba;
                    // The bottom drops one block every three along x, starting from the tree's own depth.
                    w.Bottom = (x, z) => SeaWorld.Surface - Math.Clamp(depth + (int)Math.Floor((x - 5000) / 3.0), depth == 0 ? 0 : -1, 6);
                    float size = sp.Climate.MinSize + (sp.Climate.MaxSize - sp.Climate.MinSize) * i / 99f;
                    gen.GrowTree(ba, new BlockPos(5000, w.Bottom(5000, 5000), 5000, 0), new TreeGenParams { size = size, skipForestFloor = true }, new NormalRandom(i + 1));
                    heights.Add(w.Placed.Keys.Max(k => k.y) - SeaWorld.Surface);
                    mud.Add(w.Placed.Values.Count(v => v == SeaWorld.Mud));
                    var logs = w.Placed.Where(kv => kv.Value == 1).Select(kv => kv.Key).ToHashSet();
                    if (w.Placed.Any(kv => kv.Value == 2 && kv.Key.y <= SeaWorld.Surface)) failures.Add($"{sp.Code}: leaves under water, {depth} deep, tree {i}");
                    // Only logs at the tree's base or lower are root ends; higher ones are part of an arch.
                    foreach (var k in logs)
                        if (k.y <= SeaWorld.Surface - depth && !logs.Contains((k.x, k.y - 1, k.z)) && k.y - 1 > w.Bottom(k.x, k.z) + 1)
                            { failures.Add($"{sp.Code}: a root hangs above the bottom, {depth} deep, tree {i}"); break; }
                    if (dump != null && i % 11 == 0)
                        File.WriteAllLines(Path.Combine(dump, $"{sp.Code.Substring(5)}-{depth}-{i}.csv"), w.Placed.Select(kv => $"{kv.Key.x - 5000},{kv.Key.y - SeaWorld.Surface},{kv.Key.z - 5000},{kv.Value}"));
                }
                heights.Sort();
                medians.Add(heights[50]);
            }
            mud.Sort();
            Console.WriteLine($"| {sp.Code.Substring(5)} | {string.Join(" | ", medians)} | {mud[mud.Count / 2]} |");
            if (medians.Any(m => Math.Abs(m - sp.Form.TypicalHeight) > 0.15 * sp.Form.TypicalHeight)) failures.Add($"{sp.Code}: median height above water {string.Join("/", medians)}, meant to be about {sp.Form.TypicalHeight}");
            if (mud[mud.Count / 2] == 0) failures.Add($"{sp.Code}: the ground doesn't turn to mud");
        }
        Console.WriteLine();
    }
}

/// <summary>Sand up to Bottom(x, z), salt water from there to Surface, air above.</summary>
public class SeaWorld : DispatchProxy
{
    public const int Surface = 100, Mud = 6;
    private const int Sand = 4, Water = 5;
    public System.Func<int, int, int> Bottom;
    public readonly Dictionary<(int x, int y, int z), int> Placed = new();

    private static readonly Dictionary<int, Block> types = new Block[]
    {
        new() { BlockId = 0, Code = new AssetLocation("air"), Replaceable = 9999, BlockMaterial = EnumBlockMaterial.Air },
        new() { BlockId = 1, Code = new AssetLocation("log"), Replaceable = 500, BlockMaterial = EnumBlockMaterial.Wood },
        new() { BlockId = 2, Code = new AssetLocation("leaves"), Replaceable = 700, BlockMaterial = EnumBlockMaterial.Leaves },
        new() { BlockId = Sand, Code = new AssetLocation("sand"), Replaceable = 400, BlockMaterial = EnumBlockMaterial.Sand },
        new() { BlockId = Water, Code = new AssetLocation("saltwater"), LiquidCode = "saltwater", Replaceable = 9500, BlockMaterial = EnumBlockMaterial.Water, MatterState = EnumMatterState.Liquid },
        new() { BlockId = Mud, Code = new AssetLocation("muddygravel"), Replaceable = 400, BlockMaterial = EnumBlockMaterial.Soil },
    }.ToDictionary(b => b.BlockId);

    private int Solid(BlockPos p) => Placed.TryGetValue((p.X, p.Y, p.Z), out int id) ? id : p.Y <= Bottom(p.X, p.Z) ? Sand : 0;
    private int Fluid(BlockPos p) => p.Y <= Surface && p.Y > Bottom(p.X, p.Z) ? Water : 0;

    protected override object Invoke(MethodInfo m, object[] a)
    {
        switch (m.Name)
        {
            case "get_MapSizeX": case "get_MapSizeZ": return 10000;
            case "get_MapSizeY": return 256;
            case "GetBlockId":
            case "GetBlock":
                if (a[0] is AssetLocation code) return types.Values.FirstOrDefault(b => b.Code.Path == code.Path);
                if (a[0] is int id) return types[id];
                var p = (BlockPos)a[0];
                int layer = a.Length > 1 ? (int)a[1] : BlockLayersAccess.Default;
                int found = layer == BlockLayersAccess.Fluid ? Fluid(p) : layer == BlockLayersAccess.Solid || Solid(p) != 0 ? Solid(p) : Fluid(p);
                return m.Name == "GetBlockId" ? found : types[found];
            case "SetBlock":
                if (a[1] is BlockPos s) Placed[(s.X, s.Y, s.Z)] = (int)a[0];
                return null;
        }
        return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
    }
}
