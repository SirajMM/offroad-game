using Offroad.Core;

/// <summary>The grounds of the game for the tests, from its asset.</summary>
internal static class On
{
    public static readonly GroundList List = UnityAsset.Read<GroundList>("Content/Grounds", "list");

    public static readonly Surface Asphalt = List.Get("asphalt"), WetAsphalt = List.Get("wet-asphalt"), Gravel = List.Get("gravel"), Earth = List.Get("earth"), WetEarth = List.Get("wet-earth"), Grass = List.Get("grass"),
        Rock = List.Get("rock"), Sand = List.Get("sand"), Mud = List.Get("mud"), DeepMud = List.Get("deep-mud"), Snow = List.Get("snow"), Ice = List.Get("ice");
}
