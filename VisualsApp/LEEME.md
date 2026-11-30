# OskyVisuals 1.0: guía rápida

App propia y standalone para visuales audiorrítmicos. No necesita Magic, Resolume, internet ni permisos de administrador.

## Instalar (en la laptop Windows)
1. Copia `OskyVisuals-Setup-1.0.0.exe` y ejecútalo.
   - Windows SmartScreen puede decir "Windows protegió su PC", porque el instalador no tiene firma comercial. Da clic en **Más información → Ejecutar de todas formas**.
2. Se instala en tu usuario y crea un acceso directo en el Escritorio.
   - Plan B sin instalar: descomprime `OskyVisuals-Portable-win64.zip` y abre `OskyVisuals.exe`.

## Antes del evento (una vez)
- Windows → Configuración → Pantalla → **Gráficos** → agrega `OskyVisuals.exe` → **Alto rendimiento (NVIDIA)**.
  La app ya pide la GPU potente por sí sola, pero así queda garantizado.
- Laptop conectada al cargador, modo de energía "Mejor rendimiento", proyector en modo **Extender**.
- Interfaz de audio USB: en sus Propiedades de Windows, **desactiva "Mejoras de audio"**.

## Usar
1. **Pantalla de salida**: elige el proyector. Siempre se renderiza a **1920x1080**.
2. **Entrada de audio**: elige tu interfaz USB o line in. Los medidores de Graves/Medios/Agudos deben moverse con la música.
   - La ganancia es **automática**: se adapta sola al volumen del mixer.
3. **Carpeta de videos**: elige la carpeta. Formato ideal: **MP4 H.264 1080p**; también acepta MOV, WebM y MKV.
4. **▶ INICIAR SALIDA**. Listo: rota escenas sola, cambia en el golpe del bombo y alterna tus videos con efectos y los 3D (robot, cara, siluetas, túnel).
5. Marca "Iniciar la salida automáticamente al abrir la app" para que arranque sola en el siguiente uso.

## Teclas (con la ventana de salida activa)
| Tecla | Acción |
|---|---|
| Espacio / → | siguiente escena |
| D | mostrar tu foto ahora |
| T | prender/apagar texto |
| B | blackout (fundido a negro) |
| H | info: fps, escena, niveles |
| Esc | cerrar la salida |

Todo también está como botón en el panel de control.

## Ajustes
- **Mezcla videos ↔ 3D**: porcentaje de escenas con tus videos.
- **Segundos por escena** (45 por defecto). El cambio espera al siguiente golpe del bombo.
- **Escenas activas**: palomea o quita cada look.
- **Aparición del DJ**: cada 20 min, 6 s, en un momento al azar. Se puede cambiar la imagen.
- **Texto en pantalla**: contenido (varias líneas), fuente, tamaño, color, color del brillo, posición, opacidad y animación (fija, pulso con graves, glitch o marquesina). Trae botones de frases rápidas.
- **Color de marca**: naranja por defecto. **Deriva**: hace que el color rote lento durante la noche.
- Todo se guarda solo y se aplica en vivo.

## Si algo falla
- "Sin señal / modo demo" en el panel: no llega audio. Revisa el cable, la salida del mixer o la entrada elegida. Mientras tanto, la app sigue animando a 124 BPM.
- Un video aparece en la lista de errores: su códec no es compatible. Conviértelo a MP4 H.264.
- FPS bajos: revisa que esté en la NVIDIA, o quita "Siluetas" de las escenas activas (es la más pesada).
