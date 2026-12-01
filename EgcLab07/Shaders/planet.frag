#version 330 core

// Tema 07, varianta C: planeta. Tot desenul se calculeaza aici, din pozitia punctului pe sfera.
// Pasul 2: zgomot 3D (value noise + fbm) = "inaltimea" terenului.
// Pasul 3: din inaltime rezulta culoarea: ocean sub uSeaLevel, apoi plaja, campie, padure, munte, zapada.
// Pasul 4: calote de gheata la poli, peste latitudinea uIceLatitude, cu margine neregulata (zgomot).
// Pasul 5: nori = un al doilea zgomot, care se misca in timp (uTime); uClouds = cat de vizibili sunt (0..1).
// Pasul 7 (bonus): atmosfera albastruie la marginea planetei (efect Fresnel), uAtmosphere.

in vec3 vColor;       // griul umbririi, de la vertex shader
in vec2 vUV;
in vec3 vLocalPos;    // pozitia punctului in object space (o sfera cu raza 1)
in vec3 vViewNormal;  // normala in spatiul camerei (z > 0 = fata de camera)

uniform bool uShowUV;
uniform float uTime;      // timpul de joc, in secunde (se opreste in pauza)
uniform vec3 uSeed;       // "samanta" zgomotului: o alta valoare = alta planeta
uniform float uScale;     // cat de maruntele sunt continentele (frecventa zgomotului)
uniform float uSeaLevel;  // nivelul marii, in aceeasi scara cu inaltimea (0.2 .. 0.8)
uniform float uAtmosphere; // intensitatea atmosferei (0 = fara)
uniform float uClouds;    // 0 = fara nori, 1 = nori deplini (la pasul 6 il animam cu un Tween)
uniform float uIceLatitude;  // |y| de la care incepe gheata (0 = ecuator, 1 = pol); peste 1 nu exista gheata

out vec4 FragColor;

// Un numar pseudo-aleator in [0, 1), acelasi de fiecare data pentru acelasi punct 3D.
float hash(vec3 p)
{
    return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453);
}

// Zgomot 3D: 8 colturi in loc de 4. Interpolam pe x, apoi pe y, apoi pe z.
float valueNoise3(vec3 p)
{
    vec3 i = floor(p);
    vec3 f = fract(p);
    vec3 u = f * f * (3.0 - 2.0 * f);        // aceeasi curba ca EaseInOut

    float a = hash(i);
    float b = hash(i + vec3(1.0, 0.0, 0.0));
    float c = hash(i + vec3(0.0, 1.0, 0.0));
    float d = hash(i + vec3(1.0, 1.0, 0.0));
    float e = hash(i + vec3(0.0, 0.0, 1.0));
    float g = hash(i + vec3(1.0, 0.0, 1.0));
    float h = hash(i + vec3(0.0, 1.0, 1.0));
    float k = hash(i + vec3(1.0, 1.0, 1.0));

    float z0 = mix(mix(a, b, u.x), mix(c, d, u.x), u.y);   // fata din spate (z = 0)
    float z1 = mix(mix(e, g, u.x), mix(h, k, u.x), u.y);   // fata din fata (z = 1)
    return mix(z0, z1, u.z);
}

// fbm: 5 straturi de zgomot, fiecare de doua ori mai fin si de doua ori mai slab.
float fbm(vec3 p)
{
    float sum = 0.0;
    float amplitude = 0.5;
    for (int i = 0; i < 5; i++)
    {
        sum += amplitude * valueNoise3(p);
        p *= 2.0;
        amplitude *= 0.5;
    }
    return sum;
}

// Culoarea terenului dupa inaltime. t = cat de sus suntem pe uscat: 0 = la tarm, 1 = varful cel mai inalt.
vec3 landColor(float t)
{
    vec3 beach    = vec3(0.86, 0.80, 0.55);
    vec3 plain    = vec3(0.45, 0.65, 0.25);
    vec3 forest   = vec3(0.10, 0.38, 0.15);
    vec3 mountain = vec3(0.45, 0.40, 0.36);
    vec3 snow     = vec3(0.96, 0.97, 1.00);

    // Fiecare strat inlocuieste lin stratul de dedesubt, cand t trece de un prag (smoothstep).
    vec3 c = beach;
    c = mix(c, plain,    smoothstep(0.03, 0.08, t));
    c = mix(c, forest,   smoothstep(0.20, 0.30, t));
    c = mix(c, mountain, smoothstep(0.45, 0.55, t));
    c = mix(c, snow,     smoothstep(0.70, 0.80, t));
    return c;
}

// Culoarea oceanului: mai deschisa langa tarm, mai inchisa in larg.
vec3 seaColor(float height)
{
    vec3 deep    = vec3(0.02, 0.10, 0.30);
    vec3 shallow = vec3(0.10, 0.45, 0.65);
    float depth = clamp((uSeaLevel - height) / 0.25, 0.0, 1.0);   // 0 la tarm, 1 in larg
    return mix(shallow, deep, depth);
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec3 dir = normalize(vLocalPos);              // directia punctului pe sfera
    float height = fbm(dir * uScale + uSeed);     // inaltimea terenului, aproximativ in [0.1, 0.9]

    // t: inaltimea pe uscat, adusa in [0, 1] (0 = nivelul marii, 1 = cel mai inalt punct posibil).
    float t = clamp((height - uSeaLevel) / (1.0 - uSeaLevel), 0.0, 1.0);

    // Tarmul: trecere neteda (de un pixel) intre mare si uscat, cu fwidth.
    float w = fwidth(height);
    float isLand = smoothstep(uSeaLevel - w, uSeaLevel + w, height);

    vec3 color = mix(seaColor(height), landColor(t), isLand);

    // Calotele de gheata: latitudinea punctului este |y| (0 la ecuator, 1 la poli).
    // Pragul nu este constant: il deformam cu un alt zgomot, ca marginea gheții sa fie neregulata.
    float latitude = abs(dir.y);
    float edgeNoise = fbm(dir * uScale * 2.0 + uSeed + vec3(11.3));          // alt strat de zgomot
    float threshold = uIceLatitude + (edgeNoise - 0.5) * 0.35;
    float edge = latitude - threshold;                                        // > 0 = in calota
    float iceMask = smoothstep(-max(fwidth(edge), 0.0001), max(fwidth(edge), 0.0001), edge);
    color = mix(color, vec3(0.93, 0.97, 1.0), iceMask);                       // gheata peste ocean si uscat

    // Norii: un al doilea zgomot, deplasat in timp. Fiind in spatiul obiectului, se rotesc odata cu planeta;
    // in plus se deplaseaza usor pe directia x, deci "curg" fata de continente.
    vec3 cloudPos = dir * uScale * 1.7 + vec3(uTime * 0.04, 0.0, uTime * 0.02) + vec3(5.2, 1.3, 9.7);
    float cloudNoise = fbm(cloudPos);
    float cloudMask = smoothstep(0.48, 0.70, cloudNoise) * uClouds;           // zonele mai "inalte" ale zgomotului = nori
    color = mix(color, vec3(1.0), cloudMask * 0.9);                           // norii albi peste tot ce e dedesubt
    color *= vColor;                                                          // umbrirea sferei (gri de la vertex shader)

    // Atmosfera (bonus): la margine, normala este aproape perpendiculara pe directia spre camera
    // (n.z ~ 0), iar in centru ea priveste spre camera (n.z ~ 1). Lumina albastra creste spre margine.
    float facing = clamp(normalize(vViewNormal).z, 0.0, 1.0);
    float rim = pow(1.0 - facing, 3.0);
    color += vec3(0.25, 0.55, 1.0) * rim * uAtmosphere;

    FragColor = vec4(color, 1.0);
}
