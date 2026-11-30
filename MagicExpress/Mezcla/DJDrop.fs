/*{
  "DESCRIPTION": "Aparicion esporadica del DJ (osky.png) ENCIMA de la mezcla. Una vez por cada every segundos (default 1200 = 20 min), en un momento al azar, durante 'duration' segundos, con entrada/salida glitch y 3 estilos alternados. 'force' = mostrar ya (mapealo a una tecla/MIDI).",
  "CREDIT": "MagicExpress",
  "ISFVSN": "2",
  "CATEGORIES": ["Filter", "Overlay", "Audio"],
  "INPUTS": [
    {"NAME": "inputImage", "TYPE": "image"},
    {"NAME": "logoImage",  "TYPE": "image"},
    {"NAME": "bass",     "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "treble",   "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0},
    {"NAME": "every",    "TYPE": "float", "DEFAULT": 1200.0, "MIN": 30.0, "MAX": 3600.0},
    {"NAME": "duration", "TYPE": "float", "DEFAULT": 6.0, "MIN": 2.0, "MAX": 30.0},
    {"NAME": "size",     "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.2, "MAX": 1.0},
    {"NAME": "force",    "TYPE": "bool",  "DEFAULT": false},
    {"NAME": "enabled",  "TYPE": "bool",  "DEFAULT": true}
  ]
}*/

float hash(float n) { return fract(sin(n) * 43758.5453); }

void main() {
  vec2 uv = isf_FragNormCoord;
  vec4 base = IMG_NORM_PIXEL(inputImage, uv);
  if (!enabled) { gl_FragColor = base; return; }

  // --- scheduling: one appearance per 'every' window, at a random moment ---
  float tt = mod(TIME, every * 50.0);
  float k = floor(tt / every);
  float into = tt - k * every;
  float margin = min(10.0, every * 0.1);
  float start = margin + hash(k + 0.731) * max(every - duration - 2.0 * margin, 0.0);
  float local = into - start;
  float style = floor(hash(k * 3.17 + 1.0) * 3.0);
  if (force) { local = mod(TIME, duration); style = mod(floor(TIME / duration), 3.0); }
  if (local < 0.0 || local > duration) { gl_FragColor = base; return; }

  // envelope: quick glitchy in (0.6 s), hold, glitchy out (0.6 s)
  float env = smoothstep(0.0, 0.6, local) * (1.0 - smoothstep(duration - 0.6, duration, local));
  float edgeGlitch = 1.0 - env;   // strongest during in/out

  // --- placement: centered square, aspect-correct ---
  float aspect = RENDERSIZE.x / RENDERSIZE.y;
  vec2 c = (uv - 0.5) * vec2(aspect, 1.0);
  float zoom = size * (0.92 + 0.08 * env) * (1.0 + bass * 0.06) + local * 0.006;  // slow push-in + bass pulse
  vec2 luv = c / zoom + 0.5;

  // glitch slices (heavier at in/out, a bit with treble)
  float slice = floor(luv.y * 22.0);
  float gAmt = edgeGlitch * 0.9 + treble * 0.15;
  float on = step(1.0 - gAmt, hash(slice + floor(TIME * 18.0)));
  luv.x += (hash(slice * 2.3 + floor(TIME * 25.0)) - 0.5) * 0.3 * on * gAmt;

  float inside = step(0.0, luv.x) * step(luv.x, 1.0) * step(0.0, luv.y) * step(luv.y, 1.0);
  vec2 sp = vec2(0.004 + gAmt * 0.02 + bass * 0.006, 0.0);
  vec3 logo;
  logo.r = IMG_NORM_PIXEL(logoImage, clamp(luv + sp, 0.0, 1.0)).r;
  logo.g = IMG_NORM_PIXEL(logoImage, clamp(luv, 0.0, 1.0)).g;
  logo.b = IMG_NORM_PIXEL(logoImage, clamp(luv - sp, 0.0, 1.0)).b;

  vec3 orange = vec3(1.0, 0.45, 0.08);
  if (style > 1.5) {
    // hologram: orange monochrome + scanlines
    float l = dot(logo, vec3(0.299, 0.587, 0.114));
    logo = mix(logo, orange * l * 1.6, 0.6) * (0.8 + 0.2 * sin(gl_FragCoord.y * 2.0 + TIME * 20.0));
  } else if (style > 0.5) {
    // strobe-punch on bass
    logo *= 1.0 + bass * 0.6;
  }

  // soft vignette on the square so it blends into the visuals
  vec2 q = abs(luv - 0.5);
  float soft = smoothstep(0.5, 0.42, max(q.x, q.y));
  float alpha = inside * env * mix(soft, 1.0, 0.3 * step(0.5, style)) ;
  // glowing orange frame
  float frame = smoothstep(0.012, 0.0, abs(max(q.x, q.y) - 0.5)) * env * (0.6 + bass);

  vec3 col = mix(base.rgb * (1.0 - 0.5 * env), logo, alpha);
  col += orange * frame;
  // flash at the entry hit
  col += vec3(1.0, 0.6, 0.3) * smoothstep(0.25, 0.0, abs(local - 0.15)) * 0.35;
  gl_FragColor = vec4(clamp(col, 0.0, 1.0), base.a);
}
