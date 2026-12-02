#version 330 core

// Tema 8, varianta A: scena de noapte. Blinn-Phong calculat pe FRAGMENT, cu mai multe lumini:
//   luna     = lumina directionala (aceeasi directie peste tot, fara atenuare), slaba si albastruie;
//   felinare = 3 lumini punctiforme, cu atenuare, care palpaie usor (fiecare in alt ritm);
//   lanterna = lumina spot, din pozitia camerei spre tinta ei, cu margine neteda.
// Vertex shaderul este phong.vert (trimite vWorldPos si vNormal calculata cu uNormalMatrix).

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uViewPos;
uniform float uTime;

uniform float uAmbientLevel;

uniform vec3 uMoonDir;          // directia in care MERGE lumina lunii
uniform float uMoonStrength;

#define LAMPS 3
uniform vec3 uLampPos[LAMPS];
uniform float uLampPower[LAMPS];   // 0 = stins, 1 = aprins (animat cu Tween din C#)
uniform vec3 uLampColor;
uniform float uLampBrightness;

uniform vec3 uSpotPos;
uniform vec3 uSpotDir;
uniform float uSpotPower;
uniform float uSpotAngle;          // grade: jumatatea deschiderii conului

uniform float uKs;                 // materialul: cat de lucios e
uniform float uShininess;
uniform vec3 uEmission;            // lumina proprie (ferestrele luminate)

out vec4 FragColor;

// Contributia unei lumini: L = directia SPRE lumina, light = culoarea * intensitatea ei.
vec3 shade(vec3 N, vec3 V, vec3 L, vec3 light)
{
    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        vec3 H = normalize(L + V);                     // Blinn-Phong
        specular = pow(max(dot(N, H), 0.0), uShininess);
    }
    return (diffuse * vBase + uKs * specular) * light;
}

void main()
{
    vec3 N = normalize(vNormal);                       // interpolata: o readucem la lungimea 1
    vec3 V = normalize(uViewPos - vWorldPos);

    // Ambientala: lumina slaba, albastruie, de pretutindeni; nu se atenueaza.
    vec3 color = vec3(0.08, 0.10, 0.18) * uAmbientLevel * vBase;

    // Luna.
    color += shade(N, V, normalize(-uMoonDir), vec3(0.45, 0.55, 0.9) * uMoonStrength);

    // Felinarele.
    for (int i = 0; i < LAMPS; i++)
    {
        vec3 toLamp = uLampPos[i] - vWorldPos;
        float d = length(toLamp);
        float attenuation = 1.0 / (1.0 + 0.35 * d + 0.12 * d * d);
        float flicker = 1.0 + 0.05 * sin(uTime * (5.0 + 2.3 * float(i)) + 1.7 * float(i));
        color += shade(N, V, toLamp / d, uLampColor * (3.5 * uLampBrightness * uLampPower[i] * flicker * attenuation));
    }

    // Lanterna: doar in interiorul conului; marginea conului e neteda (smoothstep).
    vec3 toSpot = uSpotPos - vWorldPos;
    float ds = length(toSpot);
    vec3 Ls = toSpot / ds;
    float cosTheta = dot(-Ls, normalize(uSpotDir));
    float cosOuter = cos(radians(uSpotAngle));
    float cosInner = cos(radians(uSpotAngle * 0.75));
    float cone = smoothstep(cosOuter, cosInner, cosTheta);
    color += shade(N, V, Ls, vec3(1.0, 0.96, 0.88) * (uSpotPower * cone * 3.0 / (1.0 + 0.02 * ds * ds)));

    color += uEmission;                                // ferestrele luminate

    FragColor = vec4(color, 1.0);
}
