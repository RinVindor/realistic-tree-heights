using Vintagestory.API.MathTools;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// An extra trunk column that makes a trunk wider than one block. It copies the main trunk, grows
/// straight up without branches, and stops (instead of turning to leaves) once the trunk width drops
/// below its level's threshold. The engine runs every trunk on the main trunk's width loss, so a
/// column with a higher threshold ends lower down, and a tree that starts below it gets no column.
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

    public float MinWidth => minWidth;

    public TrunkColumn(TreeGenTrunk main, float dx, float dz, float minWidth)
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
    }

    public override int getBlockId(IRandom rand, float width, TreeGenBlocks blocks, TreeGen gen, int treeSubType)
    {
        // TreeGen.growBranch stops this column when it gets block id 0.
        if (width < minWidth) return 0;
        return base.getBlockId(rand, width, blocks, gen, treeSubType);
    }
}
