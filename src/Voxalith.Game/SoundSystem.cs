using System;
using System.Collections.Generic;
using System.IO;
using Raylib_cs;

namespace Voxalith.Game;

public enum SoundCategory {
    Master,
    Music,
    Blocks,
    Creatures,
    Weather,
    Player
}

/// <summary>
/// Сэмплер полевых записей с поддержкой категорий громкости
/// и фоновой музыки (Background Music / BGM).
/// </summary>
public static class SoundSystem {
    private static bool _audioReady;

    // The WAV names are stable event identifiers, also used in SOURCES.tsv.
    internal enum Cue {
        StepGrass, StepStone, StepWood, StepSand, StepGravel, StepWater,
        DigGrass, DigStone, DigWood, DigSand, Place, BreakTool,
        Hit, Crit, BowShoot, ArrowHit, Explosion, ShieldBlock,
        CreeperHiss, Eat, Splash, Pop, Chest, DoorOpen,
        DoorClose, DupePolice, Totem, Thunder, Fertilize, Strong,
        Weak, Hurt,
    }
    private static readonly Sound[] Bank = new Sound[Enum.GetValues<Cue>().Length];
    internal static string FileName(Cue cue) {
        string id = cue.ToString();
        return char.ToLowerInvariant(id[0]) + id[1..] + ".wav";
    }
    internal static readonly string[] Tracks = [
        "01_lanterns_on_the_lake.ogg", "02_glasshouse.ogg", "03_wind_at_the_trestle.ogg"
    ];
    internal const string Record = "disc_solar_arcade.ogg";
    private static bool _musicPaused;
    private static bool _discPaused;

    // Фоновая музыка (BGM)
    private static readonly List<string> _musicFiles = new();
    private static Music _currentMusic;
    private static bool _musicLoaded;
    private static bool _musicPlaying;
    private static float _musicPauseTimer = 1.0f; // небольшая пауза перед стартом первого трека
    private static int _currentMusicIndex = -1;
    private static readonly Random _musicRng = new();

    // Музыкальная пластинка (Disc Music)
    private static Music _discMusic;
    private static bool _discLoaded;
    private static bool _discPlaying;

    public static bool IsDiscPlaying => _discLoaded && _discPlaying && Raylib.IsMusicStreamPlaying(_discMusic);

    public static void Initialize() {
        if (_audioReady) return;
        try {
            Raylib.InitAudioDevice();
            if (Raylib.IsAudioDeviceReady()) {
                foreach (var cue in Enum.GetValues<Cue>()) {
                    string filename = FileName(cue);
                    string? path = AssetLocator.FindAssetFile(Path.Combine("sounds", filename));
                    if (path != null) Bank[(int)cue] = Raylib.LoadSound(path);
                    if (!Raylib.IsSoundValid(Bank[(int)cue]))
                        Console.WriteLine($"[Audio] Missing or invalid recording: {filename}");
                }
                _musicFiles.Clear();
                foreach (var title in Tracks) {
                    string? path = AssetLocator.FindAssetFile(Path.Combine("music", title));
                    if (path != null) _musicFiles.Add(path);
                }
                _audioReady = true;
            }
        } catch (Exception e) {
            Console.WriteLine($"[Audio] {e.Message}");
            UnloadAllResources();
            if (Raylib.IsAudioDeviceReady()) Raylib.CloseAudioDevice();
            _audioReady = false;
        }
    }

    public static float GetCategoryVolume(SoundCategory cat) {
        float master = SaveSystem.SoundVolume / 100f;
        if (master <= 0.001f) return 0f;

        float catFactor = cat switch {
            SoundCategory.Master => 1.0f,
            SoundCategory.Music => SaveSystem.MusicVolume / 100f,
            SoundCategory.Blocks => SaveSystem.BlocksVolume / 100f,
            SoundCategory.Creatures => SaveSystem.CreaturesVolume / 100f,
            SoundCategory.Weather => SaveSystem.WeatherVolume / 100f,
            SoundCategory.Player => SaveSystem.PlayerVolume / 100f,
            _ => 1.0f
        };
        return Math.Clamp(master * catFactor, 0f, 1f);
    }

    public static System.Numerics.Vector3 ListenerPosition;
    public static System.Numerics.Vector3 ListenerForward = new(0f, 0f, 1f);
    public static System.Numerics.Vector3 ListenerRight = new(1f, 0f, 0f);

    private static void Play(Sound s, SoundCategory cat = SoundCategory.Player, float pitch = 1.0f) {
        if (!_audioReady || !Raylib.IsSoundValid(s)) return;
        float vol = GetCategoryVolume(cat);
        if (vol <= 0.001f) return;

        Raylib.SetSoundVolume(s, vol);
        Raylib.SetSoundPitch(s, pitch);
        Raylib.SetSoundPan(s, 0.5f);
        Raylib.PlaySound(s);
    }

    /// <summary>
    /// Воспроизведение звука в 3D пространстве с учетом расстояния до слушателя (падающая громкость)
    /// и направления источника (стерео-панорамирование влево/вправо).
    /// </summary>
    public static void Play3D(Sound s, System.Numerics.Vector3 soundPos, SoundCategory cat = SoundCategory.Player, float pitch = 1.0f, float maxDistance = 24f, float baseVol = 1.0f) {
        if (!_audioReady || !Raylib.IsSoundValid(s)) return;

        float dist = System.Numerics.Vector3.Distance(soundPos, ListenerPosition);
        if (dist > maxDistance) return; // Звук за пределами радиуса слышимости — полная тишина

        float distFrac = Math.Clamp(1.0f - (dist / maxDistance), 0f, 1f);
        float falloff = distFrac * distFrac; // Плавное квадратичное затухание

        float categoryVol = GetCategoryVolume(cat);
        float finalVol = categoryVol * baseVol * falloff;
        if (finalVol <= 0.002f) return;

        // Расчет панорамирования стерео (0.0 = слева, 0.5 = центр, 1.0 = справа)
        float pan = 0.5f;
        if (dist > 0.3f) {
            var soundDir = System.Numerics.Vector3.Normalize(soundPos - ListenerPosition);
            float rightDot = System.Numerics.Vector3.Dot(ListenerRight, soundDir);
            pan = Math.Clamp(0.5f + rightDot * 0.42f, 0.08f, 0.92f);
        }

        Raylib.SetSoundVolume(s, finalVol);
        Raylib.SetSoundPitch(s, pitch);
        Raylib.SetSoundPan(s, pan);
        Raylib.PlaySound(s);
    }

    public static void PlayStep(ushort blockId = 0) => PlayStepAt(ListenerPosition, blockId);
    public static void PlayStepAt(System.Numerics.Vector3 pos, ushort blockId = 0) {
        float p = 0.9f + (float)Random.Shared.NextDouble() * 0.2f;
        Sound snd = (blockId == GameData.BStone.Id || blockId == GameData.BCobblestone.Id || blockId == GameData.BObsidian.Id ||
            blockId == GameData.BCoalOre.Id || blockId == GameData.BIronOre.Id || blockId == GameData.BGoldOre.Id ||
            blockId == GameData.BDiamondOre.Id || blockId == GameData.BMossyCobblestone.Id ||
            blockId == GameData.BNetherrack.Id || blockId == GameData.BNetherBrick.Id || blockId == GameData.BNetherQuartzOre.Id ||
            blockId == GameData.BChiseledSandstone.Id || blockId == GameData.BFurnace.Id) ? Bank[(int)Cue.StepStone] :
            (blockId == GameData.BLog.Id || blockId == GameData.BPlanks.Id || blockId == GameData.BWorkbench.Id || blockId == GameData.BChest.Id) ? Bank[(int)Cue.StepWood] :
            (blockId == GameData.BGravel.Id) ? Bank[(int)Cue.StepGravel] :
            (blockId == GameData.BSand.Id || blockId == GameData.BSoulSand.Id) ? Bank[(int)Cue.StepSand] :
            (blockId == GameData.BWater.Id || blockId == GameData.BLava.Id) ? Bank[(int)Cue.StepWater] : Bank[(int)Cue.StepGrass];

        Play3D(snd, pos, SoundCategory.Blocks, p, maxDistance: 16f, baseVol: 0.85f);
    }

    public static void PlayDig(ushort blockId = 0) => PlayDigAt(ListenerPosition, blockId);
    public static void PlayDigAt(System.Numerics.Vector3 pos, ushort blockId = 0) {
        float p = 0.9f + (float)Random.Shared.NextDouble() * 0.2f;
        Sound snd = (blockId == GameData.BStone.Id || blockId == GameData.BCobblestone.Id || blockId == GameData.BObsidian.Id ||
            blockId == GameData.BCoalOre.Id || blockId == GameData.BIronOre.Id || blockId == GameData.BGoldOre.Id ||
            blockId == GameData.BDiamondOre.Id || blockId == GameData.BMossyCobblestone.Id ||
            blockId == GameData.BNetherrack.Id || blockId == GameData.BNetherBrick.Id || blockId == GameData.BNetherQuartzOre.Id) ? Bank[(int)Cue.DigStone] :
            (blockId == GameData.BLog.Id || blockId == GameData.BPlanks.Id || blockId == GameData.BWorkbench.Id || blockId == GameData.BChest.Id) ? Bank[(int)Cue.DigWood] :
            (blockId == GameData.BSand.Id || blockId == GameData.BGravel.Id || blockId == GameData.BSoulSand.Id) ? Bank[(int)Cue.DigSand] : Bank[(int)Cue.DigGrass];

        Play3D(snd, pos, SoundCategory.Blocks, p, maxDistance: 20f, baseVol: 0.9f);
    }

    public static void PlayPlace() => PlayPlaceAt(ListenerPosition);
    public static void PlayPlaceAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.Place], pos, SoundCategory.Blocks, 0.95f + (float)Random.Shared.NextDouble() * 0.1f, maxDistance: 20f);

    public static void PlayHit() => PlayHitAt(ListenerPosition);
    public static void PlayHitAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.Hit], pos, SoundCategory.Player, 0.9f + (float)Random.Shared.NextDouble() * 0.2f, maxDistance: 22f);

    public static void PlayPlayerHurt() => Play(Bank[(int)Cue.Hurt], SoundCategory.Player);
    public static void PlayStrongAttack() => Play(Bank[(int)Cue.Strong], SoundCategory.Player);
    public static void PlayWeakAttack() => Play(Bank[(int)Cue.Weak], SoundCategory.Player);
    public static void PlayCrit() => Play(Bank[(int)Cue.Crit], SoundCategory.Player, 1.0f + (float)Random.Shared.NextDouble() * 0.15f);

    public static void PlayBreakTool() => PlayBreakToolAt(ListenerPosition);
    public static void PlayBreakToolAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.BreakTool], pos, SoundCategory.Blocks, 1.0f, maxDistance: 20f);

    public static void PlayBowShoot() => PlayBowShootAt(ListenerPosition);
    public static void PlayBowShootAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.BowShoot], pos, SoundCategory.Player, 1f, maxDistance: 22f);

    public static void PlayArrowHit() => PlayArrowHitAt(ListenerPosition);
    public static void PlayArrowHitAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.ArrowHit], pos, SoundCategory.Player, 1.0f, maxDistance: 24f);

    private static double _lastExplodeTime;
    public static void PlayExplosion() => PlayExplosionAt(ListenerPosition);
    public static void PlayExplosionAt(System.Numerics.Vector3 pos) {
        double now = Raylib.GetTime();
        if (now - _lastExplodeTime < 0.1) return;
        _lastExplodeTime = now;
        Play3D(Bank[(int)Cue.Explosion], pos, SoundCategory.Creatures, 1.0f, maxDistance: 36f, baseVol: 1.2f);
    }

    public static void PlayShieldBlock() => Play(Bank[(int)Cue.ShieldBlock], SoundCategory.Player, 0.95f + (float)Random.Shared.NextDouble() * 0.1f);
    public static void PlayCreeperHiss() => PlayCreeperHissAt(ListenerPosition);
    public static void PlayCreeperHissAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.CreeperHiss], pos, SoundCategory.Creatures, 1.0f, maxDistance: 22f);
    public static void PlayBabakherHiss() => PlayCreeperHiss();
    public static void PlayBabakherHissAt(System.Numerics.Vector3 pos) => PlayCreeperHissAt(pos);

    public static void PlayCaveAmbiance() { /* Заменено фоновой музыкой */ }
    public static void PlayThunder() => Play(Bank[(int)Cue.Thunder], SoundCategory.Weather, 0.9f + (float)Random.Shared.NextDouble() * 0.2f);
    public static void PlayEat() => PlayEatAt(ListenerPosition);
    public static void PlayEatAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.Eat], pos, SoundCategory.Player, 0.9f + (float)Random.Shared.NextDouble() * 0.2f, maxDistance: 16f);

    public static void PlaySplash() => PlaySplashAt(ListenerPosition);
    public static void PlaySplashAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.Splash], pos, SoundCategory.Weather, 1.0f, maxDistance: 20f);

    public static void PlayPop() => PlayPopAt(ListenerPosition);
    public static void PlayPopAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.Pop], pos, SoundCategory.Player, 0.95f + (float)Random.Shared.NextDouble() * 0.1f, maxDistance: 18f);

    public static void PlayChest() => PlayChestAt(ListenerPosition);
    public static void PlayChestAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.Chest], pos, SoundCategory.Player, 1.0f, maxDistance: 18f);

    public static void PlayDoorOpen() => PlayDoorOpenAt(ListenerPosition);
    public static void PlayDoorOpenAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.DoorOpen], pos, SoundCategory.Blocks, 0.95f + (float)Random.Shared.NextDouble() * 0.1f, maxDistance: 20f);

    public static void PlayDoorClose() => PlayDoorCloseAt(ListenerPosition);
    public static void PlayDoorCloseAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.DoorClose], pos, SoundCategory.Blocks, 0.95f + (float)Random.Shared.NextDouble() * 0.1f, maxDistance: 20f);

    public static void PlayDupePolice() => Play(Bank[(int)Cue.DupePolice], SoundCategory.Player, 1.0f);
    public static void PlayTotem() => Play(Bank[(int)Cue.Totem], SoundCategory.Player, 1.0f);
    public static void StopTotem() {
        if (_audioReady && Raylib.IsSoundValid(Bank[(int)Cue.Totem])) Raylib.StopSound(Bank[(int)Cue.Totem]);
    }
    public static void PlayFertilize() => PlayFertilizeAt(ListenerPosition);
    public static void PlayFertilizeAt(System.Numerics.Vector3 pos) => Play3D(Bank[(int)Cue.Fertilize], pos, SoundCategory.Blocks, 1f, maxDistance: 18f);

    // ── Музыкальная пластинка (Music Disc) ───────────────────────────────────

    public static bool ToggleDisc(string fileName = Record) {
        if (IsDiscPlaying) {
            StopDisc();
            return false;
        } else {
            return PlayDisc(fileName);
        }
    }

    public static bool PlayDisc(string fileName = Record) {
        if (!_audioReady) return false;
        try {
            string? discPath = AssetLocator.FindAssetFile(Path.Combine("music", fileName));
            if (discPath != null && File.Exists(discPath)) {
                if (_discLoaded) {
                    Raylib.StopMusicStream(_discMusic);
                    Raylib.UnloadMusicStream(_discMusic);
                    _discLoaded = false;
                    _discPlaying = false;
                }
                _discMusic = Raylib.LoadMusicStream(discPath);
                if (_discMusic.FrameCount > 0) {
                    _discMusic.Looping = false;
                    _discPaused = false;
                    _discLoaded = true;
                    _discPlaying = true;
                    // Ставим фоновую музыку на паузу во время пластинки
                    if (_musicLoaded && _musicPlaying) {
                        Raylib.PauseMusicStream(_currentMusic);
                        _musicPaused = true;
                    }
                    Raylib.SetMusicVolume(_discMusic, GetCategoryVolume(SoundCategory.Music));
                    Raylib.PlayMusicStream(_discMusic);
                    return true;
                }
                if (Raylib.IsMusicValid(_discMusic)) Raylib.UnloadMusicStream(_discMusic);
                _discMusic = default;
            }
        } catch {
            _discLoaded = false;
            _discPlaying = false;
        }
        return false;
    }

    public static void StopDisc() {
        try {
            if (_discLoaded) {
                Raylib.StopMusicStream(_discMusic);
                Raylib.UnloadMusicStream(_discMusic);
            }
        } catch {
            // Игнорируем возможные ошибки аудио-потока
        } finally {
            _discLoaded = false;
            _discPlaying = false;
        }
    }

    // ── Фоновая музыка (Background Music Streamer) ───────────────────────────

    public static void UpdateMusic(float dt) {
        if (!_audioReady) return;

        float musicVol = GetCategoryVolume(SoundCategory.Music);

        // A muted stream is not a finished stream. Remember which one to resume.
        if (_discLoaded && _discPlaying) {
            if (musicVol <= .001f) {
                if (!_discPaused) Raylib.PauseMusicStream(_discMusic);
                _discPaused = true;
                return;
            }
            if (_discPaused) Raylib.ResumeMusicStream(_discMusic);
            _discPaused = false;
            Raylib.SetMusicVolume(_discMusic, musicVol);
            Raylib.UpdateMusicStream(_discMusic);
            if (Raylib.IsMusicStreamPlaying(_discMusic)) return;
            StopDisc();
        }
        if (_musicFiles.Count == 0) return;
        if (musicVol <= .001f) {
            if (_musicLoaded && _musicPlaying && !_musicPaused) {
                Raylib.PauseMusicStream(_currentMusic);
                _musicPaused = true;
            }
            return;
        }
        if (_musicLoaded && _musicPlaying) {
            if (_musicPaused) Raylib.ResumeMusicStream(_currentMusic);
            _musicPaused = false;
            Raylib.SetMusicVolume(_currentMusic, musicVol);
            Raylib.UpdateMusicStream(_currentMusic);
            if (Raylib.IsMusicStreamPlaying(_currentMusic)) return;
            _musicPlaying = false;
            _musicPauseTimer = 15f + (float)_musicRng.NextDouble() * 25f;
        }
        _musicPauseTimer -= dt;
        if (_musicPauseTimer <= 0f) PlayNextTrack();
    }

    private static void PlayNextTrack() {
        if (_musicFiles.Count == 0) return;

        try {
            if (_musicLoaded) {
                Raylib.StopMusicStream(_currentMusic);
                Raylib.UnloadMusicStream(_currentMusic);
                _musicLoaded = false;
                _musicPlaying = false;
            }

            // Выбираем следующий случайный трек
            int nextIdx = _musicRng.Next(0, _musicFiles.Count);
            if (nextIdx == _currentMusicIndex && _musicFiles.Count > 1) {
                nextIdx = (nextIdx + 1) % _musicFiles.Count;
            }
            _currentMusicIndex = nextIdx;

            string trackPath = _musicFiles[_currentMusicIndex];
            if (File.Exists(trackPath)) {
                _currentMusic = Raylib.LoadMusicStream(trackPath);
                if (_currentMusic.FrameCount > 0) {
                    _currentMusic.Looping = false;
                    _musicPaused = false;
                    _musicLoaded = true;
                    Raylib.SetMusicVolume(_currentMusic, GetCategoryVolume(SoundCategory.Music));
                    Raylib.PlayMusicStream(_currentMusic);
                    _musicPlaying = true;
                } else {
                    if (Raylib.IsMusicValid(_currentMusic)) Raylib.UnloadMusicStream(_currentMusic);
                    _currentMusic = default;
                }
            }
        } catch {
            _musicLoaded = false;
            _musicPlaying = false;
            _musicPauseTimer = 10f;
        }
    }

    public static void PlayBackgroundMusic() {
        // Вызывается для гарантированного запуска фоновой музыки
        if (!_musicLoaded || !_musicPlaying) {
            _musicPauseTimer = 0f;
        }
    }

    private static void UnloadIfValid(ref Sound snd) {
        if (Raylib.IsSoundValid(snd)) Raylib.UnloadSound(snd);
        snd = default;
    }

    private static void UnloadAllResources() {
        foreach (ref var sound in Bank.AsSpan()) UnloadIfValid(ref sound);
        _musicPaused = false;
        _discPaused = false;
        _currentMusicIndex = -1;
        _musicPauseTimer = 1;
        if (_musicLoaded) {
            Raylib.StopMusicStream(_currentMusic);
            if (Raylib.IsMusicValid(_currentMusic)) Raylib.UnloadMusicStream(_currentMusic);
            _currentMusic = default;
            _musicLoaded = false;
            _musicPlaying = false;
        }

        StopDisc();
    }

    public static void Shutdown() {
        if (_audioReady) {
            UnloadAllResources();
            Raylib.CloseAudioDevice();
            _audioReady = false;
        }
    }
}
