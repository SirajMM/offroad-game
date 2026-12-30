using Offroad.Core;

namespace Offroad
{
    /// <summary>Grip that depends on load, by a line in the settings of development builds (A8): the same for the tyres of truck and trailer. docs/plans/tyres.md.</summary>
    public static class GripByLoad
    {
        public static void Choose(TyreConfig tyre)
        {
            bool on = NewInterface.CanChange && Options.Is(Option.LoadGrip);
            tyre.LoadLoss = on ? TyreModel.PublishedLoss : 0f;
            tyre.ReferenceLoad = on ? TyreModel.ComparedLoad : 0f;
        }
    }
}
