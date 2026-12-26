using System.Collections.Generic;

namespace RealisticTreeHeights;

/// <summary>
/// Stored as ModConfig/realistictreeheights.json. Delete the file to get fresh defaults.
/// </summary>
public class TreeHeightConfig
{
    /// <summary>
    /// Which version of the defaults this file was last updated to. Kept by the mod; no need to change it. Files
    /// from before 0.6.0 don't have it and read as 0.
    /// </summary>
    public int ConfigVersion = 0;

    /// <summary>Turn the whole mod off without uninstalling it.</summary>
    public bool Enabled = true;

    /// <summary>Applied on top of every factor. 1.0 = real height, 0.5 = half of real height.</summary>
    public float GlobalMultiplier = 1.0f;

    /// <summary>Height factor for tree generators with no entry in Generators (trees added by other mods).</summary>
    public float UnknownGeneratorFactor = 2.5f;

    /// <summary>
    /// Unknown generators with a sizeMultiplier below this are treated as shrubs and left alone.
    /// Set to 0 to scale every unknown generator.
    /// </summary>
    public float UnknownMinSizeMultiplier = 0.5f;

    /// <summary>
    /// If another mod already changed a vanilla tree's sizeMultiplier or trunk widthloss,
    /// adjust the factor so the result still lands near real height instead of stacking.
    /// </summary>
    public bool CompensateForOtherTreeMods = true;

    /// <summary>Write one line per scaled generator to server-main.log.</summary>
    public bool LogChanges = true;

    /// <summary>
    /// Height factor per generator, relative to vanilla. Key is the generator code, such as
    /// "game:englishoak" or "somemod:mytree"; a key without a domain means "game:".
    /// The built-in default gives real height, and half of it gives half of real height. A vanilla generator
    /// missing here falls back to the default.
    /// </summary>
    public Dictionary<string, float> Generators = new(Defaults.Factors);

    /// <summary>
    /// Make trunks and crowns closer to real widths too: big trees get trunks wider than 1 block,
    /// and crowns that are too narrow for their real species get longer branches. Set to false to
    /// keep vanilla widths and change heights only.
    /// </summary>
    public bool RealisticWidths = true;

    /// <summary>
    /// Change the branching of trees whose vanilla shape looks wrong at real size, so they grow in the
    /// real species' form. Currently the willow (a short trunk under a broad, domed weeping crown instead
    /// of a tall pole with a flat umbrella on top) and the English oak (a short trunk that splits into heavy,
    /// twisting limbs under a broad, spreading crown instead of a narrow column). Set to false to keep
    /// vanilla shapes.
    /// </summary>
    public bool RealisticShapes = true;

    /// <summary>
    /// Give trees real branches: slim pieces of wood that thin out towards the tips and that players can stand on, in
    /// place of logs and solid leaf blocks. The English oak's trunk then also keeps its full width up into the crown.
    /// Set to false for limbs of logs and leaves, as before 0.9.0. Only affects trees grown from then on.
    /// </summary>
    public bool SlimBranches = true;

    /// <summary>
    /// Crown width factor per generator: every branch's widthLoss is divided by it, so branches grow
    /// that many times longer. The built-in default gives a real crown width. Leaves per tree grow faster than the
    /// factor (about its square), so large values cost worldgen time.
    /// </summary>
    public Dictionary<string, float> CrownFactors = new(Defaults.CrownFactors);

    /// <summary>
    /// Real trunk diameter in metres, at breast height, of a typical tree of each generator. Trees with
    /// an entry get extra trunk columns: 2x2 from 1.6 m, a round 4-wide trunk from 2.8 m, a full 4x4
    /// from 3.8 m and a round 6-wide base from 4.8 m. Larger trees of a generator get a wider base,
    /// smaller ones stay 1 block, and the extra columns end lower than the main trunk, so the trunk
    /// narrows with height. 0 or no entry keeps the generator's own trunk.
    /// </summary>
    public Dictionary<string, float> TrunkDiameters = new(Defaults.TrunkDiameters);

    /// <summary>
    /// How common the species this mod adds are in newly generated forest, compared with the default.
    /// 1.0: as designed, 2.0: twice as likely to be picked, 0: never. They grow only where the climate suits
    /// them; <c>/wgen tree</c> grows them anywhere.
    /// </summary>
    public Dictionary<string, float> AddedTrees = new()
    {
        ["game:sugi"] = 1f,
        ["game:hinoki"] = 1f,
        ["game:momifir"] = 1f,
        ["game:giantsequoia"] = 1f,
        ["game:redmangrove"] = 1f,
        ["game:blackmangrove"] = 1f,
    };

    /// <summary>
    /// Space out trees in newly generated forest by crown size, as in old-growth forest. A tree is left out
    /// when its trunk would stand closer to another tree than CrownSpacing x (0.5 to 1, random per tree)
    /// x the smaller tree's crown width. Big trees keep apart, small ones can stand at a big tree's edge,
    /// and crowns overlap irregularly. Higher spaces trees more; 0 turns it off (trees placed as the game
    /// does). Only affects new chunks.
    /// </summary>
    public float CrownSpacing = 0.55f;
}
