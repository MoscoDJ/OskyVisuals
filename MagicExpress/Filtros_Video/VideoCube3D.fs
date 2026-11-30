/*{
  "DESCRIPTION": "Mete tu video en un CUBO 3D giratorio (cada cara es el video) con reflejo en piso. Graves: golpe de escala, medios: velocidad de giro, agudos: bordes de neon.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Filter", "3D", "Audio"],
  "INPUTS": [
    {"NAME": "inputImage", "TYPE": "image"},
    {"NAME": "bass",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",     "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble",  "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "hue",     "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "drift",   "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "spin",    "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 2.0},
    {"NAME": "bgVideo", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0}
  ]
}*/

float tm;
vec3 hsv(float h, float s, float v) {
  vec3 k = clamp(abs(mod(h * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
  return v * mix(vec3(1.0), k, s);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

// ray / box intersection, returns t and normal; box half-size b
float iBox(vec3 ro, vec3 rd, vec3 b, out vec3 n) {
  vec3 m = 1.0 / rd;
  vec3 k = abs(m) * b;
  vec3 t1 = -ro * m - k;
  vec3 t2 = -ro * m + k;
  float tN = max(max(t1.x, t1.y), t1.z);
  float tF = min(min(t2.x, t2.y), t2.z);
  if (tN > tF || tF < 0.0) return -1.0;
  n = -sign(rd) * step(t1.yzx, t1.xyz) * step(t1.zxy, t1.xyz);
  return tN;
}

vec3 shade(vec3 ro, vec3 rd, float ang1, float ang2, float s, vec3 accent, out float hitT) {
  // rotate ray into cube space
  ro.xz *= rot(ang1); rd.xz *= rot(ang1);
  ro.yz *= rot(ang2); rd.yz *= rot(ang2);
  vec3 n;
  float t = iBox(ro, rd, vec3(s), n);
  hitT = t;
  if (t < 0.0) return vec3(0.0);
  vec3 p = ro + rd * t;
  vec3 q = p / s;
  vec2 fuv = abs(n.x) > 0.5 ? q.zy * vec2(-sign(n.x), 1.0) : (abs(n.y) > 0.5 ? q.xz * vec2(1.0, -sign(n.y)) : q.xy * vec2(sign(n.z), 1.0));
  fuv = fuv * 0.5 + 0.5;
  vec3 c = IMG_NORM_PIXEL(inputImage, clamp(fuv, 0.0, 1.0)).rgb;
  float light = 0.55 + 0.45 * max(dot(n, normalize(vec3(0.4, 0.8, 0.6))), 0.0);
  c *= light;
  // neon edges
  vec2 e = abs(fuv - 0.5);
  float edge = smoothstep(0.47, 0.5, max(e.x, e.y));
  c += accent * edge * (0.8 + treble * 3.0);
  return c;
}

void main() {
  tm = mod(TIME, 1800.0);
  vec2 uv = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
  vec3 accent = hsv(hue + TIME * 0.0008 * drift, 0.8, 1.0);
  float ang1 = tm * spin * (0.6 + mid * 1.2);
  float ang2 = 0.45 + sin(tm * 0.3) * 0.25;
  float s = 0.75 * (1.0 + bass * 0.22);
  vec3 ro = vec3(0.0, 0.25, 3.6);
  vec3 rd = normalize(vec3(uv.x, uv.y - 0.07, -1.7));

  // background: blurred-ish darkened video + accent glow
  vec3 bg = IMG_NORM_PIXEL(inputImage, isf_FragNormCoord).rgb * bgVideo;
  bg += accent * 0.15 / (0.3 + length(uv) * 3.0) * (0.5 + bass);
  vec3 col = bg;

  float ht;
  vec3 cube = shade(ro, rd, ang1, ang2, s, accent, ht);
  if (ht > 0.0) {
    col = cube;
  } else {
    // floor reflection at y = -1.1
    float fy = -1.15;
    if (rd.y < 0.0) {
      float tf = (fy - ro.y) / rd.y;
      vec3 fp = ro + rd * tf;
      vec3 rro = vec3(fp.x, fy - (fp.y - fy), fp.z);
      vec3 rrd = vec3(rd.x, -rd.y, rd.z);
      float rt;
      vec3 rc = shade(fp, rrd, ang1, ang2, s, accent, rt);
      float fade = exp(-abs(fp.z) * 0.3) * 0.35;
      if (rt > 0.0) col = mix(col, rc, fade);
      col += accent * 0.05 * smoothstep(0.03, 0.0, abs(fract(fp.x) - 0.5) - 0.47) * fade * 4.0;
    }
  }
  col *= 1.0 - 0.35 * dot(uv, uv);
  gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
}
