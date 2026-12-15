using System;
using System.Threading;
using Vintagestory.API.MathTools;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// An extra trunk column that makes a trunk wider than one block. It copies the main trunk, grows
/// straight up without branches, and stops (instead of turning to leaves) once the trunk width drops
/// below its level's threshold. The engine runs every trunk on the main trunk's width loss, so a
/// column with a higher threshold ends lower down, and a tree that starts below it gets no column.
/// A column of the first level (the 2x2) holds on past its threshold until it is well into the crown,
/// because a 2x2 trunk that narrows to one block below the branches looks wrong in a block world.
/// No column rises above the main trunk's logs.
/// </summary>
public class TrunkColumn : TreeGenTrunk
{
    // Fields TreeGenTrunk.InheritFrom must not copy: it copies every public field by name.
    private static readonly string[] Skip =
    {
        "dx", "dz", "segment", "probability", "angleVert", "angleHori", "angleVertEvolve", "angleHoriEvolve",
        "branchQuantity", "branchQuantityEvolve", "inherit"
    };

    // Private, so InheritFrom (public fields only) never looks for it on the main trunk.
    private readonly float minWidth;

    // The main trunk's record of the current tree, or null if the main trunk couldn't be wrapped.
    private readonly MainTrunk mainTrunk;
    // Keep this column until HoldShare of the way from the first branches to the top of the logs.
    private readonly bool holdIntoCrown;
    private readonly ThreadLocal<Growth> growth = new(() => new Growth());

    private sealed class Growth
    {
        public int Step;
        public float FirstWidth, Loss;
        public bool Known; // FirstWidth matched the main trunk's, so its record is for this tree
    }

    /// <summary>Share of the crown, from the first branches to the top log, that a 2x2 trunk keeps.</summary>
    internal const float HoldShare = 0.5f; // not public: InheritFrom copies every public field, statics too

    public float MinWidth => minWidth;

    public TrunkColumn(TreeGenTrunk main, float dx, float dz, float minWidth) : this(main, null, dx, dz, minWidth, false) { }

    public TrunkColumn(TreeGenTrunk main, MainTrunk record, float dx, float dz, float minWidth, bool holdIntoCrown)
    {
        InheritFrom(main, Skip);
        this.dx = dx;
        this.dz = dz;
        segment = 0; // plain logs: log sections only exist for redwood and only fit a 2x2
        probability = 1f;
        angleVert = NatFloat.createUniform(0f, 0f);
        angleHori = NatFloat.createUniform(0f, 0f);
        angleVertEvolve = EvolvingNatFloat.createIdentical(0f);
        angleHoriEvolve = EvolvingNatFloat.createIdentical(0f);
        branchQuantity = NatFloat.createUniform(0f, 0f);
        branchQuantityEvolve = EvolvingNatFloat.NoValueSet;
        this.minWidth = minWidth;
        mainTrunk = record;
        this.holdIntoCrown = holdIntoCrown;
    }

    public override int getBlockId(IRandom rand, float width, TreeGenBlocks blocks, TreeGen gen, int treeSubType)
    {
        // TreeGen.growBranch stops this column when it gets block id 0.
        if (!Keep(width))
        {
            if (mainTrunk != null) growth.Value.Known = false; // this column is done with the tree
            return 0;
        }
        return base.getBlockId(rand, width, blocks, gen, treeSubType);
    }

    private bool Keep(float width)
    {
        if (mainTrunk == null) return width >= minWidth;
        var main = mainTrunk.Current;
        var g = growth.Value;
        // Every trunk of a tree starts at the same width and loses the same amount per step, and the
        // main trunk grew first, so a first width equal to the main trunk's means a new tree.
        if (Math.Abs(width - main.FirstWidth) < 1e-4f)
        {
            g.Step = 1;
            g.FirstWidth = width;
            g.Loss = 0;
            g.Known = true;
        }
        else
        {
            g.Step++;
            if (g.Step == 2) g.Loss = g.FirstWidth - width;
        }
        if (!g.Known) return width >= minWidth;
        if (g.Step == 1) return g.FirstWidth >= minWidth && main.LogSteps >= 1; // a tree too thin for this level gets none of it
        if (g.Step > main.LogSteps) return false; // never above the main trunk's logs
        if (width >= minWidth) return true;
        if (!holdIntoCrown || g.Loss <= 0) return false;
        // Steps to zero width, where the first branches start, and the top of the main trunk's logs.
        float total = g.FirstWidth / g.Loss + 1;
        float crownStart = Math.Min(main.LogSteps, (branchStart?.avg ?? 0.7f) * total); // branchStart: copied from the main trunk
        return g.Step <= crownStart + HoldShare * (main.LogSteps - crownStart);
    }
}
