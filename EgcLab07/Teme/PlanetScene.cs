// Varianta C: planeta
using OpenTK.Mathematics;

namespace Egc;

/// <summary>
/// Tema 07, varianta C: o planetă desenată în întregime de un fragment shader (planet.frag),
/// pe o sferă simplă. C# calculează doar valori și le trimite ca uniforme.
/// Pasul 1: scena, camera și sfera cu materialul planetei.
/// Pasul 2: zgomotul 3D (planet.frag) – înălțimea terenului; uniformele uScale (float) și uSeed (vec3).
/// Pasul 3: culorile după înălțime (ocean, plajă, câmpie, pădure, munte, zăpadă) și nivelul mării uSeaLevel.
/// Pasul 4: calotele de gheață la poli (uIceLatitude), cu margine neregulată.
/// Pasul 5: norii (al doilea zgomot, în mișcare cu uTime); uniforma uClouds.
/// </summary>
public sealed class PlanetScene : Scene
{
    private Material _planet = null!;

    public override string Name => "planetă";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 0.6f, 4.2f);
        CameraTarget = Vector3.Zero;

        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.0f, 96, 48));

        // Parametri reglabili cu săgețile (planetă.uScale) și uniforme proprii.
        _planet = AddMaterial("planetă", "procedural.vert", "planet.frag")
            .Param("uScale", 0.5f, 8.0f, 2.0f)                   // cât de "mărunte" sunt continentele
            .Param("uSeaLevel", 0.2f, 0.8f, 0.47f)               // nivelul mării: mai mare = mai mult ocean
            .Param("uIceLatitude", 0.3f, 1.05f, 0.82f)           // de la ce latitudine începe gheața (peste 1 = fără gheață)
            .Param("uClouds", 0.0f, 1.0f, 1.0f);                 // cât de vizibili sunt norii (0 = deloc)
        _planet.Uniforms.Set("uSeed", new Vector3(1.7f, 4.2f, 8.1f));   // "sămânța" zgomotului (vec3)

        SceneObject planet = AddObject("planetă", sphere, _planet);
        planet.Spin = new Vector3(0, 12, 0);   // se rotește încet în jurul axei Y
    }
}
