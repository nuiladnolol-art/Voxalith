using System.Numerics;
using Raylib_cs;
using Voxalith.Core;

namespace Voxalith.Game;

internal readonly record struct AtlasInput(
    Vector2 Mouse, float Wheel = 0, bool Click = false, bool Held = false, bool Pin = false,
    bool Toggle = false, bool Back = false, bool Center = false, bool Accept = false,
    bool Erase = false, string? Text = null) {
    internal static AtlasInput Read() {
        string? text = null;
        for (int c; (c = Raylib.GetCharPressed()) > 0;)
            if (c <= char.MaxValue && TrailSheet.Allowed((char)c)) text += (char)c;
        return new(Ui.Mouse(), Raylib.GetMouseWheelMove(), Raylib.IsMouseButtonPressed(MouseButton.Left),
            Raylib.IsMouseButtonDown(MouseButton.Left), Raylib.IsMouseButtonPressed(MouseButton.Right),
            Raylib.IsKeyPressed(KeyBinds.Atlas), Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyBinds.Pause),
            Raylib.IsKeyPressed(KeyboardKey.Space), Raylib.IsKeyPressed(KeyboardKey.Enter),
            Raylib.IsKeyPressed(KeyboardKey.Backspace) || Raylib.IsKeyPressedRepeat(KeyboardKey.Backspace), text);
    }
}

internal readonly struct AtlasLayout {
    internal readonly Rectangle Frame, Map, Side, Close, Here, Return, Modal, Accept, Cancel;
    internal readonly Vector2 Middle;
    private readonly float _row;
    internal AtlasLayout(int width, int height) {
        int w = Math.Min(1320, width - 64), h = Math.Min(800, height - 54);
        int x = (width - w) / 2, y = (height - h) / 2;
        Frame = new(x, y, w, h);
        Map = new(x + 18, y + 68, w - 368, h - 127);
        Middle = new(Map.X + Map.Width / 2, Map.Y + Map.Height / 2);
        Side = new(x + w - 332, Map.Y, 314, Map.Height);
        _row = MathF.Floor((Map.Height - 96) / TrailSheet.Slots);
        Close = new(x + w - 144, y + 16, 126, 36);
        Here = new(Side.X, Side.Y + Side.Height - 42, Side.Width, 42);
        Return = new(Side.X + Side.Width - 103, Side.Y, 103, 31);
        Modal = new(width / 2f - 206, height / 2f - 100, 412, 200);
        Accept = new(Modal.X + 211, Modal.Y + 140, 179, 40);
        Cancel = new(Modal.X + 22, Modal.Y + 140, 179, 40);
    }
    internal Rectangle Row(int row) => new(Side.X, Side.Y + 42 + row * _row, Side.Width, _row - 3);
    internal static Rectangle Remove(Rectangle row) => new(row.X + row.Width - 32, row.Y + 2, 30, row.Height - 4);
    internal static bool Hit(Rectangle r, Vector2 m, float pad = 0) =>
        m.X >= r.X + pad && m.X < r.X + r.Width - pad && m.Y >= r.Y + pad && m.Y < r.Y + r.Height - pad;
}

internal sealed partial class AtlasScreen : IDisposable {
    private static readonly float[] ZoomLevels = [.25f, .5f, 1f, 2f, 3f, 4f, 6f, 8f, 12f];
    private readonly AtlasRaster _raster = new();
    private int _zoomIndex;
    private Vector2 _center, _lastMouse;
    private Vec3i? _pin;
    private int _remove = -1;
    private bool _dragging;
    private string _name = "";
    private Dimension _dimension;
    internal float Zoom => ZoomLevels[_zoomIndex];
    internal bool Editing => _pin.HasValue || _remove >= 0;

    internal void Open(GameSession session) {
        _center = new(session.Player.Position.X, session.Player.Position.Z);
        _zoomIndex = 5;
        _dimension = session.Dimension;
        _pin = null;
        _remove = -1;
        _dragging = false;
        _raster.Invalidate();
    }

    internal Vector2 ToWorld(Vector2 mouse, AtlasLayout layout) => _center + (mouse - layout.Middle) / Zoom;
    internal Vector2 Project(Vector2 world, AtlasLayout layout) => layout.Middle + (world - _center) * Zoom;

    internal void Handle(GameSession session, AtlasLayout layout, AtlasInput input) {
        if (_dimension != session.Dimension) Open(session);
        var sheet = session.Atlas.Sheet(session.Dimension);
        bool Pressed(Rectangle r) => input.Click && AtlasLayout.Hit(r, input.Mouse);
        if (Editing) {
            if (input.Back || Pressed(layout.Cancel)) {
                _pin = null;
                _remove = -1;
                return;
            }
            if (_pin != null) {
                if (input.Erase && _name.Length > 0) _name = _name[..^1];
                if (input.Text != null)
                    foreach (char c in input.Text)
                        if (_name.Length < TrailSheet.MaxName && TrailSheet.Allowed(c)) _name += c;
            }
            if (input.Accept || Pressed(layout.Accept)) {
                if (_pin is { } pin) sheet.Pin(pin, _name);
                else sheet.Remove(_remove);
                _pin = null;
                _remove = -1;
            }
            return; // M, space and inventory keys are ordinary text in the editor.
        }
        if (input.Toggle || input.Back || Pressed(layout.Close)) {
            session.Ui = UiState.Playing;
            return;
        }
        var pos = session.Player.Position;
        if (input.Center || Pressed(layout.Return)) {
            _center = new(pos.X, pos.Z);
            _dragging = false;
            return;
        }
        if (Pressed(layout.Here) && sheet.FreePin >= 0) {
            _pin = TrailAtlas.BlockAt(pos);
            _name = "";
            return;
        }
        int row = 0;
        for (int i = 0; i < TrailSheet.Slots; ++i) {
            if (sheet.Marks[i] is not { } mark) continue;
            var r = layout.Row(row++);
            if (!Pressed(r)) continue;
            if (i >= TrailSheet.FirstPin && Pressed(AtlasLayout.Remove(r))) _remove = i;
            else {
                sheet.Track(sheet.Tracked == i ? -1 : i);
                _center = sheet.Target?.Center ?? new Vector2(pos.X, pos.Z);
            }
            return;
        }
        bool hover = AtlasLayout.Hit(layout.Map, input.Mouse);
        if (input.Click && hover) {
            // Prefer the uppermost visible marker; a drag starting on paper still pans.
            for (int i = sheet.Marks.Length - 1; i >= 0; --i) {
                if (sheet.Marks[i] is not { } mark) continue;
                Vector2 pt = Project(mark.Center, layout);
                if (AtlasLayout.Hit(layout.Map, pt, 16) && Vector2.DistanceSquared(pt, input.Mouse) <= 12 * 12) {
                    sheet.Track(sheet.Tracked == i ? -1 : i);
                    _dragging = false;
                    return;
                }
            }
            _dragging = true;
            _lastMouse = input.Mouse;
        }
        if (!input.Held) _dragging = false;
        if (_dragging) {
            _center -= (input.Mouse - _lastMouse) / Zoom;
            _lastMouse = input.Mouse;
        }
        if (!hover) return;
        var world = ToWorld(input.Mouse, layout);
        if (input.Wheel != 0) {
            _zoomIndex = Math.Clamp(_zoomIndex + Math.Sign(input.Wheel), 0, ZoomLevels.Length - 1);
            _center += world - ToWorld(input.Mouse, layout); // keep the same block under the cursor
        }
        if (input.Pin && sheet.FreePin >= 0) {
            int x = (int)MathF.Floor(world.X), z = (int)MathF.Floor(world.Y);
            ushort cell = session.Atlas.Read(session.Dimension, x, z);
            if (TrailAtlas.Surface(cell) is Land.Unknown or Land.Void) return;
            _pin = new(x, TrailAtlas.Height(cell), z);
            _name = "";
            _dragging = false;
        }
    }

    public void Dispose() => _raster.Dispose();
}
