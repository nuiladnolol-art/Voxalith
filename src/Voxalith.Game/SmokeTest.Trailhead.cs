using System.IO.Compression;
using System.Numerics;
using Raylib_cs;
using Voxalith.Core;
using Voxalith.Core.World;
using Voxalith.Core.Inventory;

namespace Voxalith.Game;

internal static partial class SmokeTest {
    private static void TestTrailhead() {
        using var s = NewSession(12345);
        using var screen = new AtlasScreen();
        var layout = new AtlasLayout(1280, 720);
        var atlas = s.Atlas;
        var sheet = atlas.Sheet(Dimension.Terra);
        var spawn = s.World.SpawnBlock;
        void Survey() { for (int i = 0; i < 25; ++i) s.Tick(Dt, PlayerInput.Idle); }
        void Act(AtlasInput i) => screen.Handle(s, layout, i);
        static Vector2 Middle(Rectangle r) => new(r.X + r.Width/2, r.Y + r.Height/2);

        s.Player.Inventory.InsertAt(5, new ItemEntry(GameData.NewItem(GameData.WaterBucketItem), 1));
        s.Player.OffhandEntry = new ItemEntry(GameData.NewItem(GameData.IronPickaxeItem), 1);
        s.Player.SelectedSlot = 5;
        s.Tick(Dt, new PlayerInput { OpenAtlas = true, HotbarSlot = -1 });
        screen.Open(s);
        int chunks = s.World.Chunks.Count;
        var time = s.DayNight.TimeOfDay;
        Survey();
        Check(s.Ui == UiState.Atlas && time == s.DayNight.TimeOfDay && chunks == s.World.Chunks.Count,
              "атлас останавливает одиночную игру и не генерирует чанки");
        Check(sheet.Marks[0]?.Block == spawn && atlas.Read(s.Dimension, spawn.X, spawn.Z) != 0 &&
              atlas.Read(s.Dimension, spawn.X + TrailAtlas.Radius + 1, spawn.Z) == 0,
              "открывается только местность рядом с игроком, спавн верен и при X,Z < 0");
        var pos = new Vec3i(spawn.X + 3, 101, spawn.Z + 2);
        s.World.PlacePlacedBlock(pos, GameData.BPlanks);
        Survey();
        ushort cell = atlas.Read(s.Dimension, pos.X, pos.Z);
        Check(TrailAtlas.Surface(cell) == Land.Timber && TrailAtlas.Height(cell) == 101,
              "видна постройка игрока, а не предсказание генератора");
        s.World.RemoveBlock(pos);
        Survey();
        Check(atlas.Read(s.Dimension, pos.X, pos.Z) != cell, "снос постройки обновляет карту без перемещения");
        int revision = atlas.Revision;
        Survey();
        Check(atlas.Revision == revision, "на неподвижном рельефе не обновляется текстура");
        var pixels = new Color[160 * 160];
        AtlasRaster.Paint(atlas, s.Dimension, spawn.X-80, spawn.Z-80, 160, 160, 1, pixels);
        Check(pixels[0].A == 0 && pixels[80 * 160 + 80].A == 255, "растр отличает туман исследования от известного блока");

        var mouse = layout.Middle + new Vector2(45, -37);
        var before = screen.ToWorld(mouse, layout);
        Act(new(mouse, Wheel: 1));
        Check(Vector2.Distance(screen.ToWorld(mouse, layout), before) < .001f, "масштабирование закрепляет блок под мышью");
        Act(new(mouse, Click: true, Held: true));
        Act(new(mouse + new Vector2(60, 0), Held: true));
        Check(Vector2.Distance(screen.Project(before, layout), mouse + new Vector2(60, 0)) < .01f, "перетаскивание следует за курсором");
        Act(new(mouse, Center: true));
        Act(new(layout.Middle + new Vector2(408, 0), Pin: true));
        Check(!screen.Editing && sheet.Target == null && s.World.Chunks.Count == chunks,
              "нельзя поставить метку за границей разведки или догрузить мир панорамированием");
        Act(new(layout.Middle, Pin: true));
        Act(new(default, Text: "Дом M 1", Toggle: true, Center: true));
        Act(new(default, Accept: true));
        var pin = sheet.Target;
        Check(s.Ui == UiState.Atlas && pin?.Name == "Дом M 1" && pin.Value.Block.X == spawn.X &&
              pin.Value.Block.Z == spawn.Z, "ПКМ и ввод имени: M, пробел и кириллица не закрывают атлас");
        Act(new(Middle(layout.Row(1)), Click: true));
        Check(sheet.Target == null, "повторный выбор гасит стрелку, не удаляя метку");
        Act(new(Middle(layout.Row(1)), Click: true));
        Act(new(Middle(AtlasLayout.Remove(layout.Row(1))), Click: true));
        Act(new(default, Back: true));
        Check(sheet.Target == pin && !screen.Editing && s.Ui == UiState.Atlas, "Esc отменяет удаление, а не закрывает карту");
        Act(new(Middle(AtlasLayout.Remove(layout.Row(1))), Click: true));
        Act(new(Middle(layout.Accept), Click: true));
        Check(sheet.Target == null && sheet.FreePin == TrailSheet.FirstPin, "удаление выключает маршрут и освобождает слот");
        Act(new(Middle(layout.Here), Click: true));
        Act(new(default, Text: "База", Accept: true));
        Check(sheet.Target?.Block == TrailAtlas.BlockAt(s.Player.Position), "метка здесь хранит уровень игрока, а не поверхности");

        var point = layout.Middle + new Vector2(60, 24);
        Act(new(point, Pin: true));
        Act(new(default, Accept: true));
        var created = sheet.Target;
        Act(new(point, Click: true));
        Check(sheet.Target == null, "щелчок по значку выключает маршрут");
        Act(new(point, Click: true));
        Check(created.HasValue && sheet.Target == created, "значок на карте включает тот же маршрут, что список");
        var compact = new AtlasLayout(1060, 580);
        var last = compact.Row(TrailSheet.Slots - 1);
        Check(last.Y + last.Height < compact.Here.Y && compact.Map.Width >= 600 &&
              compact.Map.X + compact.Map.Width < compact.Side.X, "все семь ориентиров помещаются и в компактной раскладке");
        Act(new(default, Toggle: true));
        Check(s.Ui == UiState.Playing, "M возвращает в игру");
        Check(s.Player.SelectedSlot == 5 && s.Player.SelectedItem == GameData.WaterBucketItem &&
              s.Player.OffhandItem == GameData.IronPickaxeItem, "карта не меняет выбранный слот и предметы в руках");
        var east = new Landmark("Мост", new(10, 1, 0));
        var p = new Vector3(.5f, 1, .5f);
        Check(east.Bearing(p, -Vector3.UnitZ) == Vector2.UnitX && east.Bearing(p, Vector3.UnitZ) == -Vector2.UnitX &&
              east.Bearing(p, Vector3.UnitX) == -Vector2.UnitY && east.Bearing(p, -Vector3.UnitX) == Vector2.UnitY,
              "стрелка верна для всех четырёх направлений и обратного вида");
        Check(east.Bearing(new(10.5f, -3, .5f), Vector3.UnitX) == Vector2.Zero, "нет деления на ноль прямо над целью");
        s.Player.Position = new(-.1f, 18.5f, -32.01f);
        s.DiePlayer();
        s.RespawnPlayer();
        Check(sheet.Tracked == TrailSheet.Death && sheet.Target?.Block == new Vec3i(-1, 18, -33),
              "после гибели и возрождения есть маршрут к вещам с верной глубиной");
        atlas.Passage(Dimension.Infernum, new(1, 10, 2));
        var infernum = atlas.Sheet(Dimension.Infernum);
        infernum.Pin(new(1, 15, 2), "Под мостом");
        Check(sheet.Target?.Name == "Место гибели" && infernum.Target?.Name == "Под мостом" &&
              atlas.Read(Dimension.Infernum, spawn.X, spawn.Z) == 0,
              "у измерений раздельные карты и цели");
        TestAtlasTerrain();
        s.Player.Inventory.InsertAt(5, new ItemEntry(GameData.NewItem(GameData.WaterBucketItem), 1));
        s.Player.OffhandEntry = new ItemEntry(GameData.NewItem(GameData.IronPickaxeItem), 1);
        s.Player.SelectedSlot = 5;
        TestAtlasSave(s);
    }

    private static void TestAtlasTerrain() {
        var map = new TrailAtlas();
        using var world = new GameWorld(102);
        var pos = new Vector3(-.2f, 39, -.6f);
        for (int y = 0; y <= 3; ++y) {
            var types = new ushort[Chunk.VoxelCount];
            if (y == 1) {
                types[Chunk.Index(31, 3, 31)] = GameData.BLava.Id;
                types[Chunk.Index(30, 3, 31)] = GameData.BWater.Id;
                for (int i = 1; i <= 3; ++i) types[Chunk.Index(29, i, 31)] = GameData.BWater.Id;
                types[Chunk.Index(28, 3, 31)] = GameData.BDiamondOre.Id;
            }
            if (y == 3) types[Chunk.Index(31, 30, 31)] = GameData.BBedrock.Id;
            world.LoadChunk(new(-1, y, -1), types);
        }
        void Scan() { for (int i = 0; i < 25; ++i) map.Survey(world, pos); }
        Land At(int x) => TrailAtlas.Surface(map.Read(world.Dimension, x, -1));
        Scan();
        Check(At(-1) == Land.Obsidian && At(-2) == Land.Shallows && At(-3) == Land.Water &&
              At(-4) == Land.Rock, "верхний слой и глубина воды различаются, руды не выдаются");
        world.Dimension = Dimension.Infernum;
        Scan();
        Check(At(-1) == Land.Lava && TrailAtlas.Height(map.Read(world.Dimension, -1, -1)) == 35,
              "Инфернум: показан последний посещённый ярус, а не сплошная крыша");
        world.Dimension = Dimension.Astrum;
        Scan();
        Check(At(-5) == Land.Void && At(-33) == Land.Unknown, "пустота Аструма не равна неоткрытому участку");
        var sheet = map.Sheet(Dimension.Abyss);
        for (int i = 0; i < 4; i++) sheet.Pin(new(i,9,-i), $"Метка {i+1}");
        Check(!sheet.Pin(new(10,8,4), "Лишняя") && sheet.Target?.Name == "Метка 4",
              "пятая метка не перезаписывает первые четыре");
        sheet.Remove(TrailSheet.FirstPin);
        Check(!sheet.Pin(default, "§c") && !sheet.Pin(default, new string('я', 17)) &&
              sheet.Pin(default, new string('ё', 16)), "имена меток ограничены и не допускают управляющих кодов");
    }

    private static void TestAtlasSave(GameSession s) {
        string dir = Directory.CreateTempSubdirectory("vox-atlas-").FullName;
        string path = Path.Combine(dir, "trail.dat");
        var spawn = s.World.SpawnBlock;
        try {
            s.SaveTo(path);
            using var loaded = SaveSystem.Load(path, headless: true);
            var atlas = loaded.Atlas;
            Check(atlas.TileCount > 0 && atlas.TileCount == s.Atlas.TileCount &&
                  atlas.Sheet(Dimension.Terra).Target?.Block == new Vec3i(-1, 18, -33) &&
                  atlas.Sheet(Dimension.Terra).Marks[TrailSheet.FirstPin]?.Name == "База" &&
                  atlas.Sheet(Dimension.Infernum).Target?.Name == "Под мостом" &&
                  atlas.Read(Dimension.Terra, spawn.X, spawn.Z) == s.Atlas.Read(s.Dimension, spawn.X, spawn.Z),
                  "после перезагрузки мира восстановлены рельеф, личные метки и маршруты");
            Check(loaded.Player.SelectedSlot == 5 && loaded.Player.SelectedItem == GameData.WaterBucketItem &&
                  loaded.Player.OffhandItem == GameData.IronPickaxeItem &&
                  ItemModels.HasGrip(loaded.Player.SelectedItem.Id) && ItemModels.HasGrip(loaded.Player.OffhandItem.Id),
                  "после сохранения с картой у обеих рук остались предметы и точки хвата");
            var raw = new MemoryStream();
            using (var gz = new GZipStream(File.OpenRead(path), CompressionMode.Decompress)) gz.CopyTo(raw);
            int start = raw.ToArray().AsSpan().LastIndexOf("ATLS"u8);
            void Fixture(int length) {
                using var gz = new GZipStream(File.Create(path), CompressionLevel.Fastest);
                gz.Write(raw.GetBuffer(), 0, length);
            }
            // v22 и v23: одинаковая структура, разная версия генератора.
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(raw.GetBuffer().AsSpan(4), 22);
            Fixture(start);
            using var legacy = SaveSystem.Load(path, headless: true);
            Check(legacy.World.Generator.Revision == TerrainRevision.Classic && legacy.Atlas.TileCount == 0 &&
                  legacy.World.SpawnBlock == spawn && legacy.Player.Position == s.Player.Position,
                  "v22 без атласа открывается на прежнем месте");
            Fixture(start + 11);
            using var damaged = SaveSystem.Load(path, headless: true);
            Check(damaged.Atlas.TileCount == 0 && damaged.World.SpawnBlock == spawn && damaged.Messages.Count > 0,
                  "повреждённая секция карты не портит мир");
            byte[] original = File.ReadAllBytes(path);
            loaded.Transient = true;
            loaded.SaveTo(path);
            bool shotSafe = File.ReadAllBytes(path).SequenceEqual(original);
            using var client = new GameClient("localhost", 0, "AtlasGuest");
            client.BindSession(legacy);
            legacy.SaveTo(path);
            legacy.BindNetworkSink(null);
            legacy.SaveTo(path);
            Check(shotSafe && original.SequenceEqual(File.ReadAllBytes(path)) && !File.Exists(path + ".bak"),
                  "гостевой мир и тестовый кадр не подменяют локальное сохранение");
        } finally {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            Directory.Delete(dir);
        }
    }
}
