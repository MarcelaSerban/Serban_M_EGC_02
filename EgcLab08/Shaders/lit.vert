#version 330 core

// Iluminarea GOURAUD (sectiunea 5.1): lumina se calculeaza in VERTEX shader, o data pentru
// fiecare varf. Rasterizarea interpoleaza apoi CULOAREA rezultata intre cele trei varfuri.
// Toti vectorii sunt in WORLD SPACE (sectiunea 4.4).

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aColor;
layout (location = 2) in vec2 aUV;
layout (location = 3) in vec3 aNormal;   // NOU: normala varfului, in object space

uniform mat4 uModel;          // object space -> world space (pozitiile)
uniform mat4 uView;
uniform mat4 uProjection;
uniform mat3 uNormalMatrix;   // NOU: object space -> world space (normalele), TODO 8.2
uniform vec4 uTint;           // culoarea obiectului

// Lumina si privitorul (uniformele cadrului, in world space)
uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;

// Materialul (parametri reglabili cu sagetile)
uniform float uKa;          // cat din culoare se vede si fara lumina directa (ambientala)
uniform float uKd;          // intensitatea componentei difuze
uniform float uKs;          // intensitatea reflexiei (speculara)
uniform float uShininess;   // exponentul reflexiei: mare = pata mica si "lucioasa"

out vec3 vColor;   // culoarea LUMINATA a varfului; se interpoleaza

void main()
{
    vec3 P = vec3(uModel * vec4(aPosition, 1.0));   // pozitia varfului in world space
    vec3 N = normalize(uNormalMatrix * aNormal);    // normala in world space, de lungime 1
    vec3 base = aColor * uTint.rgb;                 // culoarea proprie a suprafetei

    // TODO 8.1: componenta ambientala si componenta difuza (Lambert), sectiunea 4.2
    // L = directia spre lumina, de lungime 1 (din punctul P spre sursa de lumina).
    vec3 L = normalize(uLightPos - P);
    // Lambert: lumina cade cel mai puternic cand suprafata este perpendiculara pe raze (N = L, dot = 1)
    // si deloc cand este "de-o parte" (dot <= 0): max(..., 0.0) taie valorile negative.
    float diffuse = max(dot(N, L), 0.0);
    // 8.1 Raspuns: fara max, partea din umbra ar avea lumina NEGATIVA (ar scadea culoarea sub cea ambientala).
    // Cu L = normalize(P - uLightPos), L arata dinspre lumina: se lumineaza partea opusa lampii (lumina pe dos).
    // ambientala (se vede si fara lumina directa) + difuza (depinde de unghiul dintre N si L).
    vec3 color = uKa * base + uKd * diffuse * base * uLightColor;

    // TODO 8.3: componenta speculara (Phong), sectiunea 4.3
    // V = directia spre privitor; R = directia in care s-ar reflecta raza de lumina (oglinda).
    vec3 V = normalize(uViewPos - P);
    vec3 R = reflect(-L, N);              // reflect cere raza INCIDENTA (de la lumina spre suprafata) = -L
    // Pata de lumina apare cand privitorul este aproape de directia reflexiei (dot(R, V) ~ 1);
    // exponentul uShininess o face mica si "lucioasa" cand este mare. Fara lumina difuza
    // (suprafata intoarsa de la lumina) nu exista nici reflexie.
    float specular = diffuse > 0.0 ? pow(max(dot(R, V), 0.0), uShininess) : 0.0;
    color += uKs * specular * uLightColor;
    // 8.3 Raspuns: la Gouraud lumina se calculeaza doar in varfuri, apoi se interpoleaza culoarea.
    // La 8x4 fete pata speculara e ingusta; daca nu pica pe un varf, varfurile au specular ~0
    // si pata dispare, chiar daca lumina e in fata sferei.

    vColor = color;
    gl_Position = uProjection * uView * vec4(P, 1.0);
}
