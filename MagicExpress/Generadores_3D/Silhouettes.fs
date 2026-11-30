/*{
  "DESCRIPTION": "Siluetas humanas bailando a contraluz con rayos volumetricos y humo. Graves: flash del contraluz y salto, medios: brazos y giro de rayos, agudos: estrobo.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Generator", "Audio"],
  "INPUTS": [
    {"NAME": "bass",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",     "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble",  "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "drift",  "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "hue",     "TYPE": "float", "DEFAULT": 0.95, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "dancers", "TYPE": "float", "DEFAULT": 3.0, "MIN": 1.0, "MAX": 5.0},
    {"NAME": "godrays", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.5},
    {"NAME": "strobe",  "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0}
  ]
}*/

float tm;

vec3 hsv(float h, float s, float v) {
  vec3 k = clamp(abs(mod(h * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
  return v * mix(vec3(1.0), k, s);
}
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
  vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
  return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float fbm(vec2 p) { float v = 0.0, a = 0.5; for (int i = 0; i < 5; i++) { v += a * noise(p); p *= 2.03; a *= 0.5; } return v; }
float sdSeg(vec2 p, vec2 a, vec2 b, float r) { vec2 pa = p - a, ba = b - a; float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0); return length(pa - ba * h) - r; }
vec2 dirA(float a) { return vec2(sin(a), -cos(a)); }

// one dancer, seed changes the choreography
float dancer(vec2 p, float seed, float t) {
  float jump = bass * 0.12 * (0.6 + 0.4 * sin(seed * 3.0));
  float bob = abs(sin(t * 2.0 + seed)) * 0.04;
  p.y -= jump + bob;
  p.x += sin(t * 0.7 + seed) * 0.04;
  float sway = sin(t * 1.0 + seed * 2.0) * 0.15;
  vec2 hip = vec2(sin(t * 2.0 + seed) * 0.03, -0.05);
  vec2 neck = hip + vec2(sway * 0.4, 0.42);
  float d = sdSeg(p, hip, neck, 0.07);                          // torso
  d = min(d, length(p - (neck + vec2(sway * 0.1, 0.13))) - 0.085); // head
  // arms: raised more with mid
  float lift = 1.2 + mid * 1.6;
  vec2 sh = neck - vec2(0.0, 0.04);
  float a1 = lift + sin(t * 3.0 + seed) * 0.8;
  float a2 = -lift + sin(t * 3.0 + seed + 2.0) * 0.8;
  vec2 e1 = sh + dirA(a1 + 3.14159) * 0.2; vec2 h1 = e1 + dirA(a1 + 3.14159 + sin(t * 4.0 + seed) * 0.9) * 0.19;
  vec2 e2 = sh + dirA(a2 + 3.14159) * 0.2; vec2 h2 = e2 + dirA(a2 + 3.14159 - sin(t * 4.0 + seed) * 0.9) * 0.19;
  d = min(d, sdSeg(p, sh, e1, 0.035)); d = min(d, sdSeg(p, e1, h1, 0.03));
  d = min(d, sdSeg(p, sh, e2, 0.035)); d = min(d, sdSeg(p, e2, h2, 0.03));
  // legs
  float l = sin(t * 2.0 + seed) * 0.35;
  vec2 k1 = hip + dirA(0.25 + l) * 0.26; vec2 f1 = k1 + dirA(0.05 + l * 0.3) * 0.26;
  vec2 k2 = hip + dirA(-0.25 + l * 0.6) * 0.26; vec2 f2 = k2 + dirA(-0.05) * 0.26;
  d = min(d, sdSeg(p, hip, k1, 0.045)); d = min(d, sdSeg(p, k1, f1, 0.04));
  d = min(d, sdSeg(p, hip, k2, 0.045)); d = min(d, sdSeg(p, k2, f2, 0.04));
  return d;
}

float gN; float gTT;
float crowd(vec2 du) {
  float dmin = 1e5;
  for (int i = 0; i < 5; i++) {
    float fi = float(i);
    if (fi >= gN) break;
    float x = (fi - (gN - 1.0) * 0.5) * 0.42;
    float sc = 1.0 - abs(fi - (gN - 1.0) * 0.5) * 0.12;
    vec2 p = (du - vec2(x, -0.12)) / sc;
    // bounding box early-out: skip the full body SDF when far away
    vec2 bb = abs(p - vec2(0.0, 0.0)) - vec2(0.62, 0.85);
    if (max(bb.x, bb.y) > 0.05) { dmin = min(dmin, max(max(bb.x, bb.y), 0.05) * sc); continue; }
    dmin = min(dmin, dancer(p, fi * 1.37 + 0.5, gTT * (1.0 + 0.1 * fi)) * sc);
  }
  return dmin;
}
vec2 toDancer(vec2 uv) { return uv * 1.5 - vec2(0.0, 0.09); }

void main() {
  tm = mod(TIME, 1800.0);
  float hh = hue + TIME * 0.0008 * drift;
  vec2 uv = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
  float t = tm;
  gTT = t;
  gN = floor(dancers + 0.5);
  vec3 c1 = hsv(hh, 0.9, 1.0);
  vec3 c2 = hsv(hh + 0.5 + mid * 0.1, 0.8, 1.0);

  // backlight source behind dancers
  vec2 lp = vec2(0.0, 0.12);
  float strobeOn = mix(1.0, step(0.5, fract(t * 14.0)), strobe * smoothstep(0.4, 0.9, treble));
  float power = (0.35 + bass * 1.4) * strobeOn;

  // rotating beams pattern (angular) + smoke
  vec2 dl = uv - lp;
  float ang = atan(dl.y, dl.x);
  float beams = pow(abs(sin(ang * 6.0 + t * 0.4 + mid * 2.0)), 14.0);
  float beams2 = pow(abs(sin(ang * 3.0 - t * 0.25)), 8.0);
  float fall = 1.0 / (1.0 + 6.0 * length(dl));
  float smoke = fbm(uv * 3.0 + vec2(t * 0.1, -t * 0.05));
  vec3 beamCol = (c1 * beams + c2 * beams2 * 0.6);
  vec3 col = beamCol * fall * power * (0.5 + smoke) * 0.6;
  col += c2 * smoke * 0.06;

  // ---- volumetric god rays: march toward the light, blocked by the dancers ----
  float vol = 0.0;
  float decay = 1.0;
  vec2 stepV = (lp - uv) / 36.0;
  vec2 sp = uv;
  for (int i = 0; i < 36; i++) {
    sp += stepV;
    float occ = smoothstep(-0.004, 0.006, crowd(toDancer(sp)));  // 1 = free air, 0 = body
    float src = 0.02 / (0.01 + dot(sp - lp, sp - lp) * 6.0);
    vol += occ * src * decay;
    decay *= 0.955;
  }
  vol /= 36.0;
  col += mix(c1, vec3(1.0), 0.35) * vol * godrays * power * 14.0 * (0.6 + 0.6 * smoke);
  // hot core of the light
  col += mix(c1, vec3(1.0), 0.6) * 0.03 / (0.004 + dot(dl, dl) * 2.0) * power * 0.12;

  vec2 du = toDancer(uv);
  float dmin = crowd(du);
  // floor
  float fl = du.y + 0.69;
  vec3 floorCol = c1 * 0.25 * power * exp(-abs(uv.x) * 2.0) * smoothstep(0.0, -0.3, fl);
  if (fl < 0.0) col = col * 0.25 + floorCol;
  // silhouette: black with colored rim light (rim brighter on the side facing the light)
  float inside = smoothstep(0.004, -0.004, dmin);
  float rim = smoothstep(0.018, 0.0, abs(dmin)) * (1.0 - inside * 0.4);
  col = mix(col, vec3(0.0), inside);
  float facing = 0.6 + 0.4 * smoothstep(0.6, 0.0, length(dl));
  col += rim * mix(c1, vec3(1.0), 0.4) * (0.6 + bass * 1.5) * strobeOn * facing;
  // reflection of dancers on floor
  if (fl < 0.0) {
    float ref = crowd(vec2(du.x, -1.38 - du.y));
    col *= mix(1.0, 0.3, smoothstep(0.004, -0.004, ref));
  }
  // film grain for a filmic, less "digital" look
  col += (fract(sin(dot(gl_FragCoord.xy + fract(t) * 100.0, vec2(12.9898, 78.233))) * 43758.5453) - 0.5) * 0.03;
  col *= 1.0 - 0.45 * dot(uv, uv);
  col = col / (1.0 + col * 0.3);
  gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
}
