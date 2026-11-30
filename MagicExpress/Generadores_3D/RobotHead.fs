/*{
  "DESCRIPTION": "Cabeza de robot 3D raymarched. Graves abren la mandibula y empujan camara, medios giran la cabeza, agudos encienden ojos/laser.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Generator", "3D", "Audio"],
  "INPUTS": [
    {"NAME": "aa",     "TYPE": "float", "DEFAULT": 1.0, "MIN": 1.0, "MAX": 2.0},
    {"NAME": "bass",   "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "drift",  "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "hue",    "TYPE": "float", "DEFAULT": 0.55, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "speed",  "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0},
    {"NAME": "zoom",   "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.5, "MAX": 2.0}
  ]
}*/

float tm;

#define PI 3.14159265

vec3 hsv(float h, float s, float v) {
  vec3 k = clamp(abs(mod(h * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
  return v * mix(vec3(1.0), k, s);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float sdBox(vec3 p, vec3 b, float r) { vec3 q = abs(p) - b; return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0) - r; }
float sdCap(vec3 p, vec3 a, vec3 b, float r) { vec3 pa = p - a, ba = b - a; float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0); return length(pa - ba * h) - r; }
float sdCylZ(vec3 p, float r, float h) { vec2 d = abs(vec2(length(p.xy), p.z)) - vec2(r, h); return min(max(d.x, d.y), 0.0) + length(max(d, 0.0)); }

float gT;
float gJaw;
// material id: 1 metal, 2 eyes, 3 dark slot
vec2 map(vec3 p) {
  // head yaw / nod
  p.xz *= rot(sin(gT * 0.45) * 0.7 + (mid - 0.5) * 0.5 * step(0.01, mid));
  p.yz *= rot(sin(gT * 0.31) * 0.15 - bass * 0.12);
  vec2 res = vec2(1e5, 0.0);
  // cranium
  float head = sdBox(p - vec3(0.0, 0.25, 0.0), vec3(0.62, 0.5, 0.55), 0.12);
  // panel grooves
  float groove = abs(fract(p.y * 4.0 + 0.5) - 0.5) / 4.0;
  head = max(head, -(max(groove - 0.008, head + 0.02)));
  // visor slot
  float slot = sdBox(p - vec3(0.0, 0.32, 0.62), vec3(0.5, 0.11, 0.12), 0.03);
  head = max(head, -slot);
  res = vec2(head, 1.0);
  // eyes inside slot
  vec3 q = p; q.x = abs(q.x);
  float eye = length(q - vec3(0.24, 0.32, 0.55)) - 0.09;
  if (eye < res.x) res = vec2(eye, 2.0);
  float back = sdBox(p - vec3(0.0, 0.32, 0.53), vec3(0.5, 0.1, 0.02), 0.0);
  if (back < res.x) res = vec2(back, 3.0);
  // jaw (opens with bass)
  float jaw = sdBox(p - vec3(0.0, -0.42 - gJaw, 0.05), vec3(0.5, 0.14, 0.48), 0.08);
  // teeth grill
  float grill = abs(fract(p.x * 9.0) - 0.5) / 9.0;
  jaw = max(jaw, -max(grill - 0.012, sdBox(p - vec3(0.0, -0.4 - gJaw, 0.6), vec3(0.36, 0.06, 0.1), 0.0)));
  if (jaw < res.x) res = vec2(jaw, 1.0);
  // mouth glow
  float mouth = sdBox(p - vec3(0.0, -0.22 - gJaw * 0.5, 0.2), vec3(0.42, max(gJaw * 0.5, 0.005), 0.3), 0.0);
  if (mouth < res.x) res = vec2(mouth, 2.0);
  // ears
  float ear = sdCylZ((q - vec3(0.78, 0.25, 0.0)).zyx, 0.2, 0.08);
  ear = min(ear, sdCylZ((q - vec3(0.86, 0.25, 0.0)).zyx, 0.1, 0.06));
  if (ear < res.x) res = vec2(ear, 1.0);
  // antenna
  float ant = sdCap(q, vec3(0.3, 0.8, 0.0), vec3(0.42, 1.25, -0.1), 0.025);
  if (ant < res.x) res = vec2(ant, 1.0);
  float tip = length(q - vec3(0.42, 1.28, -0.1)) - 0.06;
  if (tip < res.x) res = vec2(tip, 2.0);
  // neck
  float neck = sdCap(p, vec3(0.0, -0.6, -0.05), vec3(0.0, -1.2, -0.05), 0.22);
  neck = max(neck, -(abs(fract(p.y * 10.0) - 0.5) / 10.0 - 0.015 + max(0.0, length(p.xz) - 0.21)));
  if (neck < res.x) res = vec2(neck, 1.0);
  return res;
}

vec3 calcNormal(vec3 p) {
  vec2 e = vec2(0.002, 0.0);
  return normalize(vec3(map(p + e.xyy).x - map(p - e.xyy).x,
                        map(p + e.yxy).x - map(p - e.yxy).x,
                        map(p + e.yyx).x - map(p - e.yyx).x));
}


float calcAO(vec3 p, vec3 n) {
  float occ = 0.0, sca = 1.0;
  for (int i = 0; i < 5; i++) {
    float h = 0.01 + 0.08 * float(i);
    occ += (h - map(p + n * h).x) * sca;
    sca *= 0.8;
  }
  return clamp(1.0 - 2.5 * occ, 0.0, 1.0);
}
float softShadow(vec3 ro, vec3 rd) {
  float res = 1.0, t = 0.02;
  for (int i = 0; i < 40; i++) {
    float h = map(ro + rd * t).x;
    res = min(res, 10.0 * h / t);
    t += clamp(h, 0.02, 0.2);
    if (res < 0.005 || t > 4.0) break;
  }
  return clamp(res, 0.0, 1.0);
}
// cheap reflection: short march, returns eye glow / environment
vec3 reflCol(vec3 ro, vec3 rd, vec3 accent, float eyeI) {
  float t = 0.02;
  for (int i = 0; i < 40; i++) {
    vec2 h = map(ro + rd * t);
    if (h.x < 0.002) {
      if (h.y > 1.5 && h.y < 2.5) return accent * eyeI;
      return vec3(0.03) + accent * 0.05;
    }
    t += h.x;
    if (t > 4.0) break;
  }
  return mix(vec3(0.01), accent * 0.6, smoothstep(-0.3, 0.9, rd.y)) + vec3(0.8) * pow(max(dot(rd, normalize(vec3(0.6, 0.8, 0.7))), 0.0), 60.0);
}

vec3 render(vec2 fragCoord) {
  tm = mod(TIME, 1800.0);
  float hh = hue + TIME * 0.0008 * drift;
  vec2 uv = (fragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
  gT = tm * speed;
  gJaw = 0.02 + bass * 0.22;
  vec3 accent = hsv(hh + treble * 0.08, 0.85, 1.0);

  // camera with bass punch + shake
  float shake = bass * bass * 0.03;
  vec3 ro = vec3(sin(gT * 0.2) * 0.4 + sin(tm * 47.0) * shake, 0.2 + cos(tm * 53.0) * shake, 4.4 / zoom - bass * 0.6);
  vec3 ta = vec3(0.0, 0.15, 0.0);
  vec3 fw = normalize(ta - ro), rt = normalize(cross(fw, vec3(0.0, 1.0, 0.0))), up = cross(rt, fw);
  vec3 rd = normalize(uv.x * rt + uv.y * up + 1.6 * fw);

  // background: dark gradient + moving scanlines + accent halo
  vec3 col = mix(vec3(0.01, 0.01, 0.02), accent * 0.15, smoothstep(0.9, 0.0, length(uv)));
  col += accent * 0.05 * smoothstep(0.4, 0.5, abs(fract(uv.y * 40.0 - tm * 2.0) - 0.5)) * (0.3 + treble);
  float halo = 0.02 / (abs(length(uv - vec2(0.0, 0.05)) - 0.55 - bass * 0.15) + 0.02);
  col += accent * halo * 0.25 * (0.3 + bass);

  float eyeI = 0.6 + treble * 2.5 + bass * 0.8;
  float t = 0.0; vec2 h = vec2(0.0); bool hit = false;
  float glow = 0.0;
  for (int i = 0; i < 160; i++) {
    vec3 p = ro + rd * t;
    h = map(p);
    if (h.y > 1.5 && h.y < 2.5) glow += 0.012 / (0.02 + abs(h.x));
    if (h.x < 0.0004 * t) { hit = true; break; }
    t += h.x * 0.85;
    if (t > 12.0) break;
  }
  if (hit) {
    vec3 p = ro + rd * t;
    vec3 n = calcNormal(p);
    if (h.y > 1.5 && h.y < 2.5) {
      col = accent * eyeI + vec3(1.0) * treble;
    } else if (h.y > 2.5) {
      col = vec3(0.02);
    } else {
      vec3 l1 = normalize(vec3(0.6, 0.8, 0.7));
      vec3 l2 = normalize(vec3(-0.8, 0.2, -0.6));
      float ao = calcAO(p, n);
      float sh = softShadow(p + n * 0.003, l1);
      float dif = max(dot(n, l1), 0.0) * sh;
      float fre = pow(1.0 - max(dot(n, -rd), 0.0), 5.0);
      float rim = pow(1.0 - max(dot(n, -rd), 0.0), 3.0);
      vec3 rf = reflect(rd, n);
      float spec = pow(max(dot(rf, l1), 0.0), 80.0) * sh;
      // brushed metal micro-variation
      float brush = 0.85 + 0.15 * sin(p.y * 220.0 + sin(p.x * 30.0) * 2.0);
      vec3 base = vec3(0.13, 0.14, 0.16) * brush;
      vec3 refl = reflCol(p + n * 0.01, rf, accent, eyeI);
      col = base * (0.04 + dif * 1.0) * ao;
      col += refl * mix(0.25, 0.9, fre) * ao;
      col += spec * vec3(1.6);
      col += rim * accent * (0.8 + bass * 2.0) * ao;
      col += accent * max(dot(n, l2), 0.0) * 0.35 * ao;
      // light from eyes onto face
      col += accent * eyeI * 0.15 * smoothstep(0.6, 0.0, abs(p.y - 0.32));
    }
  }
  col += accent * glow * eyeI * 0.08;
  // laser beams on strong treble
  float beam = smoothstep(0.012, 0.0, abs(uv.y - 0.08 - sin(tm * 3.0) * 0.02)) * smoothstep(0.55, 0.9, treble);
  col += accent * beam * 2.0;
  // bass flash + vignette
  col += accent * smoothstep(0.8, 1.0, bass) * 0.12;
  col *= 1.0 - 0.6 * dot(uv * 0.8, uv * 0.8);
  col = col / (1.0 + col * 0.25);
  return pow(clamp(col, 0.0, 1.0), vec3(0.4545));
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
