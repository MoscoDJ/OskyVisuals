# OskyVisuals

Visuales audiorrítmicos automáticos para DJ sets largos: robots, caras y siluetas en 3D, tus videos con efectos, texto en pantalla y apariciones del DJ, todo reaccionando a graves, medios y agudos desde la entrada de audio.

## Contenido

| Carpeta | Qué es |
|---|---|
| [`VisualsApp/`](VisualsApp/) | **App standalone (Electron + WebGL2)** para Windows/Linux. Salida 1920x1080 a la pantalla elegida, entrada de audio seleccionable con ganancia automática, rotación de escenas sincronizada al bombo, texto en pantalla y foto del DJ. Guía: [`VisualsApp/LEEME.md`](VisualsApp/LEEME.md) |
| [`MagicExpress/`](MagicExpress/) | Paquete de shaders **ISF** para Magic Music Visuals (u otro host ISF) con su guía: [`MagicExpress/LEEME_GUIA_RAPIDA.md`](MagicExpress/LEEME_GUIA_RAPIDA.md) |

Los shaders de `VisualsApp/shaders/` son los mismos ISF; la app carga cualquier `.fs` que pongas ahí.

## Desarrollo

```bash
cd VisualsApp
npm install
npm start                      # correr en modo desarrollo
npm run dist:win               # instalador + zip portable de Windows en VisualsApp/dist/
```

`dist:win` compila sin Wine: `electron-packager` para Windows, `resedit` pone el icono y la versión al `.exe`, y el instalador sale de `build/installer.nsi` con el `makensis` nativo de Linux que descarga electron-builder (`~/.cache/electron-builder/nsis-3.0.4.1/...`).

### Pruebas automáticas
```bash
./scripts/make-test-media.sh   # videos y audio sintéticos (ffmpeg)
OSKY_TEST=1 npx electron . --no-sandbox --ozone-platform=x11 \
  --use-fake-device-for-media-stream --use-file-for-fake-audio-capture=$PWD/test/kick.wav
```
El modo `OSKY_TEST` abre la salida en una ventana, guarda capturas en `test/out/` e imprime fps, escena y niveles de audio. Variables: `OSKY_SHARE` (0-1, proporción de videos), `OSKY_SCENE` (segundos por escena), `OSKY_TEXT`, `OSKY_TEXTSTYLE`, `OSKY_SHOTS`.

## Licencia

**PolyForm Noncommercial 1.0.0** ([`LICENSE`](LICENSE)). La foto, el icono y la marca *Osky / OskyVisuals* están excluidos ([`NOTICE.md`](NOTICE.md)).

- ✅ **Gratis** para uso personal y sin fines de lucro: practicar, aprender, proyectos personales o eventos sin cobro.
- 💼 **Uso comercial con licencia**: eventos o presentaciones pagadas, clubs, venues, productoras, integración en productos o servicios, reventa.
  Para una licencia comercial, escribe a [MoscoDJ en GitHub](https://github.com/MoscoDJ).

## Ideas pendientes
- Animación propia del DJ (personaje/avatar) que baile al ritmo de la música.
