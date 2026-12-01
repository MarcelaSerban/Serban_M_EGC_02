// Varianta C: planeta
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema 07, varianta C: o planetă desenată în întregime de un fragment shader (planet.frag),
/// pe o sferă simplă. C# calculează doar valori și le trimite ca uniforme.
/// Pasul 1: scena, camera și sfera cu materialul planetei.
/// Pasul 2: zgomotul 3D (planet.frag) – înălțimea terenului; uniformele uScale (float) și uSeed (vec3).
/// Pasul 3: culorile după înălțime (ocean, plajă, câmpie, pădure, munte, zăpadă) și nivelul mării uSeaLevel.
/// Pasul 4: calotele de gheață la poli (uIceLatitude), cu margine neregulată.
/// Pasul 5: norii (al doilea zgomot, în mișcare cu uTime); uniforma uClouds.
/// Pasul 7 (bonus): atmosfera albastră la marginea planetei (efect Fresnel, uAtmosphere); vertex shaderul comun
///          trimite acum și vViewNormal.
/// Pasul 6: tranziții Tween pe uniforme: Space ascunde / arată norii (uClouds), G generează o planetă nouă
///          (sămânța uSeed trece lin spre o valoare aleatoare, deci continentele se transformă).
/// </summary>
public sealed class PlanetScene : Scene
{
    private const string ToggleClouds = "planetă: nori";
    private const string NewPlanet = "planetă: planetă nouă";

    private Material _planet = null!;

    // Tween-uri aplicate unor uniforme (laboratorul 6, aplicat în laboratorul 7).
    private Tween _clouds = null!;     // un singur număr (Tween.Float): 1 = nori, 0 = fără nori
    private Tween _seed = null!;       // un vec3: sămânța zgomotului
    private bool _cloudsOn = true;
    private readonly Random _random = new();

    public override string Name => "planetă";

    public override IEnumerable<string> ActionNames => new[] { ToggleClouds, NewPlanet };

    public override string Status => _cloudsOn ? "nori: da" : "nori: nu";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 0.6f, 4.2f);
        CameraTarget = Vector3.Zero;

        input.Bind(ToggleClouds, Keys.Space);
        input.Bind(NewPlanet, Keys.G);

        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.0f, 96, 48));

        // Parametri reglabili cu săgețile (planetă.uScale ...) și uniforme proprii.
        _planet = AddMaterial("planetă", "procedural.vert", "planet.frag")
            .Param("uScale", 0.5f, 8.0f, 2.0f)                   // cât de "mărunte" sunt continentele
            .Param("uSeaLevel", 0.2f, 0.8f, 0.47f)               // nivelul mării: mai mare = mai mult ocean
            .Param("uIceLatitude", 0.3f, 1.05f, 0.82f)           // de la ce latitudine începe gheața (peste 1 = fără gheață)
            .Param("uAtmosphere", 0.0f, 2.0f, 1.0f);             // bonus: cât de intensă e atmosfera albastră de la margine

        // Uniformele animate de tween-uri (nu sunt Param: valoarea lor vine din tween, la fiecare cadru).
        var seed0 = new Vector3(1.7f, 4.2f, 8.1f);
        _seed = new Tween(seed0, seed0, 2.0f, Easing.EaseInOut);
        _clouds = Tween.Float(1.0f, 1.0f, 1.0f, Easing.EaseInOut);
        _planet.Uniforms.Set("uSeed", seed0);
        _planet.Uniforms.Set("uClouds", 1.0f);

        SceneObject planet = AddObject("planetă", sphere, _planet);
        planet.Spin = new Vector3(0, 12, 0);   // se rotește încet în jurul axei Y
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        // Space: norii apar / dispar lin, în 1 s (Tween pe uniforma uClouds).
        if (input.WasPressed(ToggleClouds))
        {
            _cloudsOn = !_cloudsOn;
            _clouds.GoTo(_cloudsOn ? 1.0f : 0.0f, 1.0f);
        }

        // G: planetă nouă. Sămânța zgomotului pleacă din valoarea curentă spre una aleatoare, în 2 s.
        if (input.WasPressed(NewPlanet))
        {
            Vector3 target = new(_random.NextSingle() * 20.0f, _random.NextSingle() * 20.0f, _random.NextSingle() * 20.0f);
            _seed.GoTo(target, 2.0f);
            ConsolePanel.PrintMessage($"planetă nouă: uSeed → ({target.X:0.#}, {target.Y:0.#}, {target.Z:0.#})");
        }

        // Tween-urile merg cu timpul de JOC (dt): în pauză (P) se opresc, iar [ ] le încetinesc / accelerează.
        _clouds.Update(dt);
        _seed.Update(dt);

        // La fiecare cadru copiem valorile tween-urilor în uniformele materialului.
        _planet.Uniforms.Set("uClouds", _clouds.Scalar);
        _planet.Uniforms.Set("uSeed", _seed.Value);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Nori           : {(_cloudsOn ? "da" : "nu")} (uClouds = {_clouds.Scalar:0.##})";
        yield return $"Sămânța (uSeed): ({_seed.Value.X:0.##}, {_seed.Value.Y:0.##}, {_seed.Value.Z:0.##})";
    }
}
