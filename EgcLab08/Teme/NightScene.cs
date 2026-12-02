// Varianta A: noaptea
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema 08, varianta A: o piateta noaptea, cu trei feluri de lumina (shaderul noapte.frag):
///   - luna: lumina directionala, slaba si albastruie (uMoonDir);
///   - 3 felinare: lumini punctiforme cu atenuare (tablouri de uniforme uLampPos[], uLampPower[]);
///     tastele 1, 2, 3 le aprind / sting lin (Tween pe intensitate); palpaie usor (in shader);
///   - lanterna: lumina spot din pozitia camerei spre tinta ei; Space o aprinde / stinge lin.
/// Obiectele sunt scalate neuniform (casele, coroanele copacilor), deci folosesc uNormalMatrix.
/// Ferestrele unor case sunt luminate (uniforma de emisie uEmission).
/// Parametri cu sagetile: uMoonStrength, uAmbientLevel, uLampBrightness, uSpotAngle.
/// </summary>
public sealed class NightScene : Scene
{
    private const int Lamps = 3;
    private static readonly string[] LampActions =
    {
        "felinarul 1: aprins / stins", "felinarul 2: aprins / stins", "felinarul 3: aprins / stins",
    };
    private const string FlashAction = "lanterna: aprinsa / stinsa";

    // Parametrii reglabili stau pe materialul "noapte"; ceilalti ii primesc valorile in fiecare cadru.
    private static readonly string[] SharedParams = { "uAmbientLevel", "uMoonStrength", "uLampBrightness", "uSpotAngle" };

    private readonly List<Material> _all = new();
    private Material _ground = null!, _wall = null!, _leaf = null!, _gold = null!, _glow = null!, _post = null!;

    private readonly Vector3[] _lampPos =
    {
        new(-4.2f, 1.9f, 0.7f), new(0.0f, 1.9f, 1.6f), new(4.2f, 1.9f, 0.7f),
    };
    private readonly Tween[] _lampTween = new Tween[Lamps];
    private readonly bool[] _lampOn = { true, true, true };
    private readonly SceneObject[] _bulbs = new SceneObject[Lamps];

    private Tween _flashTween = null!;
    private bool _flashOn = true;

    // Lumina cade in aceasta directie (spre jos, inapoi): luna e sus, in dreapta, in fata scenei.
    private static readonly Vector3 MoonDirection = Vector3.Normalize(new Vector3(-0.35f, -0.75f, -0.45f));
    private static readonly Vector3 LampColor = new(1.0f, 0.75f, 0.42f);

    public override string Name => "noapte";

    public override IEnumerable<string> ActionNames => LampActions.Append(FlashAction);

    public override string Status =>
        $"felinare {(_lampOn[0] ? "1" : "-")}{(_lampOn[1] ? "2" : "-")}{(_lampOn[2] ? "3" : "-")} | lanterna {(_flashOn ? "da" : "nu")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 3.2f, 9.0f);
        CameraTarget = new Vector3(0.0f, 1.2f, 0.0f);

        input.Bind(LampActions[0], Keys.D1);
        input.Bind(LampActions[1], Keys.D2);
        input.Bind(LampActions[2], Keys.D3);
        input.Bind(FlashAction, Keys.Space);

        // --- Materialele: acelasi shader, valori diferite (cat de lucios, lumina proprie) -------
        _ground = NewMaterial("noapte", 0.10f, 16.0f, Vector3.Zero)
            .Param("uAmbientLevel", 0.0f, 3.0f, 1.0f)       // lumina ambientala
            .Param("uMoonStrength", 0.0f, 2.0f, 0.5f)       // luna
            .Param("uLampBrightness", 0.0f, 3.0f, 1.0f)     // felinarele
            .Param("uSpotAngle", 8.0f, 60.0f, 22.0f);       // deschiderea lanternei
        _wall = NewMaterial("zid", 0.25f, 24.0f, Vector3.Zero);
        _leaf = NewMaterial("frunze", 0.05f, 8.0f, Vector3.Zero);
        _gold = NewMaterial("inel", 1.2f, 90.0f, Vector3.Zero);
        _post = NewMaterial("stalp", 0.6f, 40.0f, Vector3.Zero);
        _glow = NewMaterial("fereastra", 0.0f, 8.0f, new Vector3(1.0f, 0.78f, 0.4f));   // emisie

        // --- Formele -----------------------------------------------------------------------
        Mesh floor = AddMesh(Shapes.Quad(30.0f, 20.0f));
        Mesh cube = AddMesh(Shapes.Cube());
        Mesh quad = AddMesh(Shapes.Quad(1.0f, 1.0f));
        Mesh trunk = AddMesh(Shapes.Cylinder(0.1f, 0.8f, 12));
        Mesh crown = AddMesh(Shapes.Sphere(0.5f, 24, 12));
        Mesh pole = AddMesh(Shapes.Cylinder(0.04f, 1.9f, 10));
        Mesh bulb = AddMesh(Shapes.Sphere(0.1f, 14, 7));
        Mesh pedestal = AddMesh(Shapes.Cylinder(0.45f, 0.4f, 24));
        Mesh ring = AddMesh(Shapes.Torus(0.32f, 0.08f, 48, 16));

        // --- Podeaua ---------------------------------------------------------------------------
        SceneObject ground = AddObject("pamant", floor, _ground);
        ground.Transform.Rotation = new Vector3(-90, 0, 0);
        ground.Tint = new Color4(0.30f, 0.32f, 0.38f, 1.0f);
        ground.ShowNormals = false;

        // --- Casele: cuburi scalate NEUNIFORM (latime, inaltime, adancime diferite) -----------------
        AddHouse(cube, quad, new Vector3(-3.0f, 0.0f, -1.2f), new Vector3(1.8f, 2.2f, 1.4f),
                 new Color4(0.62f, 0.45f, 0.38f, 1.0f), new[] { true, false, false, true });
        AddHouse(cube, quad, new Vector3(0.0f, 0.0f, -2.2f), new Vector3(1.6f, 1.6f, 1.2f),
                 new Color4(0.55f, 0.58f, 0.66f, 1.0f), new[] { false, true, true, false });
        AddHouse(cube, quad, new Vector3(3.0f, 0.0f, -1.5f), new Vector3(1.4f, 2.8f, 1.4f),
                 new Color4(0.66f, 0.55f, 0.36f, 1.0f), new[] { true, true, false, true });

        // --- Inelul pe soclu -------------------------------------------------------------------
        SceneObject stand = AddObject("soclu", pedestal, _wall);
        stand.Transform.Position = new Vector3(0.0f, 0.2f, 0.6f);
        stand.Tint = new Color4(0.7f, 0.7f, 0.72f, 1.0f);
        SceneObject golden = AddObject("inel", ring, _gold);
        golden.Transform.Position = new Vector3(0.0f, 0.95f, 0.6f);
        golden.Transform.Rotation = new Vector3(90, 0, 0);
        golden.Spin = new Vector3(0, 45, 0);               // se roteste in jurul axei verticale
        golden.Tint = new Color4(1.0f, 0.78f, 0.25f, 1.0f);

        // --- Copacii: trunchi + coroana (sfera scalata neuniform: mai inalta decat lata) ------------
        foreach (Vector3 p in new[] { new Vector3(-5.2f, 0, 0.0f), new Vector3(-1.6f, 0, -0.1f), new Vector3(5.3f, 0, 0.3f) })
        {
            SceneObject t = AddObject("trunchi", trunk, _wall);
            t.Transform.Position = p + new Vector3(0, 0.4f, 0);
            t.Tint = new Color4(0.35f, 0.24f, 0.16f, 1.0f);
            SceneObject c = AddObject("coroana", crown, _leaf);
            c.Transform.Position = p + new Vector3(0, 1.35f, 0);
            c.Transform.Scale = new Vector3(1.3f, 1.7f, 1.3f);
            c.Tint = new Color4(0.12f, 0.45f, 0.2f, 1.0f);
        }

        // --- Stalpii felinarelor si becurile (sfere fara lumina, luminozitatea urmeaza intensitatea) ---
        for (int i = 0; i < Lamps; i++)
        {
            SceneObject s = AddObject($"stalp {i + 1}", pole, _post);
            s.Transform.Position = new Vector3(_lampPos[i].X, 0.95f, _lampPos[i].Z);
            s.Tint = new Color4(0.12f, 0.12f, 0.14f, 1.0f);
            _bulbs[i] = AddObject($"bec {i + 1}", bulb);
            _bulbs[i].Transform.Position = _lampPos[i];
            _bulbs[i].ShowNormals = false;
            _lampTween[i] = Tween.Float(1.0f, 1.0f, 0.8f, Easing.EaseInOut);
        }
        _flashTween = Tween.Float(1.0f, 1.0f, 0.6f, Easing.EaseInOut);

        UploadUniforms();
    }

    /// <summary>O casa: cub scalat neuniform + ferestre (patru pozitii; unele luminate).</summary>
    private void AddHouse(Mesh cube, Mesh quad, Vector3 baseCenter, Vector3 size, Color4 color, bool[] lit)
    {
        SceneObject house = AddObject("casa", cube, _wall);
        house.Transform.Position = baseCenter + new Vector3(0, size.Y / 2.0f, 0);
        house.Transform.Scale = size;                       // scalare neuniforma
        house.Tint = color;

        float z = baseCenter.Z + size.Z / 2.0f + 0.01f;      // putin in fata peretelui
        int k = 0;
        foreach (float fy in new[] { 0.35f, 0.7f })
        {
            foreach (float fx in new[] { -0.25f, 0.25f })
            {
                bool on = lit[k++];
                SceneObject window = AddObject("fereastra", quad, on ? _glow : _wall);
                window.Transform.Position = new Vector3(baseCenter.X + fx * size.X, fy * size.Y, z);
                window.Transform.Scale = new Vector3(0.32f, 0.42f, 1.0f);
                window.Tint = on ? new Color4(1.0f, 0.85f, 0.5f, 1.0f) : new Color4(0.05f, 0.07f, 0.12f, 1.0f);
                window.ShowNormals = false;
            }
        }
    }

    private Material NewMaterial(string name, float ks, float shininess, Vector3 emission)
    {
        Material m = AddMaterial(name, "phong.vert", "noapte.frag");
        m.Uniforms.Set("uKs", ks);
        m.Uniforms.Set("uShininess", shininess);
        m.Uniforms.Set("uEmission", emission);
        _all.Add(m);
        return m;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);   // roteste inelul etc., cu timpul de joc

        for (int i = 0; i < Lamps; i++)
        {
            if (input.WasPressed(LampActions[i]))
            {
                _lampOn[i] = !_lampOn[i];
                _lampTween[i].GoTo(_lampOn[i] ? 1.0f : 0.0f, 0.8f);
                ConsolePanel.PrintMessage($"felinarul {i + 1}: {(_lampOn[i] ? "aprins" : "stins")}");
            }
            _lampTween[i].Update(dt);
        }
        if (input.WasPressed(FlashAction))
        {
            _flashOn = !_flashOn;
            _flashTween.GoTo(_flashOn ? 1.0f : 0.0f, 0.6f);
            ConsolePanel.PrintMessage($"lanterna: {(_flashOn ? "aprinsa" : "stinsa")}");
        }
        _flashTween.Update(dt);

        UploadUniforms();
    }

    /// <summary>Trimite luminile tuturor materialelor (aceleasi valori), apoi luminozitatea becurilor.</summary>
    private void UploadUniforms()
    {
        foreach (string name in SharedParams)
        {
            SetAll(name, _ground.Uniforms.Get<float>(name));
        }
        SetAll("uMoonDir", MoonDirection);
        SetAll("uLampColor", LampColor);
        for (int i = 0; i < Lamps; i++)
        {
            SetAll($"uLampPos[{i}]", _lampPos[i]);
            SetAll($"uLampPower[{i}]", _lampTween[i].Scalar);
        }

        // Lanterna: pleaca din pozitia camerei spre tinta ei.
        SetAll("uSpotPos", Camera.Position);
        SetAll("uSpotDir", Vector3.Normalize(Camera.Target - Camera.Position));
        SetAll("uSpotPower", _flashTween.Scalar);

        for (int i = 0; i < Lamps; i++)
        {
            float p = 0.2f + 0.8f * _lampTween[i].Scalar;
            _bulbs[i].Tint = new Color4(LampColor.X * p, LampColor.Y * p, LampColor.Z * p, 1.0f);
        }
    }

    private void SetAll(string name, float value)
    {
        foreach (Material m in _all) m.Uniforms.Set(name, value);
    }

    private void SetAll(string name, Vector3 value)
    {
        foreach (Material m in _all) m.Uniforms.Set(name, value);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        for (int i = 0; i < Lamps; i++)
        {
            yield return $"Felinarul {i + 1}   : {(_lampOn[i] ? "aprins" : "stins")}, intensitate {_lampTween[i].Scalar:0.00}";
        }
        yield return $"Lanterna       : {(_flashOn ? "aprinsa" : "stinsa")}, intensitate {_flashTween.Scalar:0.00}";
    }
}
