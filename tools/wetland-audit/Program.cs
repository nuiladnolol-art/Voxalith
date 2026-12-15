using System.Globalization;
using Voxalith.Core.World;
using Voxalith.Game;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Voxalith.Game.Program.RegisterTiles();

// Identical horizontal windows for both generators. Report the denominator, because
// a formerly dry slope can be forest now and an erstwhile beach can be wetland.
var sites = new (int Seed, int X, int Z)[] {
    (12345, -2223, -1106), (357, 1461, -28), (80, -254, 2044), (92, 2587, 10),
    (1, -2182, -580), (215, -143, -2474), (195, 816, 2194)
};
Console.WriteLine("revision,seed,x,z,area,swamp,wet,wet_percent,deep,grass,reeds,trunks,other_water,invalid");
foreach (var (seed, x, z) in sites) {
    foreach (var revision in Enum.GetValues<TerrainRevision>()) {
        var generator = new WorldGenerator(seed, revision);
        int wet = 0, deep = 0, grass = 0, reeds = 0, trunks = 0, swamp = 0, other = 0, invalid = 0;
        const int sea = WorldGenerator.SeaLevel;
        for (int cx = (x >> 5) - 2; cx <= (x >> 5) + 2; cx++)
        for (int cz = (z >> 5) - 2; cz <= (z >> 5) + 2; cz++) {
            Chunk[] column = [new(new(cx, 0, cz)), new(new(cx, 1, cz)), new(new(cx, 2, cz))];
            foreach (var chunk in column) generator.GenerateChunk(chunk);
            for (int i = 0; i < 32; i++)
            for (int j = 0; j < 32; j++) {
                int wx = cx * 32 + i, wz = cz * 32 + j;
                ushort At(int y) => column[y >> 5].Get(i, y & 31, j).TypeId;
                bool water = At(sea) == GameData.BWater.Id;
                if (generator.GetBiome(wx, 42, wz) != BiomeType.Swamp) {
                    if (water) ++other;
                    continue;
                }
                ++swamp;
                int h = generator.SurfaceHeight(wx, wz);
                if (At(h) == GameData.BGrass.Id) ++grass;
                if (At(h + 1) == GameData.BTallGrass.Id) ++reeds;
                if (At(h + 1) == GameData.BLog.Id) ++trunks;
                if (water) {
                    ++wet;
                    if (At(sea - 2) == GameData.BWater.Id) ++deep;
                    if (h >= sea || At(h) == 0 || At(h) == GameData.BWater.Id || At(sea + 1) == GameData.BWater.Id)
                        ++invalid;
                    for (int y = h + 1; y < sea; y++) if (At(y) != GameData.BWater.Id) ++invalid;
                } else if (h < sea) ++invalid;
            }
        }
        string percent = swamp > 0 ? (100.0 * wet / swamp).ToString("F2") : "";
        Console.WriteLine($"{revision},{seed},{x},{z},25600,{swamp},{wet},{percent},{deep},{grass},{reeds},{trunks},{other},{invalid}");
        if (invalid != 0) Environment.ExitCode = 1;
    }
}
