/*{
  "DESCRIPTION": "Caleidoscopio sobre el video. Graves: zoom, medios: rotacion, agudos: mas segmentos.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Filter", "Geometry", "Audio"],
  "INPUTS": [
    {"NAME": "inputImage", "TYPE": "image"},
    {"NAME": "bass",     "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",      "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble",   "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "segments", "TYPE": "float", "DEFAULT": 6.0, "MIN": 2.0, "MAX": 16.0},
    {"NAME": "spin",     "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 2.0},
    {"NAME": "amount",   "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0}
  ]
}*/

float tm;
void main() {
  tm = mod(TIME, 1800.0);
  vec2 uv = isf_FragNormCoord;
  float aspect = RENDERSIZE.x / RENDERSIZE.y;
  vec2 c = (uv - 0.5) * vec2(aspect, 1.0);
  c *= 1.0 - bass * 0.35;
  float n = floor(segments + treble * 4.0 + 0.5);
  float seg = 6.28318 / n;
  float a = atan(c.y, c.x) + tm * 0.2 * spin + mid * 0.8;
  float r = length(c);
  a = mod(a, seg);
  a = abs(a - seg * 0.5);
  vec2 k = vec2(cos(a), sin(a)) * r;
  k = k / vec2(aspect, 1.0) + 0.5;
  k = abs(mod(k - 1.0, 2.0) - 1.0);
  vec4 kal = IMG_NORM_PIXEL(inputImage, k);
  vec4 orig = IMG_NORM_PIXEL(inputImage, uv);
  gl_FragColor = mix(orig, kal, amount);
}
