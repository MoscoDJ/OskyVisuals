/*{
  "DESCRIPTION": "Rotador automatico para sets largos: alterna entre hasta 6 entradas cada 'seconds' segundos con transicion glitch/flash. 'count' = cuantas entradas tienes conectadas (usa A,B,C... en orden). 'manual' >= 1 fija una entrada (1..6), 0 = automatico.",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Transition", "Utility", "Audio"],
  "INPUTS": [
    {"NAME": "inputA", "TYPE": "image"},
    {"NAME": "inputB", "TYPE": "image"},
    {"NAME": "inputC", "TYPE": "image"},
    {"NAME": "inputD", "TYPE": "image"},
    {"NAME": "inputE", "TYPE": "image"},
    {"NAME": "inputF", "TYPE": "image"},
    {"NAME": "bass",    "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "count",   "TYPE": "float", "DEFAULT": 4.0, "MIN": 1.0, "MAX": 6.0},
    {"NAME": "seconds", "TYPE": "float", "DEFAULT": 75.0, "MIN": 5.0, "MAX": 600.0},
    {"NAME": "fade",    "TYPE": "float", "DEFAULT": 2.5, "MIN": 0.1, "MAX": 10.0},
    {"NAME": "shuffle", "TYPE": "bool",  "DEFAULT": true},
    {"NAME": "manual",  "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 6.0}
  ]
}*/

float hash(float n) { return fract(sin(n) * 43758.5453); }

vec4 pick(float i, vec2 uv) {
  if (i < 0.5) return IMG_NORM_PIXEL(inputA, uv);
  if (i < 1.5) return IMG_NORM_PIXEL(inputB, uv);
  if (i < 2.5) return IMG_NORM_PIXEL(inputC, uv);
  if (i < 3.5) return IMG_NORM_PIXEL(inputD, uv);
  if (i < 4.5) return IMG_NORM_PIXEL(inputE, uv);
  return IMG_NORM_PIXEL(inputF, uv);
}

// which source plays in segment k (never repeats the previous one when shuffling)
float sourceFor(float k, float n) {
  if (!shuffle || n < 2.5) return mod(k, n);
  float prev = floor(hash(k - 1.0 + 0.123) * n);
  float cur = floor(hash(k + 0.123) * n);
  if (abs(cur - prev) < 0.5) cur = mod(cur + 1.0, n);
  return cur;
}

void main() {
  vec2 uv = isf_FragNormCoord;
  float n = floor(clamp(count, 1.0, 6.0) + 0.5);
  if (manual >= 0.5) {
    gl_FragColor = pick(floor(manual + 0.5) - 1.0, uv);
    return;
  }
  // wrap the clock every 100 segments to keep float precision during long sets
  float tt = mod(TIME, seconds * 100.0);
  float k = floor(tt / seconds);
  float into = tt - k * seconds;
  float a = sourceFor(k, n);
  float b = sourceFor(k + 1.0, n);
  float x = clamp((into - (seconds - fade)) / fade, 0.0, 1.0);   // 0 -> 1 during the transition
  vec4 ca = pick(a, uv);
  if (x <= 0.0) { gl_FragColor = ca; return; }
  // glitch slice wipe + crossfade + flash in the middle of the transition
  float slice = floor(uv.y * 18.0);
  float off = (hash(slice + floor(TIME * 20.0)) - 0.5) * 0.15 * sin(x * 3.14159);
  vec2 ua = vec2(uv.x + off, uv.y);
  vec2 ub = vec2(uv.x - off, uv.y);
  ca = pick(a, clamp(ua, 0.0, 1.0));
  vec4 cb = pick(b, clamp(ub, 0.0, 1.0));
  float sw = step(hash(slice * 7.7 + 3.0), x * 1.3 - 0.15);
  float m = clamp(mix(x, sw, 0.6), 0.0, 1.0);
  vec4 col = mix(ca, cb, m);
  col.rgb += vec3(1.0) * pow(sin(x * 3.14159), 6.0) * (0.25 + bass * 0.5);
  gl_FragColor = col;
}
