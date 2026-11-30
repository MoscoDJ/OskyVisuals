#!/usr/bin/env bash
# Genera videos y audio de prueba para el modo OSKY_TEST (requiere ffmpeg)
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p test/videos test/out
for i in 1 2 3; do
  ffmpeg -loglevel error -y -f lavfi -i "testsrc2=size=1920x1080:rate=30,hue=h=$((i*90))" -t 20 -c:v libx264 -pix_fmt yuv420p "test/videos/clip$i.mp4"
done
# bombo a 128 BPM + hi-hats, para probar el analisis de audio con un microfono falso
ffmpeg -loglevel error -y -f lavfi -i "aevalsrc='0.9*sin(2*PI*(50+120*exp(-30*mod(t,0.46875)))*t)*exp(-9*mod(t,0.46875)) + 0.25*(random(0)*2-1)*exp(-60*mod(t+0.234,0.46875)):s=48000:d=30'" -ac 2 test/kick.wav
echo "Listo. Prueba:  OSKY_TEST=1 npx electron . --use-fake-device-for-media-stream --use-file-for-fake-audio-capture=\$PWD/test/kick.wav"
