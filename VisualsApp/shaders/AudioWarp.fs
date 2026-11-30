/*{
  "DESCRIPTION": "Deformador de video audiorritmico. Graves: zoom/bulge + flash, medios: ondas liquidas, agudos: separacion RGB y glitch por franjas.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Filter", "Distortion", "Audio"],
  "INPUTS": [
    {"NAME": "inputImage", "TYPE": "image"},
    {"NAME": "bass",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "mid",     "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble",  "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "bulge",   "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "wave",    "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "rgbSplit","TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "glitch",  "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "flash",   "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0}
  ]
}*/

float tm;
float hash(float n) { return fract(sin(n) * 43758.5453); }

vec4 samp(vec2 uv) {
  // mirror edges so warping never shows black borders
  uv = abs(mod(uv - 1.0, 2.0) - 1.0);
  return IMG_NORM_PIXEL(inputImage, uv);
}

void main() {
  tm = mod(TIME, 1800.0);
  vec2 uv = isf_FragNormCoord;
  vec2 c = uv - 0.5;
  float aspect = RENDERSIZE.x / RENDERSIZE.y;
  vec2 ca = vec2(c.x * aspect, c.y);
  float r = length(ca);
  // bass bulge (fisheye punch) + zoom
  float k = bass * bulge;
  c *= 1.0 - k * 0.35 * (1.0 - r * 1.2) ;
  c *= 1.0 - k * 0.12;
  // mid: liquid waves
  float w = mid * wave;
  c.x += sin(c.y * 14.0 + tm * 3.0) * 0.025 * w;
  c.y += cos(c.x * 11.0 + tm * 2.3) * 0.025 * w;
  // treble: horizontal glitch slices
  float g = treble * glitch;
  float slice = floor(uv.y * 30.0);
  float on = step(1.0 - g * 0.5, hash(slice + floor(tm * 16.0)));
  c.x += (hash(slice * 3.1 + floor(tm * 24.0)) - 0.5) * 0.2 * on * g;
  vec2 p = c + 0.5;
  // RGB split radial
  vec2 dir = normalize(c + 1e-5) * (0.004 + treble * rgbSplit * 0.03 + bass * rgbSplit * 0.01);
  vec4 col;
  col.r = samp(p + dir).r;
  col.g = samp(p).g;
  col.b = samp(p - dir).b;
  col.a = samp(p).a;
  // glitched slices get color inversion sometimes
  col.rgb = mix(col.rgb, 1.0 - col.rgb, on * step(0.7, hash(slice + 9.0)) * g);
  // bass flash + contrast punch
  col.rgb *= 1.0 + bass * flash * 0.8;
  col.rgb += smoothstep(0.85, 1.0, bass) * flash * 0.25;
  gl_FragColor = col;
}
