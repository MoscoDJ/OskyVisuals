# MagicExpress: visuales audiorrítmicos para set de 6 h (Magic Music Visuals)

Todo funciona **SIN INTERNET**: son shaders ISF escritos a mano, sin la IA de Magic.
Ve `PREVIEW.png` para identificar cada uno.

## 0. Antes de salir (5 min)
- [ ] Copia la carpeta `MagicExpress` completa a la PC Windows (USB), p. ej. `C:\MagicExpress`.
- [ ] Crea `C:\MagicExpress\Media\Visuales\` y mete ahí TODOS tus videos (mejor MP4 H.264 o HAP, misma resolución).
- [ ] **Licencia**: *Performer* funciona offline indefinidamente. *Studio* necesita internet al menos 1 vez cada 30 días: ábrelo HOY con internet para que sincronice.
- [ ] **Entrada de audio (la laptop no tiene line in)**: interfaz USB con entrada de línea (p. ej. Behringer UCA202/UCA222, RCA, sin drivers).
      Mixer **REC OUT / BOOTH OUT / MASTER 2** → cable RCA-RCA → entrada de la interfaz → USB a la laptop.
- [ ] Windows: Configuración de sonido → Entrada → la interfaz USB, nivel ~70-80 %. Propiedades → **desactiva "Mejoras de audio"** y "Escuchar este dispositivo". 48 kHz.
- [ ] Energía: plan "Alto rendimiento", sin suspensión de pantalla ni del equipo, y sin actualizaciones de Windows durante el evento.

## 1. Cargar los shaders en Magic
Opción A: en Magic, *Preferences* → carpeta de módulos adicionales/ISF (el nombre exacto puede variar según la versión) → agrega
`C:\MagicExpress\Generadores_3D`, `...\Filtros_Video` y `...\Mezcla` → reinicia Magic. Aparecerán en la lista de módulos.
Opción B: agrega un módulo **ISF** genérico y elige el `.fs` en su parámetro de archivo.

Cada `.fs` aparece como módulo, y sus INPUTS (`bass`, `mid`, `treble`, `hue`...) aparecen como parámetros.

## 2. Audio (line in) → bass / mid / treble
En la ventana de entradas de audio de Magic, elige tu tarjeta/line-in. Luego, en cualquier parámetro, asigna una fuente de audio:

| Parámetro | Fuente en Magic | Modificadores sugeridos |
|---|---|---|
| `bass`   | **Range** 20-80 Hz o 80-320 Hz (o custom 30-150 Hz) | **Peak** + **Expression** `min(x*4,1)` |
| `mid`    | **Range** 320-1.2k Hz o 1.2k-5k Hz | **Peak** + **Expression** `min(x*6,1)` |
| `treble` | **Range** 5k-20k Hz | **Peak** + **Expression** `min(x*10,1)` |

**Tip de tiempo**: crea 3 **Global Parameters** (`BASS`, `MID`, `TREB`) con esa configuración UNA vez y en cada módulo pon simplemente el global. Así calibras en un solo lugar en el venue.
**Calibración en sitio**: con la música sonando, sube o baja el multiplicador (`x*4`) hasta que `bass` llegue a ~0.8-1.0 en los kicks y baje a ~0.1-0.3 entre golpes. Todos los shaders esperan valores entre 0 y 1.

## 3. Patch recomendado: Plan A, automático (6 h sin tocar)

```
[VideoFolder: Media\Visuales] → [AudioWarp]    ─→ inputA ┐
[VideoFolder: Media\Visuales] → [NeonEdges]    ─→ inputB │
[VideoFolder: Media\Visuales] → [VideoCube3D]  ─→ inputC │
[RobotHead]                                    ─→ inputD ├→ [AutoSwitch6] → [Mix ADD ← HoloSphere_Overlay] → [DJDrop ← Image: osky.png] → SALIDA
[HoloFace]                                     ─→ inputE │
[Silhouettes]  (o Tunnel3D)                    ─→ inputF ┘
```
- **VideoFolder**: activa *Loop Folder* para que recorra todos los videos y vuelva a empezar. *Goto Next* salta al siguiente (puedes ligarlo a una tecla o a MIDI).
- **AutoSwitch6**: `count` = 6 (o cuántas entradas conectes, en orden A, B, C...), `seconds` = 75 (tiempo por fuente), `fade` = 2.5, `shuffle` = ON. `manual` = 1..6 fija una fuente; 0 regresa a automático. Conecta `bass` para el flash en las transiciones.
- **HoloSphere_Overlay**: fondo negro → mézclalo con **Add/Screen** al 40-60 %. Es la capa 3D que va "encima de los videos".
- **DJDrop** (tu foto): entra con `inputImage` = la mezcla y `logoImage` = módulo **Image** con `Media\osky.png`.
  Sale **1 vez cada 20 min** (`every` = 1200), en un momento al azar, durante **6 s** (`duration`), con glitch y 3 estilos alternados.
  `force` = ON lo muestra ya (ligalo a una tecla o MIDI para un drop fuerte). `enabled` = OFF lo desactiva.
- **Kaleido** (opcional): ponlo antes de AutoSwitch en alguna entrada para tener más variedad.

**Laptop RTX 5060 (32 GB, SSD): el Plan A a 1920x1080 debería ir sobrado. Pero en laptop revisa esto SÍ O SÍ:**
- [ ] **Siempre conectada al cargador.** Con batería la GPU baja mucho la potencia.
- [ ] Windows → Configuración → Sistema → Pantalla → **Gráficos** → agrega `Magic.exe` → **Alto rendimiento (NVIDIA)**.
      También en Panel de control NVIDIA → Administrar configuración 3D → Configuración de programa → Magic → "Procesador NVIDIA de alto rendimiento".
      Si no lo haces, Magic puede correr en la gráfica integrada (Optimus) y se va a arrastrar.
      **Intel Core Ultra 9 = tiene gráfica Intel integrada, así que esto aplica seguro.**
- [ ] Si la laptop tiene **MUX switch** (en la app del fabricante o BIOS: "GPU dedicada", "dGPU only", "Ultimate", "Discrete"), actívalo y reinicia.
      Así la NVIDIA maneja todo, incluida la salida HDMI al proyector. Es lo más estable para 6 h.
- [ ] En Panel NVIDIA → Administrar configuración 3D: **Modo de administración de energía = Preferir rendimiento máximo** y **Sincronización vertical = Activada** (evita tearing en el proyector).
- [ ] Los Core Ultra mezclan núcleos P y E. Con "Mejor rendimiento" y Magic en primer plano Windows le da los núcleos P. No minimices Magic ni abras navegadores pesados durante el set.
- [ ] Modo de energía de Windows: **Mejor rendimiento**. Si la laptop tiene su propia app (Armoury/Vantage/etc.), ponla en Turbo/Performance.
- [ ] Proyector por HDMI en modo **Extender** (no duplicar). Manda la salida de Magic a pantalla completa en el proyector y deja la interfaz en la laptop.
- [ ] Driver NVIDIA reciente instalado ANTES del evento (no actualizar en el venue).
- [ ] Cuida la ventilación (nada de mantel debajo). 6 h a carga sostenida calientan.

**Costo medido a 1920x1080** (en una RTX 2070; tu 5060 debería ir igual o mejor):
Silhouettes ~9 ms · HoloFace ~4 ms · RobotHead ~3 ms · HoloSphere ~0.7 ms · Tunnel3D ~0.7 ms · filtros, AutoSwitch y DJDrop < 0.15 ms c/u.
Plan A completo ≈ 18 ms/frame ≈ 55-60 fps, más lo que cueste decodificar los videos.
**Modo calidad extra**: RobotHead, HoloFace y Tunnel3D tienen el parámetro `aa` (1 = normal, 2 = antialiasing 4x, bordes perfectos, cuesta 4x).
Úsalo en el Plan B (una escena a la vez), o en el Plan A solo en Tunnel3D. En Silhouettes, `godrays` controla la intensidad de los rayos de luz entre los cuerpos.

**Rendimiento**: en el Plan A los 6 generadores se calculan todos al mismo tiempo. Si aun así baja de ~30 fps:
1) Pon la resolución de salida de Magic en **1280x720** (proyectado se ve igual).
2) Quita HoloFace o Silhouettes (son los más pesados) y baja `count`.
3) Pasa al Plan B.

## 4. Plan B, ligero (si la GPU es modesta)
Arma una **escena** por look (cada escena = un generador o VideoFolder + filtro + DJDrop al final) y agrégalas al **Playlist**.
Solo se calcula la escena activa. Cambia de escena con **Ctrl+]** / **Ctrl+[** o por MIDI.

## 5. Mapa rápido de qué hace el audio en cada uno
| Módulo | Graves | Medios | Agudos |
|---|---|---|---|
| RobotHead | abre mandíbula, empuje y temblor de cámara | gira la cabeza | ojos y láser |
| HoloFace | pulso y boca | glitch por rebanadas | scanlines y chispas |
| Silhouettes | flash del contraluz y saltos | brazos arriba, giro de rayos | estrobo |
| Tunnel3D | empujón de cámara y anillos | rotación | chispas |
| HoloSphere_Overlay | infla y deforma | giro | picos |
| AudioWarp | bulge/zoom + flash | ondas líquidas | RGB split + glitch |
| NeonEdges | brillo del neón | deja ver más el video original | cambio de color |
| VideoCube3D | escala del cubo | velocidad de giro | bordes de neón |
| Kaleido | zoom | rotación | más segmentos |

**Color de marca (naranja Osky)**: `hue` = **0.06-0.08**. Con `drift` > 0 el color va rotando muy lento durante la noche. Ponlo en 0 si quieres siempre naranja.

## 6. Pensado para 6 horas
- Todos los shaders usan un reloj cíclico, así que no se degradan ni "tiemblan" después de horas (problema típico de precisión).
- AutoSwitch6 nunca repite la misma fuente dos veces seguidas.
- **Ensayo**: deja correr el patch 10 minutos con música antes de abrir puertas. Revisa fps, la calibración de audio y que el `force` de DJDrop funcione.

## 7. La IA de Magic
La función de IA (generar o editar ISF con prompt) usa modelos en la nube y es de pago por uso, así que asume que **necesita internet**.
Si quieres generar algo con IA, hazlo ANTES, con internet: el `.fs` generado se guarda en disco y después funciona offline.
