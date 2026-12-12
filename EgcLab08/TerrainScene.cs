
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

// Varianta B: teren cu ciclu zi-noapte
public sealed class TerrainScene : Scene
{
    private const string NextHour = "ora următoare: dimineață / amiază / seară / noapte";
    private const string NewTerrain = "teren nou";
    private const string ToggleFire = "focul: aprins / stins";

    private const float TerrainSize = 30.0f;       // parametrul 'size' al lui Shapes.HeightField
    private const int TerrainCells = 100;          // cerința: cel puțin 100 × 100 celule
    private const float Amplitude = 7.0f;          // înălțimea maximă a terenului
    private const float Frequency = 0.08f;         // cât de "deasă" este zgomotul (1 / lungimea de undă)

    private const float DayLength = 45.0f;         // o zi = 45 s de joc
    private const float HourTweenSeconds = 3.0f;
    private const float FireTweenSeconds = 1.0f;
    private const float FireMax = 2.0f;            // intensitatea maximă a focului

    private static readonly float[] Hours = { 6.0f, 12.0f, 18.0f, 24.0f };
    private static readonly Vector3 FireColor = new(1.0f, 0.6f, 0.25f);

    private Material _terrainMaterial = null!;
    private Mesh _terrainMesh = null!;
    private SceneObject _boulder = null!, _fire = null!;

    private int _seed = 1;
    private float _phase = 0.35f;                  // 0 = miezul nopții, 0.25 = răsărit, 0.5 = amiază, 0.75 = apus
    private Ramp? _hourRamp;

    private bool _fireOn = true;
    private float _fireIntensity = 1.0f;           // 0..1, tweenuită
    private Ramp? _fireRamp;
    private Vector3 _firePosition;

    public override string Name => "teren";

    public override IEnumerable<string> ActionNames => new[] { NextHour, NewTerrain, ToggleFire };

    public override string Status
    {
        get
        {
            float hour = _phase * 24.0f;
            int h = (int)hour % 24;
            int m = (int)((hour - MathF.Floor(hour)) * 60.0f);
            float elevation = MathHelper.RadiansToDegrees(MathF.Asin(Math.Clamp(DayNight.Elevation(_phase), -1.0f, 1.0f)));
            return $"ora {h:00}:{m:00} | soare {elevation:0}° | foc {(_fireOn ? "aprins" : "stins")} | seed {_seed}";
        }
    }

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 20.0f, 38.0f);
        CameraTarget = new Vector3(0.0f, 2.0f, 0.0f);

        input.Bind(NextHour, Keys.Y);
        input.Bind(NewTerrain, Keys.U);
        input.Bind(ToggleFire, Keys.L);

        _terrainMaterial = AddMaterial("teren", "terrain.vert", "terrain.frag")
            .Param("uWaterLevel", 0.0f, 6.0f, 2.0f)
            .Param("uSnowLevel", 2.0f, 9.0f, 5.5f)
            .Param("uRockSlope", 0.3f, 0.95f, 0.7f);

        _terrainMesh = AddMesh(Shapes.HeightField(TerrainSize, TerrainCells, Height));
        Mesh boulderMesh = AddMesh(Shapes.Sphere(1.0f, 24, 12));
        Mesh fireMesh = AddMesh(Shapes.Sphere(0.15f, 16, 8));

        AddObject("teren", _terrainMesh, _terrainMaterial);

       
        _boulder = AddObject("stâncă", boulderMesh, _terrainMaterial);
        _boulder.Transform.Scale = new Vector3(1.6f, 0.8f, 1.0f);
        _boulder.Transform.Rotation = new Vector3(0.0f, 30.0f, 0.0f);

        
        _fire = AddObject("foc", fireMesh);
        _fire.ShowNormals = false;

        PlaceObjects();
    }

   
    private float Height(float x, float z)
    {
        float n = Fbm(x * Frequency, z * Frequency, _seed);
        return Amplitude * Math.Clamp((n - 0.25f) / 0.5f, 0.0f, 1.0f);
    }

    private static float Hash(int x, int z, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + z * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / (float)0x7fffffff;     
        }
    }

    private static float ValueNoise(float x, float z, int seed)
    {
        int xi = (int)MathF.Floor(x), zi = (int)MathF.Floor(z);
        float fx = x - xi, fz = z - zi;
        float sx = fx * fx * (3.0f - 2.0f * fx);              
        float sz = fz * fz * (3.0f - 2.0f * fz);

        float a = Hash(xi, zi, seed), b = Hash(xi + 1, zi, seed);
        float c = Hash(xi, zi + 1, seed), d = Hash(xi + 1, zi + 1, seed);
        return Easing.Lerp(Easing.Lerp(a, b, sx), Easing.Lerp(c, d, sx), sz);
    }

    
    private static float Fbm(float x, float z, int seed)
    {
        float sum = 0.0f, amplitude = 0.5f, frequency = 1.0f, norm = 0.0f;
        for (int i = 0; i < 5; i++)
        {
            sum += amplitude * ValueNoise(x * frequency, z * frequency, seed + i);
            norm += amplitude;
            amplitude *= 0.5f;
            frequency *= 2.0f;
        }
        return sum / norm;
    }

   
    private Vector2 FindDryLand()
    {
        for (int r = 0; r < 15; r++)
        {
            for (int k = 0; k < 16; k++)
            {
                float angle = k * MathHelper.TwoPi / 16.0f;
                float x = r * MathF.Cos(angle), z = r * MathF.Sin(angle);
                float h = Height(x, z);
                if (h > 2.8f && h < 5.0f) return new Vector2(x, z);
            }
        }
        return Vector2.Zero;
    }

   
    private void PlaceObjects()
    {
        Vector2 p = FindDryLand();
        _firePosition = new Vector3(p.X, Height(p.X, p.Y) + 1.5f, p.Y);
        _fire.Transform.Position = _firePosition;

        float bx = p.X + 2.5f, bz = p.Y + 1.0f;
        _boulder.Transform.Position = new Vector3(bx, Height(bx, bz) + 0.3f, bz);
    }

    

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(NextHour)) StartHourTween();

        if (input.WasPressed(NewTerrain))
        {
            _seed++;
            _terrainMesh = ReplaceMesh(_terrainMesh, Shapes.HeightField(TerrainSize, TerrainCells, Height));
            PlaceObjects();
            ConsolePanel.PrintMessage($"teren nou (seed {_seed})");
        }

        if (input.WasPressed(ToggleFire))
        {
            _fireOn = !_fireOn;
            _fireRamp = new Ramp(_fireIntensity, _fireOn ? 1.0f : 0.0f, FireTweenSeconds, Easing.EaseInOut);
            ConsolePanel.PrintMessage($"focul: {(_fireOn ? "se aprinde" : "se stinge")}");
        }

        if (_hourRamp != null)
        {
            _hourRamp.Update(dt);
            _phase = _hourRamp.Value;
            if (_hourRamp.Done)
            {
                _phase -= MathF.Floor(_phase);                  
                _hourRamp = null;
            }
        }
        else
        {
            _phase += dt / DayLength;
            _phase -= MathF.Floor(_phase);
        }

        if (_fireRamp != null)
        {
            _fireRamp.Update(dt);
            _fireIntensity = _fireRamp.Value;
            if (_fireRamp.Done) _fireRamp = null;
        }

        Color4 sky = DayNight.Sky(_phase);
        GL.ClearColor(sky.R, sky.G, sky.B, 1.0f);

        _fire.Tint = new Color4(FireColor.X * _fireIntensity, FireColor.Y * _fireIntensity, FireColor.Z * _fireIntensity, 1.0f);
    }

   
    private void StartHourTween()
    {
        float hour = _phase * 24.0f;
        float target = Hours[^1];
        foreach (float h in Hours)
        {
            if (h > hour + 0.01f)
            {
                target = h;
                break;
            }
        }
        _hourRamp = new Ramp(_phase, target / 24.0f, HourTweenSeconds, Easing.EaseInOut);
        ConsolePanel.PrintMessage($"trecere la ora {target % 24.0f:0}:00");
    }

   
    public override void SetFrameUniforms(UniformSet frame)
    {
        frame.Set("uSunDir", DayNight.ToSun(_phase));
        frame.Set("uSunColor", DayNight.SunColor(_phase));
        frame.Set("uSkyColor", DayNight.Ambient(_phase));

        frame.Set("uLampPos", _firePosition);
        frame.Set("uLampColor", FireColor * (FireMax * _fireIntensity));
        frame.Set("uLampAtt", new Vector3(1.0f, 0.09f, 0.032f));
    }

    public override IEnumerable<string> Describe()
    {
        float hour = _phase * 24.0f;
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Ora            : {hour:0.0}  (faza {_phase:0.000}, zi = {DayLength:0} s)";
        yield return $"Soarele        : elevația {DayNight.Elevation(_phase):0.00}, ziua {DayNight.DayFactor(_phase):0.00}";
        yield return $"Focul          : {(_fireOn ? "aprins" : "stins")}, intensitate {_fireIntensity:0.00}, poziția ({_firePosition.X:0.0}, {_firePosition.Y:0.0}, {_firePosition.Z:0.0})";
        yield return $"Terenul        : {TerrainCells} × {TerrainCells} celule, seed {_seed}, {_terrainMesh.VertexCount} vârfuri";
    }

    private sealed class Ramp
    {
        private readonly float _from, _to, _duration;
        private readonly EasingFunction _easing;
        private float _elapsed;

        public Ramp(float from, float to, float duration, EasingFunction easing)
        {
            _from = from;
            _to = to;
            _duration = duration;
            _easing = easing;
        }

        public bool Done => _elapsed >= _duration;

        public float Value => Easing.Lerp(_from, _to, _easing(Math.Clamp(_elapsed / _duration, 0.0f, 1.0f)));

        public void Update(float dt) => _elapsed += dt;
    }
}