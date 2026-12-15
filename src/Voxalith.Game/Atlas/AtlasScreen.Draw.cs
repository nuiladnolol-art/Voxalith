using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

internal sealed partial class AtlasScreen {
    private static readonly Color Ink = new(16, 29, 36, 255), Paper = new(245, 237, 213, 255),
        Faint = new(167, 192, 191, 255), Brass = new(251, 202, 113, 255), Aqua = new(111, 228, 219, 255),
        Rim = new(68, 99, 105, 255), Night = new(10, 22, 29, 255);
    private static readonly Color[] Pins = [
        Brass, new(255, 129, 116, 255), new(206, 163, 254, 255), Aqua, new(249, 162, 101, 255),
        new(191, 229, 127, 255), new(249, 165, 200, 255)
    ];
    private static readonly string[] Names = ["Терра", "Инфернум", "Аструм", "Бездна"];

    private static string Terrain(Land kind) => kind switch {
        Land.Grass => "Трава", Land.Trees => "Листва", Land.Sand => "Песок", Land.Water => "Вода",
        Land.Shallows => "Мелководье", Land.Rock => "Камень", Land.Earth => "Земля",
        Land.Timber => "Дерево", Land.Crops => "Грядки", Land.Lava => "Лава", Land.Cinder => "Инф. камень",
        Land.Astral => "Астр. камень", Land.Obsidian => "Тёмный камень", Land.Void => "Пустота",
        Land.Glass => "Стекло", Land.Gateway => "Портал", _ => "Не исследовано"
    };

    private static void Fit(string text, float x, float y, float size, float width, Color color) {
        float measured = Fonts.Measure(text, size);
        if (measured > width) size *= width / measured;
        Fonts.Draw(text, x, y, size, color);
    }

    private static void Box(Rectangle r, Color bg, Color edge) {
        Raylib.DrawRectangleRec(r, bg);
        Raylib.DrawRectangleLinesEx(r, 1, edge);
    }

    private static void Button(Rectangle r, string label, Vector2 mouse, bool bright = false) {
        bool hot = AtlasLayout.Hit(r, mouse);
        Box(r, bright ? hot ? Paper : Brass : hot ? Rim : new(32, 52, 61, 255), bright || hot ? Brass : Rim);
        Fonts.DrawCentered(label, r.X + r.Width / 2, r.Y + r.Height / 2 - 9, 16, bright ? Ink : Paper);
    }

    private static void Icon(int slot, Vector2 p, Color color) {
        int x = (int)p.X, y = (int)p.Y;
        Raylib.DrawCircle(x, y, 12, Ink);
        Raylib.DrawCircleLines(x, y, 11, color);
        if (slot == TrailSheet.Home) {
            Raylib.DrawTriangle(new(x, y-7), new(x-7, y), new(x+7, y), color);
            Raylib.DrawRectangle(x-5, y, 10, 6, color);
            Raylib.DrawRectangle(x-1, y+2, 3, 4, Ink);
        } else if (slot == TrailSheet.Death) {
            Raylib.DrawRectangle(x-2, y-7, 4, 14, color);
            Raylib.DrawRectangle(x-6, y-3, 12, 4, color);
        } else if (slot == TrailSheet.Gate) {
            Raylib.DrawRectangleLinesEx(new(x-5, y-7, 10, 14), 2, color);
        } else {
            Fonts.DrawCentered((slot - TrailSheet.FirstPin + 1).ToString(), x, y - 9, 16, color);
        }
    }

    private static void Needle(Vector2 p, Vector2 direction, float length, Color color) {
        var wing = new Vector2(-direction.Y, direction.X) * length * .58f;
        var tail = p - direction * (length * .70f);
        var tip = p + direction * length;
        Raylib.DrawTriangle(tip, tail - wing, p - direction * 2, color);
        Raylib.DrawTriangle(tip, p - direction * 2, tail + wing, color);
    }

    private static void Compass(Vector2 p, float radius, Vector2 direction, Color color) {
        Raylib.DrawCircleV(p, radius, Night);
        for (int i = 0; i < 16; ++i) {
            float a = i * MathF.PI / 8;
            var v = new Vector2(MathF.Sin(a), -MathF.Cos(a));
            Raylib.DrawLineEx(p + v * (radius - (i % 4 == 0 ? 5 : 3)), p + v * (radius - 1), 1.4f, Faint);
        }
        if (direction == default) Raylib.DrawCircleV(p, 4, color);
        else Needle(p, direction, radius * .68f, color);
    }

    internal static void DrawGuide(GameSession session) {
        var sheet = session.Atlas.Sheet(session.Dimension);
        if (sheet.Target is not { } goal) {
            if (session.TotalPlaySeconds < 9 && !session.Transient) {
                string hint = $"{KeyBinds.GetName(KeyBinds.Atlas)}   Атлас";
                float width = Fonts.Measure(hint, 16) + 24;
                Box(new(Ui.Vw - width - 14, 14, width, 32), new(13, 27, 33, 212), Rim);
                Fonts.Draw(hint, Ui.Vw - width - 2, 21, 16, Paper);
            }
            return;
        }
        var p = session.Player.Position;
        var bearing = goal.Bearing(p, session.Camera.Target - session.Camera.Position);
        int dist = (int)MathF.Round(goal.Distance(p));
        long dy = (long)goal.Block.Y - (int)MathF.Floor(p.Y);
        string detail = dist <= 2 && Math.Abs(dy) <= 3 ? "На месте" : $"{dist} бл.";
        if (Math.Abs(dy) > 3) detail += dy > 0 ? $"   выше на {dy}" : $"   ниже на {-dy}";
        var color = Pins[sheet.Tracked];
        float w = 74 + Math.Max(Fonts.Measure(goal.Name, 17), Fonts.Measure(detail, 14));
        float x = Ui.Vw - w - 14;
        Box(new(x, 14, w, 54), new(12, 26, 32, 219), new(84, 111, 112, 225));
        Compass(new(x + 28, 41), 22, dist <= 2 ? default : bearing, color);
        Fonts.Draw(goal.Name, x + 57, 21, 17, color);
        Fonts.Draw(detail, x + 57, 43, 14, Paper);
    }

    internal void Draw(GameSession session, AtlasInput input) {
        var layout = new AtlasLayout(Ui.Vw, Ui.Vh);
        Handle(session, layout, input);
        if (session.Ui != UiState.Atlas) return;
        var mouse = Editing ? new Vector2(-1) : input.Mouse;
        var frame = layout.Frame;
        var pos = TrailAtlas.BlockAt(session.Player.Position);
        string area = Names[(int)session.Dimension];
        if (session.Dimension == Dimension.Terra)
            area += "   /   " + WorldGenerator.GetBiomeName(session.World.Generator.GetBiome(pos.X, pos.Y, pos.Z));
        bool online = GameClient.Active != null || GameServer.Active != null;
        Raylib.DrawRectangle(0, 0, Ui.Vw, Ui.Vh, new Color(6, 12, 17, 157));
        Raylib.DrawRectangleRec(new(frame.X+4, frame.Y+6, frame.Width, frame.Height), new Color(5, 10, 15, 130));
        Box(frame, Ink, Rim);
        float x = frame.X + 19, y = frame.Y;
        Compass(new(x+19, y+34), 21, new(.55f, -.835f), Brass);
        Fonts.Draw("АТЛАС", x + 53, y + 15, 32, Paper);
        Fit(area, x + 178, y + 22, 20, layout.Side.X - (x + 192), Brass);
        string state = GameClient.Active != null ? "В сети / карта на сеанс" : online ? "Мир не на паузе" : "Пауза";
        Fonts.Draw(state, layout.Close.X - Fonts.Measure(state, 15) - 21, y + 25, 15, online ? Pins[1] : Faint);
        Button(layout.Close, "Закрыть", mouse);
        DrawChart(session, layout, mouse);
        DrawMarks(session, layout, mouse);
        float footer = frame.Y + frame.Height - 37;
        Fit("ЛКМ  Сдвиг     Колесо  Масштаб     ПКМ  Метка     Пробел  К себе", x, footer, 16, layout.Map.Width, Faint);
        Fit($"X {pos.X}   Y {pos.Y}   Z {pos.Z}", layout.Side.X, footer, 16, layout.Side.Width, Paper);
        if (Editing) DrawEditor(session.Atlas.Sheet(session.Dimension), layout, input.Mouse);
    }

    private void DrawChart(GameSession s, AtlasLayout layout, Vector2 mouse) {
        var map = layout.Map;
        var sheet = s.Atlas.Sheet(s.Dimension);
        float left = map.X, top = map.Y, right = left + map.Width, bottom = top + map.Height;
        Raylib.DrawRectangleRec(map, Night);
        _raster.Draw(s.Atlas, s.Dimension, _center, Zoom, map);
        int blocks = (int)MathF.Round(MathF.Pow(2, MathF.Round(MathF.Log2(88f / Zoom))));
        float grid = blocks * Zoom;
        var origin = Project(Vector2.Zero, layout);
        var gridColor = new Color(204, 230, 218, 25);
        for (float x = left + ((origin.X - left) % grid + grid) % grid; x < right; x += grid)
            Raylib.DrawLineEx(new(x, top), new(x, bottom), 1, gridColor);
        for (float y = top + ((origin.Y - top) % grid + grid) % grid; y < bottom; y += grid)
            Raylib.DrawLineEx(new(left, y), new(right, y), 1, gridColor);

        var p = s.Player.Position;
        var player = Project(new(p.X, p.Z), layout);
        if (sheet.Target is { } goal) {
            var target = Project(goal.Center, layout);
            float distance = Vector2.Distance(player, target);
            // Draw at most the viewport diagonal of dots, even for far-away landmarks.
            if (distance > 16) {
                var dir = (target - player) / distance;
                float mid = Vector2.Dot(layout.Middle - player, dir);
                float span = MathF.Sqrt(map.Width * map.Width + map.Height * map.Height) / 2;
                float start = MathF.Max(12, MathF.Floor((mid - span) / 10) * 10);
                for (int dot = 0; dot <= (int)(span / 5) + 1; ++dot) {
                    float d = start + dot * 10;
                    if (d >= distance || d > mid + span) break;
                    var pt = player + dir * d;
                    if (!AtlasLayout.Hit(map, pt, 3)) continue;
                    Raylib.DrawCircleV(pt, 2.8f, Ink);
                    Raylib.DrawCircleV(pt, 1.6f, Paper);
                }
            }
        }
        for (int i = 0; i < sheet.Marks.Length; ++i) {
            if (sheet.Marks[i] is not { } mark) continue;
            var pt = Project(mark.Center, layout);
            if (!AtlasLayout.Hit(map, pt, 16)) continue;
            if (i == sheet.Tracked) Raylib.DrawCircleLinesV(pt, 15, Paper);
            Icon(i, pt, Pins[i]);
        }
        if (AtlasLayout.Hit(map, player, 17)) {
            Raylib.DrawCircleV(player, 15, Ink);
            Raylib.DrawCircleLinesV(player, 15, Paper);
            Needle(player, new(MathF.Sin(s.Player.Yaw), MathF.Cos(s.Player.Yaw)), 11, Paper);
        }
        Raylib.DrawRectangleLinesEx(map, 1.5f, Rim);

        // North and a metric scale remain fixed while the paper moves.
        Compass(new(left + 39, top + 49), 23, -Vector2.UnitY, Brass);
        Fonts.DrawCenteredShadowed("С", left + 39, top + 5, 18, Paper);
        Box(new(left + 13, bottom - 50, grid + 22, 38), new(10, 23, 30, 219), Rim);
        Fonts.DrawCentered($"{blocks} бл.", left + 24 + grid/2, bottom - 47, 14, Paper);
        Raylib.DrawRectangle((int)left + 24, (int)bottom - 24, (int)grid, 3, Paper);
        Raylib.DrawRectangle((int)left + 24, (int)bottom - 24, (int)(grid/2), 3, Brass);
        if (AtlasLayout.Hit(map, mouse)) {
            var world = ToWorld(mouse, layout);
            int x = (int)MathF.Floor(world.X), z = (int)MathF.Floor(world.Y);
            ushort cell = s.Atlas.Read(s.Dimension, x, z);
            var land = TrailAtlas.Surface(cell);
            string tip = land is Land.Unknown or Land.Void ? Terrain(land)
                : $"{Terrain(land)}    X {x}   Y {TrailAtlas.Height(cell)}   Z {z}";
            float width = Fonts.Measure(tip, 14) + 22;
            Box(new(right - width - 13, bottom - 43, width, 31), new(10, 23, 30, 220), Rim);
            Fonts.Draw(tip, right - width - 2, bottom - 35, 14, Paper);
        }
    }

    private void DrawMarks(GameSession session, AtlasLayout l, Vector2 mouse) {
        var sheet = session.Atlas.Sheet(session.Dimension);
        var side = l.Side;
        Fonts.Draw("Ориентиры", side.X, side.Y + 4, 21, Paper);
        Button(l.Return, "К себе", mouse);
        int row = 0;
        for (int i = 0; i < sheet.Marks.Length; ++i) {
            if (sheet.Marks[i] is not { } mark) continue;
            var r = l.Row(row++);
            bool active = i == sheet.Tracked, over = AtlasLayout.Hit(r, mouse);
            var col = Pins[i];
            float mid = r.Y + r.Height / 2;
            if (active || over) Box(r, new(35, 62, 68, 255), active ? col : Rim);
            else Raylib.DrawLineEx(new(r.X, r.Y + r.Height), new(r.X + r.Width, r.Y + r.Height), 1, new Color(58, 79, 84, 255));
            Icon(i, new(r.X + 20, mid), col);
            var b = mark.Block;
            string xyz = $"X {b.X}  Y {b.Y}  Z {b.Z}";
            string d = $"{mark.Distance(session.Player.Position):F0} бл.";
            float caption = r.Width - 88 - Fonts.Measure(d, 14);
            Fit(mark.Name, r.X + 42, mid - 18, 17, caption, active ? col : Paper);
            Fit(xyz, r.X + 42, mid + 1, 14, r.Width - 78, Faint);
            Fonts.Draw(d, r.X + r.Width - 37 - Fonts.Measure(d, 14), mid - 17, 14, col);
            if (i >= TrailSheet.FirstPin) {
                var x = AtlasLayout.Remove(r);
                bool hot = AtlasLayout.Hit(x, mouse);
                Fonts.DrawCentered("x", x.X + x.Width / 2, mid - 12, 19, hot ? Pins[1] : Faint);
            }
        }
        float y = l.Row(row).Y + 12;
        if (y + 46 < l.Here.Y) {
            Fit("Нажми на ориентир, чтобы", side.X + 6, y, 16, side.Width - 12, Faint);
            Fit("включить или убрать стрелку.", side.X + 6, y + 21, 16, side.Width - 12, Faint);
        }
        if (y + 166 < l.Here.Y && _raster.Legend[0] != Land.Unknown) {
            float top = l.Here.Y - 112;
            Fonts.Draw("На этом участке", side.X + 6, top, 16, Paper);
            for (int i = 0; i < _raster.Legend.Length; ++i) {
                var land = _raster.Legend[i];
                if (land == Land.Unknown) break;
                float sx = side.X + 6 + i % 2 * 154, sy = top + 30 + i / 2 * 24;
                Raylib.DrawRectangle((int)sx, (int)sy + 2, 13, 13, AtlasRaster.Swatch(land));
                Fit(Terrain(land), sx + 22, sy, 15, 124, Faint);
            }
        }
        if (sheet.FreePin < 0)
            Fonts.DrawCentered("Все 4 метки заняты", side.X + side.Width/2, l.Here.Y + 10, 16, Faint);
        else Button(l.Here, "+  Отметить моё место", mouse, true);
    }

    private void DrawEditor(TrailSheet sheet, AtlasLayout l, Vector2 mouse) {
        bool add = _pin.HasValue;
        var m = l.Modal;
        Raylib.DrawRectangle(0, 0, Ui.Vw, Ui.Vh, new Color(4, 12, 19, 179));
        Box(m, Ink, Brass);
        float x = m.X + 22;
        Fonts.Draw(add ? "Новая метка" : "Удалить метку?", x, m.Y + 18, 23, Paper);
        var b = _pin ?? sheet.Marks[_remove]!.Value.Block;
        Fonts.Draw($"X {b.X}    Y {b.Y}    Z {b.Z}", x, m.Y + 52, 15, Faint);
        Box(new(x, m.Y + 82, m.Width - 44, 41), Night, add ? Aqua : Rim);
        string title = add ? (_name.Length > 0 ? _name + "_" : "Название...") : sheet.Marks[_remove]!.Value.Name;
        Fonts.Draw(title, x + 12, m.Y + 91, 19, add && _name.Length == 0 ? Faint : Paper);
        Button(l.Cancel, "Отмена", mouse);
        Button(l.Accept, add ? "Сохранить" : "Удалить", mouse, true);
    }
}
