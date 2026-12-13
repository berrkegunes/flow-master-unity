namespace FlowMaster.Core
{
    /// <summary>
    /// Logical energy color shared by spheres, sources, and matching targets.
    /// Kept independent of Unity rendering colors so simulation logic stays pure.
    /// </summary>
    public enum FlowColor
    {
        None = 0,
        Cyan = 1,
        Coral = 2,
        Amber = 3,
        Emerald = 4,
        Violet = 5
    }
}
