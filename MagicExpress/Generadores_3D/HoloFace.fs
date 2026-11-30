/*{
  "DESCRIPTION": "Cara humana 3D holografica (tipo mascara/IA). Graves: pulso y boca, medios: glitch por rebanadas, agudos: scanlines y chispas.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Generator", "3D", "Audio"],
  "INPUTS": [
    {"NAME": "aa",     "TYPE": "float", "DEFAULT": 1.0, "MIN": 1.0, "MAX": 2.0},
    {"NAME": "bass",   "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "drift",  "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "hue",    "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "speed",  "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0},
    {"NAME": "lines",  "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0}
  ]
}*/

float tm;

vec3 hsv(float h, float s, float v) {
  vec3 k = clamp(abs(mod(h * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
  return v * mix(vec3(1.0), k, s);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float hash(float n) { return fract(sin(n) * 43758.5453); }
float smin(float a, float b, float k) { float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0); return mix(b, a, h) - k * h * (1.0 - h); }
float smax(float a, float b, float k) { return -smin(-a, -b, k); }
float sdEll(vec3 p, vec3 r) { float k0 = length(p / r); float k1 = length(p / (r * r)); return k0 * (k0 - 1.0) / k1; }

float gT;
float gMouth;
float map(vec3 p) {
  p.xz *= rot(sin(gT * 0.4) * 0.6);
  p.yz *= rot(sin(gT * 0.27) * 0.12);
  vec3 q = p; q.x = abs(q.x);
  // skull + face
  float d = sdEll(p - vec3(0.0, 0.1, -0.05), vec3(0.72, 0.95, 0.82));
  // jaw / chin
  d = smin(d, sdEll(p - vec3(0.0, -0.45, 0.12), vec3(0.5, 0.45, 0.55)), 0.25);
  // flatten sides of face slightly
  d = smax(d, q.x - 0.7, 0.2);
  // eye sockets
  d = smax(d, -sdEll(q - vec3(0.27, 0.12, 0.72), vec3(0.17, 0.1, 0.16)), 0.08);
  // eyeballs
  d = smin(d, length(q - vec3(0.27, 0.1, 0.6)) - 0.1, 0.03);
  // brow ridge
  d = smin(d, sdEll(q - vec3(0.25, 0.27, 0.66), vec3(0.22, 0.06, 0.1)), 0.08);
  // cheekbones
  d = smin(d, sdEll(q - vec3(0.38, -0.1, 0.55), vec3(0.18, 0.12, 0.15)), 0.12);
  // nose
  vec3 np = p - vec3(0.0, -0.05, 0.82);
  np.yz *= rot(-0.35);
  d = smin(d, sdEll(np, vec3(0.08, 0.24, 0.1)), 0.08);
  d = smin(d, sdEll(q - vec3(0.06, -0.24, 0.85), vec3(0.07, 0.05, 0.06)), 0.05);
  // lips
  d = smin(d, sdEll(p - vec3(0.0, -0.38 + gMouth * 0.3, 0.8), vec3(0.2, 0.05, 0.08)), 0.06);
  d = smin(d, sdEll(p - vec3(0.0, -0.48 - gMouth * 0.7, 0.77), vec3(0.18, 0.05, 0.08)), 0.06);
  // mouth opening
  d = smax(d, -sdEll(p - vec3(0.0, -0.43 - gMouth * 0.2, 0.85), vec3(0.17, 0.005 + gMouth * 0.5, 0.2)), 0.03);
  // neck
  d = smin(d, sdEll(p - vec3(0.0, -1.0, -0.1), vec3(0.35, 0.6, 0.35)), 0.2);
  return d;
}

vec3 calcNormal(vec3 p) {
  vec2 e = vec2(0.002, 0.0);
  return normalize(vec3(map(p + e.xyy) - map(p - e.xyy), map(p + e.yxy) - map(p - e.yxy), map(p + e.yyx) - map(p - e.yyx)));
}

vec3 render(vec2 fragCoord) {
  tm = mod(TIME, 1800.0);
  float hh = hue + TIME * 0.0008 * drift;
  vec2 uv = (fragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
  gT = tm * speed;
  gMouth = bass * 0.12;
  vec3 accent = hsv(hh, 0.8, 1.0);
  vec3 accent2 = hsv(hh + 0.12 + treble * 0.1, 0.7, 1.0);

  // glitch: horizontal slices shift with mid
  float slice = floor(uv.y * 24.0);
  float gl = step(1.0 - mid * 0.6, hash(slice + floor(tm * 12.0)));
  uv.x += (hash(slice * 1.7 + floor(tm * 20.0)) - 0.5) * 0.25 * gl * mid;

  vec3 ro = vec3(0.0, 0.0, 3.2 - bass * 0.5);
  vec3 rd = normalize(vec3(uv, -1.7));
  ro.z *= 1.0; rd.z = -rd.z; ro.z = -ro.z * -1.0;
  // look from +z toward origin
  ro = vec3(0.0, -0.05, 3.2 - bass * 0.5);
  rd = normalize(vec3(uv.x, uv.y, -1.7));

  vec3 col = vec3(0.0);
  // background grid floor glow
  col += accent * 0.04 * smoothstep(0.03, 0.0, abs(fract(uv.x * 10.0) - 0.5) * 0.1) * smoothstep(0.0, -0.5, uv.y);
  col += accent * 0.06 / (1.0 + 20.0 * length(uv));

  float t = 0.0; bool hit = false;
  float acc = 0.0;
  for (int i = 0; i < 150; i++) {
    vec3 p = ro + rd * t;
    float d = map(p);
    acc += 0.01 / (0.03 + abs(d));
    if (d < 0.0004 * t) { hit = true; break; }
    t += d * 0.8;
    if (t > 8.0) break;
  }
  if (hit) {
    vec3 p = ro + rd * t;
    vec3 n = calcNormal(p);
    float fres = pow(1.0 - max(dot(n, -rd), 0.0), 2.5);
    float dif = max(dot(n, normalize(vec3(0.5, 0.6, 0.8))), 0.0);
    // contour lines (topographic hologram)
    float cl = abs(fract(p.y * 22.0 - tm * 0.5) - 0.5);
    float contour = smoothstep(0.08, 0.0, cl) * lines;
    float vl = smoothstep(0.06, 0.0, abs(fract(atan(p.x, p.z) * 6.0) - 0.5)) * lines * 0.5;
    col = accent * (0.08 + dif * 0.35) + accent2 * fres * (1.2 + bass * 2.5);
    col += accent2 * (contour + vl) * (0.6 + treble * 1.5);
    // eyes glow
    vec3 lp = p; lp.x = abs(lp.x);
    col += vec3(1.0) * smoothstep(0.12, 0.0, length(lp - vec3(0.27, 0.1, 0.7))) * (0.5 + treble * 2.0);
  }
  col += accent * acc * 0.012 * (0.5 + bass);
  // floating hologram dust (3 parallax layers)
  for (int L = 0; L < 3; L++) {
    float fl = float(L);
    vec2 g = uv * (8.0 + fl * 6.0) + vec2(fl * 7.3, tm * (0.2 + fl * 0.15));
    vec2 id = floor(g); vec2 f = fract(g) - 0.5;
    vec2 o = vec2(hash(dot(id, vec2(1.0, 57.0)) + fl), hash(dot(id, vec2(13.0, 7.0)) + fl)) - 0.5;
    float dd = length(f - o * 0.7);
    float tw = 0.5 + 0.5 * sin(tm * 3.0 + hash(id.x + id.y * 3.0) * 6.28);
    col += accent2 * smoothstep(0.06, 0.0, dd) * tw * (0.25 + treble * 0.8) * (0.4 + fl * 0.3);
  }
  // scanlines + sparkle
  col *= 0.75 + 0.25 * sin(fragCoord.y * 1.5 + tm * 10.0);
  col += accent2 * step(0.997 - treble * 0.01, hash(dot(floor(fragCoord.xy / 3.0), vec2(12.9898, 78.233)) + floor(tm * 15.0))) * treble;
  // chromatic glitch tint on glitched slices
  col.r += gl * mid * 0.15;
  col *= 1.0 - 0.5 * dot(uv, uv);
  return clamp(col, 0.0, 1.0);
}

void main() {
  // antialiasing: aa=1 -> 1 sample, aa=2 -> 4 samples (2x2 supersampling)
  vec3 acc = vec3(0.0);
  float cnt = 0.0;
  float a = floor(aa + 0.5);
  for (int j = 0; j < 2; j++) {
    for (int i = 0; i < 2; i++) {
      if (float(i) < a && float(j) < a) {
        vec2 off = (a > 1.5) ? (vec2(float(i), float(j)) - 0.5) * 0.5 : vec2(0.0);
        acc += render(gl_FragCoord.xy + off);
        cnt += 1.0;
      }
    }
  }
  gl_FragColor = vec4(acc / cnt, 1.0);
}
