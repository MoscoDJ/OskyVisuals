/*{
  "DESCRIPTION": "Convierte el video en contornos de neon (siluetas). Graves: brillo del neon, medios: mezcla con el original, agudos: cambio de color.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Filter", "Stylize", "Audio"],
  "INPUTS": [
    {"NAME": "inputImage", "TYPE": "image"},
    {"NAME": "bass",     "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",      "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble",   "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "hue",      "TYPE": "float", "DEFAULT": 0.85, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "drift",    "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "thickness","TYPE": "float", "DEFAULT": 1.5, "MIN": 0.5, "MAX": 4.0},
    {"NAME": "original", "TYPE": "float", "DEFAULT": 0.15, "MIN": 0.0, "MAX": 1.0}
  ]
}*/

vec3 hsv(float h, float s, float v) {
  vec3 k = clamp(abs(mod(h * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
  return v * mix(vec3(1.0), k, s);
}
float lum(vec2 p) { return dot(IMG_NORM_PIXEL(inputImage, p).rgb, vec3(0.299, 0.587, 0.114)); }

void main() {
  vec2 uv = isf_FragNormCoord;
  vec2 px = thickness / RENDERSIZE;
  float tl = lum(uv + px * vec2(-1.0, 1.0)), tc = lum(uv + px * vec2(0.0, 1.0)), tr = lum(uv + px * vec2(1.0, 1.0));
  float ml = lum(uv + px * vec2(-1.0, 0.0)), mr = lum(uv + px * vec2(1.0, 0.0));
  float bl = lum(uv + px * vec2(-1.0, -1.0)), bc = lum(uv + px * vec2(0.0, -1.0)), br = lum(uv + px * vec2(1.0, -1.0));
  float gx = -tl - 2.0 * ml - bl + tr + 2.0 * mr + br;
  float gy = -bl - 2.0 * bc - br + tl + 2.0 * tc + tr;
  float e = smoothstep(0.08, 0.6, length(vec2(gx, gy)));
  float hh = hue + TIME * 0.0008 * drift + treble * 0.25 + uv.y * 0.15;
  vec3 neon = hsv(hh, 0.85, 1.0) * e * (1.2 + bass * 2.5);
  vec4 orig = IMG_NORM_PIXEL(inputImage, uv);
  vec3 col = neon + orig.rgb * clamp(original + mid * 0.4, 0.0, 1.0);
  gl_FragColor = vec4(clamp(col, 0.0, 1.0), orig.a);
}
