using System.Numerics;

namespace Voxalith.Game;

/// <summary>Независимая от GPU поза. Все элементы рига остаются в координатах модели до применения Root.</summary>
internal readonly struct CreaturePose {
    internal readonly Matrix4x4 Root;
    private readonly bool _eightLegged;
    private readonly float _phase, _step, _swing, _flap, _windup, _blink;

    internal CreaturePose(Vector3 position, Vector3 half, Vector3 velocity, Vector2 facing,
                          float time, uint id, float hurt = 0, float windup = 0, float charge = 0,
                          bool gel = false, bool resting = false, bool hover = false, bool eightLegged = false) {
        _eightLegged = eightLegged;
        var speed = new Vector2(velocity.X, velocity.Z);
        float moving = Math.Clamp(speed.Length() / 1.5f, 0, 1);
        if (speed.LengthSquared() > .01f) facing = speed;
        // Прыжок строго вверх не должен приводить к Normalize(Vector2.Zero).
        float yaw = facing.LengthSquared() > .0001f ? MathF.Atan2(facing.X, facing.Y) : 0;
        float seed = (id % 257) * 2.399963f;
        _phase = time * 2.28f + seed;
        float walk = time * 8.6f + seed;
        _step = MathF.Sin(walk) * moving;
        _swing = MathF.Sin(_phase);
        float lift = MathF.Max(0, -velocity.Y);
        _flap = lift > .65f ? .75f * MathF.Sin(time * 23f + seed) : .28f * _step + .08f * _swing;
        _windup = Math.Clamp(windup, 0, 1);
        _blink = MathF.Sin(time * 1.65f + seed) > .996f ? .16f : 1;

        float bounce = MathF.Abs(_step) * .018f;
        float height = 1 + .012f * _swing + bounce - _windup * .047f;
        if (gel) height = (resting ? .78f : 1) + MathF.Sin(time * 5.7f + seed) * .047f
                        + Math.Clamp(velocity.Y * .007f, -.06f, .06f);
        float width = 1 + charge * .075f - (gel ? (height - 1) * .31f : 0);
        float roll = hurt > 0 ? MathF.Sin(hurt * 29f) * .093f : 0;
        var feet = position - Vector3.UnitY * half.Y;
        if (hover) feet.Y += half.Y * _swing * .071f;
        Root = Matrix4x4.CreateScale(half / 8 * new Vector3(width, height, width))
             * Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateRotationY(yaw)
             * Matrix4x4.CreateTranslation(feet);
    }

    internal Matrix4x4 Transform(ModelPart part, Matrix4x4 head) {
        Vector3 p = part.Pivot;
        float angle = _step * .30f;
        // Пары лап паука расположены ближе друг к другу: короче мах, больше подъём.
        float stride = _eightLegged ? _step * .076f : angle;
        float lift = _eightLegged ? _step * .65f : 0;
        var local = part.Joint switch {
            Joint.Head => Matrix4x4.CreateRotationX(.055f * _swing + .14f * _windup, p)
                        * Matrix4x4.CreateRotationY(.115f * MathF.Sin(_phase * .61f), p),
            Joint.Eyes => Matrix4x4.CreateScale(1, _blink, 1, p) * head,
            Joint.Tail => Matrix4x4.CreateRotationY(.5f * MathF.Sin(_phase * 1.7f), p),
            Joint.FrontL or Joint.RearR or Joint.MiddleR or Joint.BackL =>
                Matrix4x4.CreateRotationX(stride, p) * Matrix4x4.CreateTranslation(0, MathF.Max(lift, 0), 0),
            Joint.FrontR or Joint.RearL or Joint.MiddleL or Joint.BackR =>
                Matrix4x4.CreateRotationX(-stride, p) * Matrix4x4.CreateTranslation(0, MathF.Max(-lift, 0), 0),
            Joint.ArmL => Matrix4x4.CreateRotationX(-angle - .08f - .55f * _windup, p),
            Joint.ArmR => Matrix4x4.CreateRotationX(angle - .08f - .55f * _windup, p),
            Joint.WingL => Matrix4x4.CreateRotationZ(-MathF.Abs(_flap), p),
            Joint.WingR => Matrix4x4.CreateRotationZ(MathF.Abs(_flap), p),
            Joint.Orbit => Matrix4x4.CreateRotationY(_phase, p),
            Joint.CounterOrbit => Matrix4x4.CreateRotationY(-_phase * .72f, p),
            Joint.Crown => Matrix4x4.CreateRotationY(_swing * .16f, p),
            _ => Matrix4x4.Identity
        };
        return local;
    }
}
