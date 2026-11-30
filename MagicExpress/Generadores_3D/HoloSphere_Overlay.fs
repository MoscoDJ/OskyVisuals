/*{
  "DESCRIPTION": "Esfera 3D deformada por el audio con malla de neon y FONDO NEGRO: ponla ENCIMA de tus videos con mezcla Add/Screen. Graves: deforma/infla, medios: gira, agudos: puntas.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Generator", "3D", "Audio", "Overlay"],
  "INPUTS": [
    {"NAME": "bass",   "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "hue",    "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "drift",  "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "size",   "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.3, "MAX": 2.0},
    {"NAME": "solid",  "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0}
  ]
}*/

float tm;
vec3 hsv(float h, float s, float v) {
  vec3 k = clamp(abs(mod(h * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
  return v * mix(vec3(1.0), k, s);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

vec3 rotP(vec3 p) {
  p.xz *= rot(tm * 0.3 + mid * 1.5);
  p.xy *= rot(tm * 0.17);
  return p;
}
float disp(vec3 p) {
  return sin(p.x * 4.0 + tm * 1.3) * sin(p.y * 4.0 + tm * 0.9) * sin(p.z * 4.0 + tm * 1.1) * (0.08 + bass * 0.35)
       + sin(p.x * 13.0) * sin(p.y * 13.0) * sin(p.z * 13.0) * treble * 0.08;
}
float map(vec3 p) {
  p = rotP(p);
  return (length(p) - 0.9 * size * (1.0 + bass * 0.25) - disp(p)) * 0.6;
}
vec3 calcNormal(vec3 p) {
  vec2 e = vec2(0.002, 0.0);
  return normalize(vec3(map(p + e.xyy) - map(p - e.xyy), map(p + e.yxy) - map(p - e.yxy), map(p + e.yyx) - map(p - e.yyx)));
}

void main() {
  tm = mod(TIME, 1800.0);
  vec2 uv = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
  float hh = hue + TIME * 0.0008 * drift;
  vec3 c1 = hsv(hh, 0.8, 1.0);
  vec3 c2 = hsv(hh + 0.33, 0.8, 1.0);
  vec3 ro = vec3(0.0, 0.0, 3.5);
  vec3 rd = normalize(vec3(uv, -1.6));
  float t = 0.0; bool hit = false; float glow = 0.0;
  for (int i = 0; i < 90; i++) {
    float d = map(ro + rd * t);
    glow += 0.006 / (0.02 + abs(d));
    if (d < 0.001) { hit = true; break; }
    t += d;
    if (t > 7.0) break;
  }
  vec3 col = vec3(0.0);
  if (hit) {
    vec3 p = ro + rd * t;
    vec3 n = calcNormal(p);
    vec3 lp = rotP(p);
    float lat = abs(fract(atan(lp.y, length(lp.xz)) * 5.0) - 0.5);
    float lon = abs(fract(atan(lp.z, lp.x) * 3.82) - 0.5);
    float wire = smoothstep(0.05, 0.0, min(lat, lon));
    float fres = pow(1.0 - max(dot(n, -rd), 0.0), 2.0);
    col = c1 * wire * (1.0 + bass * 2.0) + c2 * fres * (0.8 + treble * 1.5);
    col += c1 * solid * max(dot(n, normalize(vec3(0.5, 0.7, 0.6))), 0.0) * 0.5;
  }
  col += c2 * glow * 0.04 * (0.4 + bass);
  col = col / (1.0 + col * 0.3);
  float a = clamp(max(col.r, max(col.g, col.b)) * 1.5, 0.0, 1.0);
  gl_FragColor = vec4(clamp(col, 0.0, 1.0), a);
}
