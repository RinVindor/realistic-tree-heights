using System.Threading;
using Vintagestory.API.MathTools;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Stands in for a tree's main trunk (trunks[0]) when the mod adds trunk columns. It places exactly
/// the same blocks, and remembers, per worldgen thread, how the current tree's main trunk grew: its
/// first width and how many steps it placed logs. The engine grows the main trunk before the other
/// trunks of the same tree, so the columns can read this to stay 2x2 up into the crown without
/// ever rising above the main trunk's logs.
/// </summary>
public class MainTrunk : TreeGenTrunk
{
    internal sealed class Growth
    {
        /// <summary>Width the main trunk passed on its first step of the current tree.</summary>
        public float FirstWidth = float.NaN;
        /// <summary>Last width seen. Widths only fall within one trunk, so a larger one means a new tree.</summary>
        public float LastWidth = float.MaxValue;
        public int Steps;
        /// <summary>Steps (blocks up, for a straight trunk) on which the main trunk placed a log.</summary>
        public int LogSteps;
    }

    private readonly ThreadLocal<Growth> growth = new(() => new Growth());

    internal Growth Current => growth.Value;

    public MainTrunk(TreeGenTrunk main)
    {
        InheritFrom(main, System.Array.Empty<string>());
    }

    public override int getBlockId(IRandom rand, float width, TreeGenBlocks blocks, TreeGen gen, int treeSubType)
    {
        var g = growth.Value;
        if (width >= g.LastWidth)
        {
            g.FirstWidth = width;
            g.Steps = 0;
            g.LogSteps = 0;
        }
        g.LastWidth = width;
        g.Steps++;
        // Same rule as TreeGenBranch.getBlockId: logs from width 0.3 up, unless noLogs.
        if (width >= 0.3f && !NoLogs) g.LogSteps = g.Steps;
        return base.getBlockId(rand, width, blocks, gen, treeSubType);
    }
}
