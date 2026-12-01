
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;


public sealed class HealthModel
{
    const float FlashK = 6f;            // flash *= exp(-k*dt); timp de înjumătățire = ln2/k ≈ 0.115 s
    const float HitDamage = 0.20f;      // scăderea din viață la o lovitură
    const float ShieldFactor = 0.40f;   // cu scut, lovitura face 40% din rău
    const float HealAmount = 0.15f;
    const float BarTime = 0.35f;        // durata golirii barei (EaseOut)
    const float TrailDelay = 0.60f;     // cât rămâne urma pe loc
    const float TrailTime = 0.50f;      // durata dispariției urmei
    const float ShieldTime = 0.40f;     // pornirea / oprirea scutului (EaseInOut)

    public float Health { get; private set; } = 1f;     // ținta, 0..1
    public bool ShieldOn { get; private set; }
    public float Flash { get; private set; }             // -> bară: uFlash
    public float ShieldFlash { get; private set; }       // -> scut: uFlash

    public float Displayed => _display.Scalar;                          // -> uHealth
    public float Trail => MathF.Max(_trail.Scalar, _display.Scalar);    // -> uTrail (urma nu intră sub bară)
    public float ShieldAmount => _shield.Scalar;                        // -> scut: uAmount

    // Tween.Float păstrează easing-ul dat la creare; GoTo pornește din valoarea curentă.
    readonly Tween _display = Tween.Float(1f, 1f, BarTime, Easing.EaseOut);
    readonly Tween _trail = Tween.Float(1f, 1f, TrailTime, Easing.EaseInOut);
    readonly Tween _shield = Tween.Float(0f, 0f, ShieldTime, Easing.EaseInOut);
    float _trailDelay;

    public void Hit()
    {
        float damage = HitDamage * (ShieldOn ? ShieldFactor : 1f);
        Health = MathF.Max(0f, Health - damage);

        // urma pornește de unde era bara înainte de lovitură
        SnapTrail(MathF.Max(_trail.Scalar, _display.Scalar));
        _trailDelay = TrailDelay;

        _display.GoTo(Health, BarTime);
        Flash = 1f;
        if (ShieldOn) ShieldFlash = 1f;
    }

    public void Heal()
    {
        Health = MathF.Min(1f, Health + HealAmount);
        _display.GoTo(Health, BarTime);
    }

    public void Reset()
    {
        Health = 1f;
        _display.GoTo(1f, BarTime);
        SnapTrail(1f);
        _trailDelay = 0f;
    }

    public void ToggleShield()
    {
        ShieldOn = !ShieldOn;
        _shield.GoTo(ShieldOn ? 1f : 0f, ShieldTime);
    }

    
    public void Update(float dt)
    {
        // exp(-k·a) · exp(-k·b) = exp(-k·(a+b)): rezultatul nu depinde de numărul de cadre pe secundă
        float decay = MathF.Exp(-FlashK * dt);
        Flash *= decay;
        ShieldFlash *= decay;

        _display.Update(dt);
        _shield.Update(dt);

        if (_trailDelay > 0f)
        {
            _trailDelay -= dt;
            if (_trailDelay <= 0f) _trail.GoTo(Health, TrailTime);
        }
        _trail.Update(dt);
    }

    public string Describe() =>
        $"viață = {Health:F2}   afișată = {Displayed:F2}   urmă = {Trail:F2}   scut = {(ShieldOn ? "ON" : "OFF")} ({ShieldAmount:F2})";

    // Fixează urma la o valoare (From = To => Value = From, oricare ar fi progresul).
    void SnapTrail(float value)
    {
        _trail.From = new Vector3(value, 0f, 0f);
        _trail.To = new Vector3(value, 0f, 0f);
        _trail.Restart();
    }
}


public sealed class BaraDeViataSiScutul : Scene
{
    const string ActionHit = "lovitură (scade viața)";
    const string ActionHeal = "vindecare (crește viața)";
    const string ActionShield = "scut pornit / oprit";
    const string ActionReset = "viață: reînnoire";

    readonly HealthModel _model = new();
    Material _bar = null!, _shieldMat = null!;
    SceneObject _shieldObj = null!;

    public override string Name => "bara de viață și scutul";

    public override IEnumerable<string> ActionNames => new[] { ActionHit, ActionHeal, ActionShield, ActionReset };

    public override string Status =>
        $"viață {_model.Health * 100f:0}% | scut {(_model.ShieldOn ? "ON" : "OFF")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 3.0f, 9.0f);
        CameraTarget = new Vector3(0.0f, 2.0f, 0.0f);

        input.Bind(ActionHit, Keys.Z);
        input.Bind(ActionHeal, Keys.X);
        input.Bind(ActionShield, Keys.Space);
        input.Bind(ActionReset, Keys.Enter);

        Mesh grid = AddMesh(Shapes.Grid(10, 1.0f, new Color4(0.30f, 0.33f, 0.38f, 1.0f)));
        Mesh cube = AddMesh(Shapes.Cube());
        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.2f, 48, 24));
        Mesh quad = AddMesh(Shapes.Quad(4.0f, 0.5f));   // lățime / înălțime = 8

       
        _bar = AddMaterial("bară", "procedural.vert", "healthbar.frag")
            .Param("uSegments", 2, 20, 10)
            .Param("uCorner", 0.05f, 0.5f, 0.3f)
            .Param("uPulseSpeed", 0.5f, 4.0f, 1.5f);
        _bar.Transparent = true;   // în afara dreptunghiului rotunjit alfa = 0
        _bar.Uniforms.Set("uAspect", 8.0f);
        _bar.Uniforms.Set("uColorLow", new Vector3(0.85f, 0.15f, 0.12f));
        _bar.Uniforms.Set("uColorMid", new Vector3(0.95f, 0.80f, 0.15f));
        _bar.Uniforms.Set("uColorHigh", new Vector3(0.20f, 0.80f, 0.30f));
        _bar.Uniforms.Set("uHealth", 1.0f);
        _bar.Uniforms.Set("uTrail", 1.0f);
        _bar.Uniforms.Set("uFlash", 0.0f);

        _shieldMat = AddMaterial("scut", "procedural.vert", "shield.frag")
            .Param("uBands", 2.0f, 24.0f, 8.0f)
            .Param("uSpeed", 0.0f, 2.0f, 0.3f);
        _shieldMat.Transparent = true;
        _shieldMat.Uniforms.Set("uBase", 0.10f);
        _shieldMat.Uniforms.Set("uBandStrength", 0.45f);
        _shieldMat.Uniforms.Set("uColor", new Vector3(0.30f, 0.70f, 1.00f));
        _shieldMat.Uniforms.Set("uAmount", 0.0f);
        _shieldMat.Uniforms.Set("uFlash", 0.0f);

        
        AddObject("podea", grid);

        SceneObject hero = AddObject("personaj", null);
        hero.Transform.Position = new Vector3(0.0f, 1.0f, 0.0f);

        SceneObject body = AddObject("cub", cube, hero);
        body.Spin = new Vector3(0.0f, 25.0f, 0.0f);

        SceneObject barObj = AddObject("bară", quad, _bar);
        barObj.Parent = hero;
        barObj.Transform.Position = new Vector3(0.0f, 2.2f, 0.0f);   // deasupra personajului

        _shieldObj = AddObject("scut", sphere, _shieldMat);
        _shieldObj.Parent = hero;
        _shieldObj.Visible = false;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(ActionHit))
        {
            _model.Hit();
            ConsolePanel.PrintMessage($"lovitură: viața țintă = {_model.Health:F2}{(_model.ShieldOn ? " (scut)" : "")}");
        }
        if (input.WasPressed(ActionHeal))
        {
            _model.Heal();
            ConsolePanel.PrintMessage($"vindecare: viața țintă = {_model.Health:F2}");
        }
        if (input.WasPressed(ActionShield))
        {
            _model.ToggleShield();
            ConsolePanel.PrintMessage($"scut: {(_model.ShieldOn ? "pornit" : "oprit")}");
        }
        if (input.WasPressed(ActionReset))
        {
            _model.Reset();
            ConsolePanel.PrintMessage("viață reînnoită");
        }

        _model.Update(dt);

        
        _bar.Uniforms.Set("uHealth", _model.Displayed);
        _bar.Uniforms.Set("uTrail", _model.Trail);
        _bar.Uniforms.Set("uFlash", _model.Flash);

        _shieldMat.Uniforms.Set("uAmount", _model.ShieldAmount);
        _shieldMat.Uniforms.Set("uFlash", _model.ShieldFlash);

        
        _shieldObj.Visible = _model.ShieldAmount > 0.001f;
        _shieldObj.Transform.Scale = new Vector3(0.8f + 0.2f * _model.ShieldAmount);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return _model.Describe();
    }
}