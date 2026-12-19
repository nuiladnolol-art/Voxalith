using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

internal static partial class SmokeTest {
    private static void TestMaterialDawn() {
        Check(GameData.Items.Count == ItemModels.Count && GameData.Items.Keys.All(id => ItemModels.Contains(id)),
              "есть объёмный меш каждого зарегистрированного предмета");
        Check(GameData.Items.Keys.Where(id => GameData.IsAxe(id) || GameData.IsHoe(id) || GameData.IsShovel(id)
              || GameData.IsPickaxe(id) || GameData.IsSword(id) || id is 6 or 9 or 72 or 81 or 92 or 93 or 94)
              .All(id => ItemModels.HasGrip(id)), "у вёдер и инструментов есть валидные точки хвата из Blender");
        Check(GameData.Items.Keys.All(id => ItemModels.Icon(id).Count(pixel => pixel.A == 255) >= 8),
              "все проекции предметов имеют видимый силуэт");
        Check(!ItemModels.Contains(0) && !ItemModels.Contains(ushort.MaxValue),
              "пустые и неизвестные сетевые ID не подменяются блоками");
        static bool Finite(Vector3 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z);
        foreach (var kind in Enum.GetValues<CropModels.Decor>().Skip(1)) {
            var normal = CropModels.Get(kind, 0, 0, false);
            var fast = CropModels.Get(kind, 0, 0, true);
            bool valid = fast.Length >= 6 && fast.Length <= normal.Length && normal.Length < 256;
            var low = Vector3.One;
            var high = Vector3.Zero;
            foreach (var f in normal) {
                valid &= Finite(f.Normal) && f.Normal.LengthSquared() > .99f;
                foreach (var pt in new[] { f.A, f.B, f.C, f.D }) {
                    valid &= Finite(pt);
                    low = Vector3.Min(low, pt);
                    high = Vector3.Max(high, pt);
                }
            }
            var bounds = high - low;
            Check(valid && bounds.X > .03f && bounds.Y > .03f && bounds.Z > .03f,
                  $"{kind}: неплоский декор и рабочая экономичная геометрия");
        }
        foreach (byte f in new byte[]{0,1,2,3,4}) {
            var (root,tip)=PlacedTorch.Axis(f);
            bool attached=f switch { 0=>root.Y<.01f, 1=>root.X>.97f, 2=>root.X<.03f, 3=>root.Z>.97f, _=>root.Z<.03f };
            var mesh=PlacedTorch.Faces(f);
            Check(attached && tip.Y>root.Y+.4f && mesh.Length==36 &&
                  mesh.All(q => float.IsFinite(q.Normal.LengthSquared()) && q.Normal.LengthSquared()>.99f) &&
                  mesh.Count(q => q.Detail)==6 && GameData.BTorch.LightLevel==14,
                  $"крепление факела {f}: тонкое тело, горящий фитиль и сохранённый свет");
        }
        var archer = new Player();
        archer.BowCharge = .8f;
        archer.UpdateBowReleasePose(0f,.016f,true);
        bool bowPose = archer.BowReleasePose == 0f;
        archer.BowCharge = 0f;
        archer.UpdateBowReleasePose(.8f,.016f,true);
        bowPose &= archer.BowReleasePose == 1f && archer.BowLastDraw == .8f;
        archer.UpdateBowReleasePose(0f,.04f,true);
        bowPose &= archer.BowReleasePose is > 0f and < 1f;
        archer.UpdateBowReleasePose(0f,.2f,true);
        bowPose &= archer.BowReleasePose == 0f;
        Check(bowPose, "кисть после отпускания тетивы возвращается плавно, не меняя заряд лука");
        TestBowPoseAndLoad();
        TestViewmodelGestures();
        NativeMediaChecks();
    }

    private static void TestViewmodelGestures() {
        var track = new ViewmodelMotion.Hand();
        track.Step(0f,GameData.BowItem);
        track.Step(.03f,GameData.LavaBucketItem);
        bool held = track.Visual(GameData.LavaBucketItem)?.Id == GameData.BowItem.Id && track.Depth < 1;
        for (int i=0;i<2;i++) track.Step(.03f,GameData.IronSwordItem);
        held &= track.Visual(GameData.IronSwordItem)?.Id == GameData.BowItem.Id && track.Depth < 1f;
        track.Step(.03f,GameData.IronSwordItem);
        bool hiddenBeforeSwitch = track.Visual(GameData.IronSwordItem)?.Id == GameData.IronSwordItem.Id && track.Depth >= 1;
        for (int i=0;i<7;i++) track.Step(.03f,GameData.IronSwordItem);
        Check(held && hiddenBeforeSwitch && track.Depth == 0f,
              "быстрая смена слота не показывает промежуточный предмет, модель меняется внизу экрана");

        var s=GameSession.NewGame(4105,true);
        var p=s.Player;
        p.Inventory.Clear();
        p.Inventory.TryInsert(GameData.NewItem(GameData.IronSwordItem),1);
        p.SelectedSlot=0;
        p.OffhandItem=GameData.LavaBucketItem;
        var idle=PlayerInput.Idle with { HotbarSlot=-1 };
        p.Update(.04f,idle,s.World,s);
        p.Update(.04f,idle with { AttackPressed=true },s.World,s);
        Check(p.Hands.Action==ViewmodelMotion.Gesture.Swing && p.Hands.ForHand(false).Swing>.25f,
              "меч заметно замахивается даже без цели");
        p.Update(.04f,idle with { SwapHands=true },s.World,s);
        Check(p.SelectedItem?.Id==GameData.LavaBucketItem.Id && p.OffhandItem?.Id==GameData.IronSwordItem.Id &&
              p.Hands.Main.Visual(p.SelectedItem)?.Id==GameData.IronSwordItem.Id &&
              p.Hands.Off.Visual(p.OffhandItem)?.Id==GameData.LavaBucketItem.Id,
              "обмен руками меняет инвентарь сразу, а обе старые модели опускаются");
        for(int i=0;i<10;i++)p.Update(.04f,idle,s.World,s);
        Check(p.Hands.Main.Visual(p.SelectedItem)?.Id==GameData.LavaBucketItem.Id && p.Hands.Main.Depth==0f &&
              p.Hands.Off.Visual(p.OffhandItem)?.Id==GameData.IronSwordItem.Id && p.Hands.Off.Depth==0f,
              "после обмена обе руки поднимают ровно свои предметы");

        p.Inventory.Clear();
        p.Inventory.TryInsert(GameData.NewItem(GameData.AppleItem),1);
        p.SelectedSlot=0;
        p.Hunger=8f;
        for(int i=0;i<12;i++)p.Update(.04f,idle,s.World,s);
        for(int i=0;i<10;i++)p.Update(.04f,idle with { UseHeld=true },s.World,s);
        float lift=p.Hands.ForHand(false).Food;
        p.Update(.04f,idle,s.World,s);
        float interrupted=p.Hands.ForHand(false).Food;
        Check(lift>.5f && interrupted>0f && interrupted<lift && p.Inventory.CountOf(GameData.AppleItem)==1,
              "отмена еды опускает руку плавно и не расходует еду");
    }

    private static void TestBowPoseAndLoad() {
        var s = GameSession.NewGame(3401,true);
        var p = s.Player;
        p.Inventory.Clear();
        p.Inventory.TryInsert(GameData.NewItem(GameData.BowItem),1);
        p.SelectedSlot = 0;
        p.OffhandItem = GameData.LavaBucketItem;
        var press = PlayerInput.Idle with { HotbarSlot = -1, UsePressed = true, UseHeld = true };
        var hold = press with { UsePressed = false };
        var lift = PlayerInput.Idle with { HotbarSlot = -1 };
        p.Update(.05f,press,s.World,s);
        for (int i=0;i<8;i++) p.Update(.05f,hold,s.World,s);
        p.Update(.05f,lift,s.World,s);
        Check(!p.HasBowAmmo && p.BowCharge == 0 && p.BowReleasePose == 0 && s.World.Arrows.Count == 0,
              "без стрел лук не заряжается, не выстреливает и не показывает отпускание");
        p.Inventory.TryInsert(GameData.NewItem(GameData.ArrowItem),1);
        p.Update(.05f,press,s.World,s);
        for (int i=0;i<8;i++) p.Update(.05f,hold,s.World,s);
        Check(p.HasBowAmmo && p.BowCharge > .4f && p.OffhandItem?.Id == GameData.LavaBucketItem.Id,
              "заряд при занятой второй руке не удаляет и не заменяет предмет");
        p.Update(.016f,lift,s.World,s);
        Check(!p.HasBowAmmo && p.BowReleasePose == 1f && s.World.Arrows.Count == 1 &&
              Vector3.Dot(Vector3.Normalize(s.World.Arrows[0].Velocity),p.Forward) > .9999f,
              "спуск расходует одну стрелу, снаряд направлен по взгляду");
        p.OffhandItem = GameData.ArrowItem;
        p.Update(.05f,press,s.World,s);
        for (int i=0;i<8;i++) p.Update(.05f,hold,s.World,s);
        p.Update(.016f,lift,s.World,s);
        Check(p.OffhandItem == null && s.World.Arrows.Count == 2,
              "стрела из второй руки расходуется без дубликата");

        bool axesOK = true, aimOK = true;
        foreach (var v in new[] { Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY,-Vector3.UnitZ,new Vector3(4,-.9f,2) }) {
            var forward = Vector3.TransformNormal(Vector3.UnitY,ItemModels.ArrowBasis(v));
            axesOK &= Vector3.Dot(Vector3.Normalize(v),forward) > .9999f;
        }
        foreach (bool left in new[]{ false,true }) {
            Vector2 source = new(left ? 120f : 1100f,580f), goal = new(640f,360f);
            var direction = ItemModels.BowAimDirection(source,goal,left);
            var screen = Vector2.Normalize(new Vector2(direction.X,-direction.Y));
            aimOK &= direction.Z < 0f && Vector2.Dot(screen,Vector2.Normalize(goal-source)) > .9999f;
        }
        Check(axesOK && aimOK, "ось меша совпадает со скоростью стрелы; лук в обеих руках направлен к прицелу");
    }

    // Decoding needs the native library but not a window or a sound device.
    private static void NativeMediaChecks() {
        var phases = SkyTextures.CreateMoons();
        try {
            var areas = new int[SkyTextures.PhaseCount];
            for (int x = 0; x < phases.Width; x++)
            for (int y = 0; y < phases.Height; y++)
                if (Raylib.GetImageColor(phases, x, y).A > 0) areas[x / SkyTextures.PhasePx]++;
            Check(areas[0] == 0 && areas[4] > 2700 && areas[1] > 0 &&
                areas[1] < areas[2] && areas[2] < areas[3] && areas[3] < areas[4] &&
                areas[4] > areas[5] && areas[5] > areas[6] && areas[6] > areas[7] && areas[7] > 0,
                "восемь фаз в собственных ячейках: светлый диск растёт и убывает");
        } finally { Raylib.UnloadImage(phases); }

        var fallbackGlyphs = PixelFont.CreateAtlasImage();
        try {
            // Lowercase ё is the last packed character; it used to be outside the texture.
            Check(fallbackGlyphs.Height >= 88 &&
                  Raylib.GetImageColor(fallbackGlyphs, 2, 80).A == 255 &&
                  Raylib.GetImageColor(fallbackGlyphs, 5, 80).A == 255,
                  "резервный шрифт: ё помещается в атлас и сохраняет обе точки");
        } finally { Raylib.UnloadImage(fallbackGlyphs); }

        var atlas = TextureAtlas.GenerateProceduralImage();
        try {
            var errors = new List<string>();
            foreach (var (tile, name) in TextureAtlas.TileFiles) {
                string path = Path.Combine(TextureAtlas.TextureDirectory, name);
                if (!File.Exists(path)) { errors.Add(name); continue; }
                var img = Raylib.LoadImage(path);
                try {
                    bool ok = img.Width == TextureAtlas.TilePx && img.Height == TextureAtlas.TilePx;
                    int visible = 0;
                    for (int y = 0; ok && y < img.Height; y++)
                    for (int x = 0; ok && x < img.Width; x++) {
                        var color = Raylib.GetImageColor(img, x, y);
                        if (color.A > 0) visible++;
                        ok &= color.Equals(Raylib.GetImageColor(atlas, x + tile % TextureAtlas.Cols * img.Width,
                                                                  y + tile / TextureAtlas.Cols * img.Height));
                    }
                    if (!ok || visible == 0) errors.Add(name);
                } finally { Raylib.UnloadImage(img); }
            }
            Check(errors.Count == 0, $"{TextureAtlas.TileFiles.Count} PNG и процедурные тайлы совпадают. Отличия: {string.Join(", ", errors)}");
        } finally { Raylib.UnloadImage(atlas); }

        static bool Decode(string category, string file) {
            string? path = AssetLocator.FindAssetFile(Path.Combine(category, file));
            if (path == null) return false;
            var wave = Raylib.LoadWave(path);
            if (!Raylib.IsWaveValid(wave)) return false;
            try {
                return category == "sounds"
                    ? wave.SampleRate == 32000 && wave.SampleSize == 16 && wave.Channels == 1 && wave.SampleCount > 2000
                    : wave.SampleRate == 44100 && wave.Channels == 2 && wave.SampleCount >= wave.SampleRate * 60;
            } finally { Raylib.UnloadWave(wave); }
        }
        var files = Enum.GetValues<SoundSystem.Cue>().Select(SoundSystem.FileName).ToHashSet(StringComparer.Ordinal);
        var manifest = AssetLocator.FindAssetFile(Path.Combine("sounds", "SOURCES.tsv"));
        var rows = manifest == null ? [] : File.ReadLines(manifest).Skip(1).Select(row => row.Split('\t')).ToArray();
        Check(files.Count == rows.Length && rows.All(r => r.Length == 11 && r[1].StartsWith("https://freesound.org/people/", StringComparison.Ordinal)
            && r[2].Length > 0 && r[3] == "https://creativecommons.org/publicdomain/zero/1.0/" && r[5].Length == 64)
            && files.SetEquals(rows.Select(r => r[0])), "у каждого звукового события есть запись происхождения и CC0");
        Check(files.Count == 32 && files.All(f => Decode("sounds", f)), "декодированы все 32 эффекта WAV");
        Check(SoundSystem.Tracks.Length == 3 && SoundSystem.Tracks.Append(SoundSystem.Record).All(f => Decode("music", f)),
              "три музыкальные темы и пластинка Ogg Vorbis декодируются без аудиоустройства");
    }
}
