#version 330 core

// Iluminarea PHONG: aceeasi formula ca in lit.vert, calculata pentru fiecare FRAGMENT,
// cu normala interpolata (sectiunea 5.2).

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uAttenuation;   // P6*: (kc, kl, kq); (1, 0, 0) = fara atenuare (tasta G)
uniform bool uBlinn;         // P6*: Blinn-Phong in loc de Phong (tasta B)

uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

void main()
{
    // TODO 8.4: modelul Phong pe fragment (ambientala + difuza + speculara)
    // Aceeasi formula ca in lit.vert, dar pentru fiecare FRAGMENT.
    // Normala vine interpolata din cele 3 varfuri: dupa interpolare nu mai are lungimea 1
    // (media a doi vectori unitari este mai scurta), deci trebuie normalizata din nou.
    vec3 N = normalize(vNormal);
    // 8.4 Raspuns: fara normalize, normala interpolata e mai scurta ca 1 (cel mai mult la mijlocul fetei, la 8x4 fete):
    // lumina difuza mai slaba, sfera pare cu pete, iar pata speculara se strica. normalize o readuce la lungimea 1.
    vec3 L = normalize(uLightPos - vWorldPos);      // directia spre lumina
    vec3 V = normalize(uViewPos - vWorldPos);       // directia spre privitor
    vec3 R = reflect(-L, N);                        // directia reflexiei

    float diffuse = max(dot(N, L), 0.0);
    // TODO 8.6*: Blinn-Phong (uBlinn) si atenuare
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        if (uBlinn)
        {
            vec3 H = normalize(L + V);                                  // vectorul "de la mijloc"
            specular = pow(max(dot(N, H), 0.0), 4.0 * uShininess);      // 4x: unghiul N-H e ~jumatate din R-V
        }
        else
            specular = pow(max(dot(R, V), 0.0), uShininess);
    }

    float d = length(uLightPos - vWorldPos);                            // distanta pana la lumina
    float attenuation = 1.0 / (uAttenuation.x + uAttenuation.y * d + uAttenuation.z * d * d);

    // 8.6 Raspuns: ambientala nu vine de la lampa, ci modeleaza lumina imprastiata peste tot in scena,
    // deci nu depinde de distanta fata de lampa si nu se atenueaza. Altfel zonele departe ar deveni negre.
    vec3 color = uKa * vBase                                            // ambientala (fara atenuare)
               + attenuation * (uKd * diffuse * vBase * uLightColor     // difuza
                              + uKs * specular * uLightColor);          // speculara

    FragColor = vec4(color, 1.0);
}
