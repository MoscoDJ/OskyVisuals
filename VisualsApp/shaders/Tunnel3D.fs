/*{
  "DESCRIPTION": "Tunel 3D infinito de neon con anillos. Graves: empujon de camara y flash de anillos, medios: giro, agudos: chispas.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Generator", "3D", "Audio"],
  "INPUTS": [
    {"NAME": "aa",     "TYPE": "float", "DEFAULT": 1.0, "MIN": 1.0, "MAX": 2.0},
    {"NAME": "bass",   "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "hue",    "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "drift",  "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "speed",  "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0},
    {"NAME": "sides",  "TYPE": "float", "DEFAULT": 6.0, "MIN": 3.0, "MAX": 12.0}
  ]
}*/

float tm;
vec3 hsv(float h, float s, float v) {
  vec3 k = clamp(abs(mod(h * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
  return v * mix(vec3(1.0), k, s);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float hash(float n) { return fract(sin(n) * 43758.5453); }

vec2 path(float z) { return vec2(sin(z * 0.15) * 1.2, cos(z * 0.11) * 0.9); }

float polyRadius(vec2 p, float n) {
  float a = atan(p.y, p.x);
  float seg = 6.28318 / n;
  a = mod(a + seg * 0.5, seg) - seg * 0.5;
  return length(p) * cos(a);
}

float map(vec3 p) {
  p.xy -= path(p.z);
  p.xy *= rot(p.z * 0.05 + mid * 0.6);
  float r = polyRadius(p.xy, floor(sides + 0.5));
  return 1.6 - r;
}

vec3 render(vec2 fragCoord) {
  tm = mod(TIME, 1800.0);
  vec2 uv = (fragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
  float hh = hue + TIME * 0.0008 * drift;
  float z = tm * 3.0 * speed + bass * 1.5;
  vec3 ro = vec3(path(z), z);
  vec3 ta = vec3(path(z + 2.0), z + 2.0);
  vec3 fw = normalize(ta - ro), rt = normalize(cross(fw, vec3(0.0, 1.0, 0.0))), up = cross(rt, fw);
  uv *= rot(sin(tm * 0.2) * 0.3);
  vec3 rd = normalize(uv.x * rt + uv.y * up + (1.2 - bass * 0.4) * fw);

  float t = 0.0; vec3 col = vec3(0.0);
  for (int i = 0; i < 140; i++) {
    vec3 p = ro + rd * t;
    float d = map(p);
    if (d < 0.002 || t > 40.0) break;
    t += d * 0.8;
  }
  vec3 p = ro + rd * t;
  vec3 q = p; q.xy -= path(q.z); q.xy *= rot(q.z * 0.05 + mid * 0.6);
  float ang = atan(q.y, q.x);
  float n = floor(sides + 0.5);
  // rings every unit in z, edges along polygon corners
  float ring = smoothstep(0.06, 0.0, abs(fract(p.z * 0.5) - 0.5) - 0.01);
  float seg = 6.28318 / n;
  float edge = smoothstep(0.04, 0.0, abs(mod(ang + seg * 0.5, seg) - seg * 0.5) * length(q.xy) - 0.005);
  float cell = hash(floor(p.z * 0.5) + floor((ang + 3.1416) / seg) * 13.0);
  vec3 c1 = hsv(hh + floor(p.z * 0.5) * 0.03, 0.85, 1.0);
  vec3 c2 = hsv(hh + 0.5, 0.7, 1.0);
  float pulse = 0.4 + bass * 2.0;
  col += c1 * ring * pulse;
  col += c2 * edge * (0.5 + mid);
  // random lit panels
  col += c1 * 0.25 * step(0.85, cell) * (0.3 + bass);
  // sparks
  col += vec3(1.0) * step(0.985 - treble * 0.03, hash(floor(p.z * 4.0) * 7.0 + floor(ang * 20.0))) * treble * 2.0;
  // reflective floor-like sheen on walls: second bounce glow from rings ahead
  col += c1 * 0.15 * pow(max(0.0, 1.0 - abs(fract(p.z * 0.5 + 0.25) - 0.5) * 4.0), 3.0) * (0.3 + bass);
  // fog toward distance + center glow
  float fog = exp(-t * 0.06);
  col *= fog;
  col += c1 * 0.12 / (0.05 + length(uv) * 3.0) * (0.3 + bass);
  col = col / (1.0 + col * 0.3);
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
