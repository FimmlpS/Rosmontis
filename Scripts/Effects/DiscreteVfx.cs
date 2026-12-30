using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Effects;

public static class DiscreteVfxDriver
{
    private static readonly Dictionary<Creature, NDiscreteVfx> Vfx = new();
    private static readonly HashSet<Creature> Spawning = new();

    public static void Ensure(Creature creature)
    {
        if (TestMode.IsOn || creature == null || !creature.IsAlive)
        {
            return;
        }
        if (Vfx.TryGetValue(creature, out NDiscreteVfx? existing) && GodotObject.IsInstanceValid(existing))
        {
            return;
        }
        if (Spawning.Add(creature))
        {
            TaskHelper.RunSafely(SpawnAsync(creature));
        }
    }

    internal static void NotifyRemoved(Creature creature, NDiscreteVfx vfx)
    {
        if (Vfx.TryGetValue(creature, out NDiscreteVfx? current) && ReferenceEquals(current, vfx))
        {
            Vfx.Remove(creature);
        }
    }

    private static async Task SpawnAsync(Creature creature)
    {
        try
        {
            for (int i = 0; i < 240; i++)
            {
                if (!creature.IsAlive || creature.CombatState == null || creature.GetPower<DiscretePower>() == null)
                {
                    return;
                }
                NCombatRoom? room = NCombatRoom.Instance;
                NCreatureVisuals? visuals = room?.GetCreatureNode(creature)?.Visuals;
                if (room != null && visuals != null && GodotObject.IsInstanceValid(visuals))
                {
                    Node2D? body = visuals.GetCurrentBody();
                    MegaSprite? spine = visuals.SpineBody;
                    if (body != null && GodotObject.IsInstanceValid(body) && body.GetClass() == "SpineSprite" && spine != null)
                    {
                        MegaSkeleton? skeleton = spine.GetSkeleton();
                        if (skeleton != null && skeleton.GetData() != null)
                        {
                            Rect2 bounds = skeleton.GetBounds();
                            if (bounds.Size.X > 1f && bounds.Size.Y > 1f)
                            {
                                NDiscreteVfx vfx = new();
                                vfx.Initialize(creature, visuals, body, spine, bounds);
                                visuals.AddChild(vfx);
                                if (body.GetParent() == visuals)
                                {
                                    visuals.MoveChild(vfx, body.GetIndex() + 1);
                                }
                                Vfx[creature] = vfx;
                                return;
                            }
                        }
                    }
                }
                if (room != null)
                {
                    await room.AwaitProcessFrame();
                }
                else
                {
                    await Task.Delay(50);
                }
            }
        }
        finally
        {
            Spawning.Remove(creature);
        }
    }
}

public sealed partial class NDiscreteVfx : Node2D
{
    private const int MaxShards = 128;
    private const float PeakStacks = 50f;
    private const int MaskSizePx = 256;
    private const float BoundaryRefreshInterval = 0.1f;

    private static readonly Color[] ShardColors =
    [
        new Color(0.86f, 0.82f, 1f),
        new Color(0.74f, 0.70f, 0.98f),
        new Color(0.93f, 0.90f, 1f),
        new Color(0.66f, 0.68f, 0.94f),
    ];

    private static Shader? _shader;
    private static Texture2D? _noise1;
    private static Texture2D? _noise2;

    private readonly List<Shard> _shards = [];
    private readonly List<BoundarySample> _boundary = [];
    private readonly RandomNumberGenerator _rng = new();
    private float _boundaryTimer;

    private Creature _creature = null!;
    private NCreatureVisuals _visuals = null!;
    private Node2D _body = null!;
    private MegaSprite _spine = null!;
    private Rect2 _bounds;
    private SubViewport _maskViewport = null!;
    private Node2D? _maskSpineNode;
    private MegaSprite? _maskSpine;
    private Vector2 _maskOrigin;
    private float _maskSide = 1f;
    private float _worldHalfMin = 1f;
    private Material? _savedNormalMaterial;
    private ShaderMaterial? _material;
    private float _time;
    private float _intensity;
    private float _spawnAccum;
    private bool _finished;

    private struct Shard
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Age;
        public float Life;
        public float Size;
        public float Rot;
        public float RotSpeed;
        public float Phase;
        public float BobX;
        public float BobY;
        public float BobSpeed;
        public float Alpha;
        public Color Color;
    }

    private struct BoundarySample
    {
        public Vector2 Pos;
        public Vector2 Dir;
    }

    internal void Initialize(Creature creature, NCreatureVisuals visuals, Node2D body, MegaSprite spine, Rect2 bounds)
    {
        _creature = creature;
        _visuals = visuals;
        _body = body;
        _spine = spine;
        _bounds = bounds;
    }

    public override void _Ready()
    {
        _rng.Randomize();
        SetProcess(true);
        BuildMask();
        ApplyMaterial();
        SyncTransform();
        UpdateMask(0f);
    }

    public override void _ExitTree()
    {
        _finished = true;
        RestoreMaterial();
        if (_creature != null && _visuals != null)
        {
            DiscreteVfxDriver.NotifyRemoved(_creature, this);
        }
    }

    private void BuildMask()
    {
        _maskViewport = new SubViewport
        {
            Name = "DiscreteMask",
            Size = new Vector2I(MaskSizePx, MaskSizePx),
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            RenderTargetClearMode = SubViewport.ClearMode.Always,
        };
        AddChild(_maskViewport);

        Node2D ghost = (Node2D)_body.Duplicate();
        ghost.Name = "MaskSpine";
        ghost.Position = Vector2.Zero;
        ghost.Rotation = 0f;
        ghost.Scale = Vector2.One;
        ghost.Modulate = Colors.White;
        ghost.SelfModulate = Colors.White;
        ghost.Visible = true;
        _maskSpineNode = ghost;
        _maskViewport.AddChild(ghost);
        _maskSpine = new MegaSprite(ghost);
    }

    private void ApplyMaterial()
    {
        Shader? shader = LoadDissolveShader();
        if (shader == null)
        {
            return;
        }
        _savedNormalMaterial = _spine.GetNormalMaterial();
        ShaderMaterial material = new() { Shader = shader };
        material.SetShaderParameter("dissolveGradient1", GetNoise1());
        material.SetShaderParameter("dissolveGradient2", GetNoise2());
        material.SetShaderParameter("silhouette_mask", _maskViewport.GetTexture());
        material.SetShaderParameter("dissolve_amount", 0f);
        material.SetShaderParameter("band_uv", 0f);
        material.SetShaderParameter("mask_origin", Vector2.Zero);
        material.SetShaderParameter("mask_inv_size", Vector2.One);
        material.SetShaderParameter("body_origin", Vector2.Zero);
        _spine.SetNormalMaterial(material);
        _material = material;
    }

    private void RestoreMaterial()
    {
        ShaderMaterial? material = _material;
        if (material == null)
        {
            return;
        }
        _material = null;
        if (_spine == null || !GodotObject.IsInstanceValid(_spine.BoundObject))
        {
            return;
        }
        Material? current = _spine.GetNormalMaterial();
        if (current != null && current.GetInstanceId() == material.GetInstanceId())
        {
            _spine.SetNormalMaterial(_savedNormalMaterial!);
        }
    }

    private static Shader? LoadDissolveShader()
    {
        if (_shader != null)
        {
            return _shader;
        }
        _shader = GD.Load<Shader>("res://Rosmontisa/shaders/discrete_dissolve.gdshader");
        return _shader;
    }

    private static Texture2D GetNoise1()
    {
        if (_noise1 == null)
        {
            _noise1 = new NoiseTexture2D { Noise = new FastNoiseLite { Frequency = 0.0234f } };
        }
        return _noise1;
    }

    private static Texture2D GetNoise2()
    {
        if (_noise2 == null)
        {
            _noise2 = new NoiseTexture2D { Noise = new FastNoiseLite { Frequency = 0.0084f } };
        }
        return _noise2;
    }

    private static float IntensityOf(int stacks)
    {
        if (stacks <= 0)
        {
            return 0f;
        }
        if (stacks <= PeakStacks)
        {
            return stacks / PeakStacks;
        }
        return 1f + 0.35f * Mathf.Log(1f + (stacks - PeakStacks) / PeakStacks);
    }

    public override void _Process(double delta)
    {
        if (_finished)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(_visuals) || !GodotObject.IsInstanceValid(_body))
        {
            QueueFree();
            return;
        }
        float dt = (float)delta;
        _time += dt;

        bool alive = _creature.IsAlive && _creature.CombatState != null;
        if (!alive)
        {
            RestoreMaterial();
        }
        int stacks = alive ? _creature.GetPower<DiscretePower>()?.Amount ?? 0 : 0;
        float target = IntensityOf(stacks);
        _intensity = Mathf.Lerp(_intensity, target, 1f - Mathf.Exp(-4.5f * dt));

        SyncTransform();
        UpdateMask(dt);
        UpdateMaterial();
        if (_intensity > 0.005f)
        {
            _boundaryTimer -= dt;
            if (_boundaryTimer <= 0f)
            {
                _boundaryTimer = BoundaryRefreshInterval;
                RefreshBoundary();
            }
        }
        UpdateShards(dt);
        QueueRedraw();

        if (target <= 0f && _intensity <= 0.005f && _shards.Count == 0)
        {
            RestoreMaterial();
            QueueFree();
        }
    }

    private void SyncTransform()
    {
        Node2D? current = _visuals.GetCurrentBody();
        if (current != null && GodotObject.IsInstanceValid(current))
        {
            _body = current;
        }
        if (_body.GetParent() == _visuals)
        {
            Transform = _body.Transform;
        }
        else
        {
            GlobalTransform = _body.GlobalTransform;
        }
    }

    private void UpdateMask(float dt)
    {
        MegaSprite? spine = _visuals.SpineBody;
        MegaSkeleton? skeleton = spine?.GetSkeleton();
        if (skeleton != null)
        {
            Rect2 live = skeleton.GetBounds();
            if (live.Size.X > 1f && live.Size.Y > 1f)
            {
                float t = dt > 0f ? 1f - Mathf.Exp(-12f * dt) : 1f;
                Rect2 smoothed = new(
                    _bounds.Position.Lerp(live.Position, t),
                    _bounds.Size.Lerp(live.Size, t));
                _bounds = smoothed.Merge(live);
            }
        }

        Transform2D xf = _body.GlobalTransform;
        Vector2 a = xf * _bounds.Position;
        Vector2 b = xf * new Vector2(_bounds.End.X, _bounds.Position.Y);
        Vector2 c = xf * new Vector2(_bounds.Position.X, _bounds.End.Y);
        Vector2 d = xf * _bounds.End;
        float minX = Mathf.Min(Mathf.Min(a.X, b.X), Mathf.Min(c.X, d.X));
        float maxX = Mathf.Max(Mathf.Max(a.X, b.X), Mathf.Max(c.X, d.X));
        float minY = Mathf.Min(Mathf.Min(a.Y, b.Y), Mathf.Min(c.Y, d.Y));
        float maxY = Mathf.Max(Mathf.Max(a.Y, b.Y), Mathf.Max(c.Y, d.Y));
        Vector2 center = new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        Vector2 half = new(Mathf.Max(1f, (maxX - minX) * 0.5f), Mathf.Max(1f, (maxY - minY) * 0.5f));
        _worldHalfMin = Mathf.Min(half.X, half.Y);
        float side = Mathf.Max(8f, Mathf.Max(half.X, half.Y) * 2f * 1.15f);
        _maskOrigin = center - new Vector2(side, side) * 0.5f;
        _maskSide = side;

        if (_maskSpineNode != null && GodotObject.IsInstanceValid(_maskSpineNode))
        {
            float pxScale = MaskSizePx / side;
            Transform2D map = new(pxScale, 0f, 0f, pxScale, -_maskOrigin.X * pxScale, -_maskOrigin.Y * pxScale);
            _maskSpineNode.Transform = map * xf;
            SyncMaskAnimation();
        }
    }

    private void SyncMaskAnimation()
    {
        if (_maskSpine == null)
        {
            return;
        }
        try
        {
            MegaAnimationState? liveState = _visuals.SpineBody?.TryGetAnimationState();
            MegaAnimationState? ghostState = _maskSpine.TryGetAnimationState();
            if (liveState == null || ghostState == null)
            {
                return;
            }
            using MegaTrackEntry? liveEntry = liveState.GetCurrent(0);
            if (liveEntry == null)
            {
                return;
            }
            string? anim = liveEntry.GetAnimationName();
            if (string.IsNullOrEmpty(anim))
            {
                return;
            }
            if (ghostState.GetCurrentAnimationName() != anim)
            {
                ghostState.SetAnimation(anim, liveEntry.IsLoop(), 0);
            }
            using MegaTrackEntry? ghostEntry = ghostState.GetCurrent(0);
            if (ghostEntry != null)
            {
                ghostEntry.SetTrackTime(liveEntry.GetTrackTime());
            }
        }
        catch (Exception)
        {
        }
    }

    private void UpdateMaterial()
    {
        ShaderMaterial? material = _material;
        if (material == null)
        {
            return;
        }
        material.SetShaderParameter("dissolve_amount", _intensity);
        material.SetShaderParameter("mask_origin", _maskOrigin);
        material.SetShaderParameter("mask_inv_size", new Vector2(1f / _maskSide, 1f / _maskSide));
        material.SetShaderParameter("body_origin", _body.GlobalTransform.Origin);

        float clamped = Mathf.Min(_intensity, 1f);
        float over = Mathf.Clamp(_intensity - 1f, 0f, 1f);
        float bandFactor = 0.10f * clamped + 0.03f * over;
        float bandUv = bandFactor * _worldHalfMin / _maskSide;
        material.SetShaderParameter("band_uv", bandUv);
    }

    private void RefreshBoundary()
    {
        _boundary.Clear();
        if (_maskViewport == null || !GodotObject.IsInstanceValid(_maskViewport))
        {
            return;
        }
        try
        {
            Image? img = _maskViewport.GetTexture()?.GetImage();
            if (img == null || img.IsEmpty())
            {
                return;
            }
            if (img.IsCompressed())
            {
                img.Decompress();
            }
            if (img.GetFormat() != Image.Format.Rgba8)
            {
                img.Convert(Image.Format.Rgba8);
            }
            int w = img.GetWidth();
            int h = img.GetHeight();
            byte[] data = img.GetData();
            if (data.Length < w * h * 4)
            {
                return;
            }
            float stepWorld = _maskSide / w;
            Transform2D inv = GlobalTransform.AffineInverse();
            for (int y = 1; y < h - 1; y += 2)
            {
                int row = y * w;
                for (int x = 1; x < w - 1; x += 2)
                {
                    int idx = (row + x) * 4 + 3;
                    if (data[idx] < 128)
                    {
                        continue;
                    }
                    int aUp = data[((y - 1) * w + x) * 4 + 3];
                    int aDn = data[((y + 1) * w + x) * 4 + 3];
                    int aLt = data[(row + x - 1) * 4 + 3];
                    int aRt = data[(row + x + 1) * 4 + 3];
                    if (aUp >= 100 && aDn >= 100 && aLt >= 100 && aRt >= 100)
                    {
                        continue;
                    }
                    float gx = aRt - aLt;
                    float gy = aDn - aUp;
                    if (Mathf.Abs(gx) + Mathf.Abs(gy) < 1f)
                    {
                        continue;
                    }
                    Vector2 outwardWorld = -new Vector2(gx, gy).Normalized();
                    Vector2 world = _maskOrigin + new Vector2(x + 0.5f, y + 0.5f) * stepWorld;
                    _boundary.Add(new BoundarySample
                    {
                        Pos = inv * world,
                        Dir = inv.BasisXform(outwardWorld).Normalized(),
                    });
                }
            }
        }
        catch (Exception)
        {
        }
    }

    private void UpdateShards(float dt)
    {
        for (int i = _shards.Count - 1; i >= 0; i--)
        {
            Shard s = _shards[i];
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                _shards.RemoveAt(i);
                continue;
            }
            s.Pos += s.Vel * dt;
            s.Vel *= Mathf.Max(0f, 1f - 0.55f * dt);
            s.Rot += s.RotSpeed * dt;
            _shards[i] = s;
        }

        if (_intensity <= 0.005f)
        {
            return;
        }
        float clamped = Mathf.Min(_intensity, 1f);
        float over = Mathf.Max(0f, _intensity - 1f);
        float rate = 8f + 48f * clamped + 14f * over;
        _spawnAccum = Mathf.Min(_spawnAccum + rate * dt, 6f);
        while (_spawnAccum >= 1f && _shards.Count < MaxShards)
        {
            _spawnAccum -= 1f;
            SpawnShard(_intensity);
        }
    }

    private void SpawnShard(float intensity)
    {
        Vector2 pos;
        Vector2 dir;
        if (_boundary.Count > 0)
        {
            BoundarySample sample = _boundary[_rng.RandiRange(0, _boundary.Count - 1)];
            dir = sample.Dir;
            pos = sample.Pos - dir * _rng.RandfRange(0f, 3f)
                  + new Vector2(_rng.RandfRange(-1.5f, 1.5f), _rng.RandfRange(-1.5f, 1.5f));
        }
        else
        {
            float angle = _rng.RandfRange(0f, Mathf.Tau);
            Vector2 center = _bounds.Position + _bounds.Size * 0.5f;
            float rx = _bounds.Size.X * 0.5f * _rng.RandfRange(0.86f, 1.02f);
            float ry = _bounds.Size.Y * 0.5f * _rng.RandfRange(0.86f, 1.02f);
            pos = center + new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
            dir = new Vector2(Mathf.Cos(angle) * _bounds.Size.Y, Mathf.Sin(angle) * _bounds.Size.X).Normalized();
        }
        float clamped = Mathf.Min(intensity, 1f);
        float over = Mathf.Max(0f, intensity - 1f);
        float speed = (5f + _rng.RandfRange(0f, 8f)) * (0.55f + 0.65f * clamped + 0.2f * over);
        Vector2 vel = dir * speed + new Vector2(_rng.RandfRange(-1.8f, 1.8f), _rng.RandfRange(-1.8f, 1.8f)) - Vector2.Up * 2f;
        float size = _rng.RandfRange(7f, 15f) * (0.8f + 0.25f * Mathf.Min(intensity, 1.5f));
        Color baseColor = ShardColors[_rng.RandiRange(0, ShardColors.Length - 1)];
        _shards.Add(new Shard
        {
            Pos = pos,
            Vel = vel,
            Age = 0f,
            Life = _rng.RandfRange(1.5f, 2.8f),
            Size = size,
            Rot = _rng.RandfRange(0f, Mathf.Tau),
            RotSpeed = _rng.RandfRange(-2.2f, 2.2f),
            Phase = _rng.RandfRange(0f, Mathf.Tau),
            BobX = _rng.RandfRange(2.5f, 6f),
            BobY = _rng.RandfRange(2f, 5f),
            BobSpeed = _rng.RandfRange(1.2f, 2.4f),
            Alpha = _rng.RandfRange(0.65f, 0.95f),
            Color = baseColor,
        });
    }

    public override void _Draw()
    {
        if (_shards.Count == 0)
        {
            return;
        }
        Vector2[] tri = new Vector2[3];
        foreach (Shard s in _shards)
        {
            float k = s.Age / s.Life;
            float fade = Mathf.Clamp(k * 6f, 0f, 1f) * Mathf.Clamp((1f - k) * 1.7f, 0f, 1f);
            float boost = Mathf.Clamp(0.35f + 0.65f * Mathf.Min(_intensity, 1.5f), 0f, 1f);
            float alpha = s.Alpha * fade * boost;
            if (alpha <= 0.005f)
            {
                continue;
            }
            Vector2 pos = s.Pos + new Vector2(
                Mathf.Sin(_time * s.BobSpeed + s.Phase) * s.BobX,
                Mathf.Cos(_time * s.BobSpeed * 0.82f + s.Phase * 1.6f) * s.BobY);
            float c = Mathf.Cos(s.Rot);
            float sn = Mathf.Sin(s.Rot);
            float sz = s.Size;
            tri[0] = pos + new Vector2(sz * c, sz * sn);
            tri[1] = pos + new Vector2(-sz * 0.55f * c - sz * 0.8f * sn, -sz * 0.55f * sn + sz * 0.8f * c);
            tri[2] = pos + new Vector2(-sz * 0.5f * c + sz * 0.72f * sn, -sz * 0.5f * sn - sz * 0.72f * c);
            DrawColoredPolygon(tri, new Color(s.Color, alpha));
        }
    }
}
