# Ficha de Cliperino en la Microsoft Store

Las imágenes están en `publish\store\listing\` (no van al repo). Las de la 1.0 quedaron en `listing\1.0\`: en el envío, borrá las capturas viejas y subí las 7 nuevas en orden.

## Precios y disponibilidad
- Mercados: todos.
- Visibilidad: pública.
- Precio: gratis.
- Publicación: lo antes posible después de la certificación.

## Propiedades
- Categoría: **Foto y video**.
- Política de privacidad: `https://cliperino.lostdou.dev/en/privacy.html`
- Sitio web: `https://cliperino.lostdou.dev`
- Contacto de soporte: `https://github.com/dou-tools/cliperino/issues`
- Declaraciones del producto: dejar las opciones por defecto.
- Requisitos del sistema (mínimo / recomendado):
  - Teclado: sí / sí. Mouse: sí / sí.
  - Micrófono: no / no (es opcional).
  - Memoria: 4 GB / 8 GB (Cliperino y ffmpeg usan unos 600 MB con 90 s de repetición, y el juego corre al mismo tiempo).
  - DirectX: versión 11 / versión 11 (la captura de pantalla usa Direct3D 11).
  - Memoria de video, procesador y gráficos: sin especificar.

## Clasificación por edades
Cuestionario de IARC. Tipo de app: utilidad o productividad (no es un juego). Respuestas:
- Violencia, sexo, lenguaje, drogas, apuestas: no.
- ¿Los usuarios pueden comunicarse o compartir contenido dentro de la app?: no (los clips se comparten fuera de la app).
- ¿Comparte la ubicación?: no.
- ¿Permite compras digitales?: no.
- ¿Da acceso sin restricciones a internet (navegador)?: no.

Debería quedar para todas las edades.

## Paquetes
Subir `publish\store\Cliperino-1.1.0.msix` (si quedó el paquete anterior en el envío, sacalo). Familia de dispositivos: Windows 10/11 Desktop.

## Opciones de envío

### Por qué necesita runFullTrust
```text
Cliperino is a Win32 desktop app (.NET, Windows Forms) packaged as MSIX. It needs full trust to run in the system tray, register a global hotkey (RegisterHotKey), capture the screen with DXGI Desktop Duplication and Windows.Graphics.Capture, capture system audio with WASAPI loopback and the microphone, and run the bundled ffmpeg.exe to encode the video.
```

### Notas para la certificación
```text
Cliperino is an instant replay recorder that lives in the system tray. No account or sign-in is needed.

How to test:
1. Launch Cliperino. It starts recording the screen in the background and its tray icon turns red.
2. Press Ctrl+Alt+F10. The last 60 seconds are saved to Videos\Cliperino and a "Clip saved" notice appears at the top right of the screen.
3. Click the notice, or double-click the tray icon, to open the Cliperino window with all the saved clips.
4. Click a clip to play it. "Edit" opens the editor to trim it, and "Share on Discord" copies a smaller version to the clipboard.

The package includes ffmpeg (GPL v3, license in the "licenses" folder) to encode the video. The app does not connect to the internet on its own; updates come from the Microsoft Store.
```

---

## Descripción de la Store: Español

### Descripción
```text
Cliperino graba en segundo plano mientras jugás. Cuando pasa algo bueno, apretás una tecla y guarda los últimos segundos. Sin cuenta, sin publicidad y sin nube: tus clips quedan en tu PC.

GUARDÁ LO QUE YA PASÓ
Cliperino tiene siempre listos desde 5 segundos hasta 20 minutos de partida (1 minuto por defecto). Apretás Ctrl+Alt+F10 y el clip queda en tu carpeta de Videos, en una subcarpeta por juego. El atajo lo podés cambiar por la tecla que quieras.

HECHO PARA JUGAR
• Usa el codificador de tu placa de video NVIDIA, AMD o Intel, dedicada o integrada, para que el juego siga fluido. Si no hay, usa el procesador.
• Graba solo la ventana del juego o la pantalla entera.
• Captura el sonido de toda la PC o solo el del juego (en Windows 11).
• Con el micrófono activado, tu voz va en su propia pista para sacarla o editarla aparte.

TODOS TUS CLIPS EN UN LUGAR
Abrí Cliperino y tenés todos tus clips con miniatura, ordenados por día. Tus juegos aparecen a la izquierda para ver solo los de cada uno, y con un clic lo mirás en el reproductor.

EDITÁ Y COMPARTÍ
Tocá "Compartir en Discord" y Cliperino achica el clip a 10, 50 o 500 MB y lo copia: lo pegás en el chat con Ctrl+V. En el editor lo recortás en el cuadro exacto y subís o bajás el volumen de la PC y de tu voz por separado, escuchando la mezcla en vivo.

ORDENADO
Una carpeta por juego, con el nombre que elijas, y un límite de espacio opcional que manda los clips más viejos a la papelera. Y en modo claro u oscuro, como prefieras.

PRIVADO DE VERDAD
Esta versión no se conecta a internet por su cuenta: ffmpeg ya viene incluido y las actualizaciones llegan por la Microsoft Store. Lo que grabás no sale de tu PC.

GRATIS Y DE CÓDIGO ABIERTO
Cliperino es gratis y su código está publicado en GitHub con licencia MIT.
```

### Novedades de esta versión
```text
• Ventana nueva: todos tus clips con miniatura, ordenados por día, con tus juegos a la izquierda y un reproductor incluido.
• Compartir en Discord: con un botón achica el clip a 10, 50 o 500 MB y lo copia para pegarlo en el chat.
• Volumen de la PC y del micrófono, en Ajustes y en el editor, con la mezcla en vivo mientras reproducís.
• Los Ajustes ahora están dentro de la ventana de Cliperino.
• Menú de la bandeja más simple.
```

### Características del producto
```text
Guarda los últimos segundos con una tecla, de 5 segundos a 20 minutos
```
```text
Todos tus clips en una ventana, ordenados por día y por juego
```
```text
Codifica con la placa de video: NVIDIA, AMD o Intel
```
```text
Graba solo la ventana del juego o la pantalla entera
```
```text
Sonido de toda la PC o solo del juego
```
```text
Tu voz en su propia pista
```
```text
Editor para recortar en el cuadro exacto y ajustar el volumen de cada pista
```
```text
Compartí en Discord con un botón: 10, 50 o 500 MB
```
```text
Una carpeta por juego y límite de espacio opcional
```
```text
Sin cuenta, sin publicidad y sin nube
```
```text
Modo claro y oscuro
```
```text
Gratis y de código abierto
```

### Capturas (Escritorio) y sus leyendas
1. `es\1-game.png`
   ```text
   Apretás Ctrl+Alt+F10 y se guarda lo que acaba de pasar.
   ```
2. `es\2-library.png`
   ```text
   Todos tus clips en un lugar, ordenados por día y por juego.
   ```
3. `es\3-discord.png`
   ```text
   Compartí en Discord con un botón: queda copiado para pegarlo con Ctrl+V.
   ```
4. `es\4-editor.png`
   ```text
   Recortá el clip y ajustá el volumen de la PC y de tu voz por separado.
   ```
5. `es\5-settings.png`
   ```text
   Elegí qué grabar: solo el juego o la pantalla entera, con vista previa en vivo.
   ```
6. `es\6-audio.png`
   ```text
   Elegí qué se escucha en el clip y a qué volumen.
   ```
7. `es\7-light.png`
   ```text
   En modo claro u oscuro: sigue a tu Windows o elegís vos.
   ```

### Logos de la Store
- Arte de póster 9:16 (1440×2160): `poster-1440x2160.png`
- Arte de caja 1:1 (2160×2160): `caja-2160x2160.png`
- Ícono de la app 1:1 (300×300): `icono-300x300.png`
- 1:1 de 150×150 y 71×71: vacíos (usa los del paquete).
- Arte 16:9 "super hero" (1920×1080, opcional): `hero-1920x1080.png`

### Descripción breve
```text
Repetición instantánea gratis para Windows. Graba en segundo plano mientras jugás y, cuando pasa algo bueno, apretás una tecla y guarda los últimos segundos. Sin cuenta, sin publicidad y sin nube.
```

### Términos de búsqueda
```text
repetición instantánea
```
```text
grabar juegos
```
```text
clips de juegos
```
```text
grabador de pantalla
```
```text
grabar partidas
```
```text
grabar pantalla
```
```text
replay
```

### Requisitos adicionales del sistema
Hardware mínimo:
```text
Windows 10 versión 2004 o posterior, de 64 bits
```
```text
Placa de video NVIDIA, AMD o Intel para codificar sin cargar el procesador (sin placa, usa el procesador)
```
```text
Unos 150 MB de disco por minuto de clip a 1080p y 60 FPS
```
Hardware recomendado:
```text
Windows 11, para grabar solo el sonido del juego
```

### Copyright e información de marcas
```text
© 2026 LostDou
```

### Términos de licencia adicionales
```text
Cliperino es software libre con licencia MIT: https://github.com/dou-tools/cliperino/blob/main/LICENSE
Incluye ffmpeg, que tiene su propia licencia (GPL v3). Su licencia y el enlace a su código fuente están en la carpeta "licenses" de la app.
Términos de uso: https://cliperino.lostdou.dev/terminos.html
```

### Desarrollado por
```text
LostDou
```

---

## Store listing: English

### Description
```text
Cliperino records in the background while you play. When something good happens, you press a key and it saves the last few seconds. No account, no ads, no cloud: your clips stay on your PC.

SAVE WHAT ALREADY HAPPENED
Cliperino always keeps from 5 seconds to 20 minutes of gameplay ready (1 minute by default). Press Ctrl+Alt+F10 and the clip lands in your Videos folder, in a subfolder per game. You can change the shortcut to any key you like.

MADE FOR GAMING
• Uses the encoder on your NVIDIA, AMD or Intel graphics card, dedicated or integrated, so your game stays smooth. If there isn't one, it uses the processor.
• Records just the game window or the whole screen.
• Captures the sound of the whole PC or just the game (on Windows 11).
• With the microphone on, your voice gets its own track so you can remove it or edit it separately.

ALL YOUR CLIPS IN ONE PLACE
Open Cliperino and all your clips are there with thumbnails, sorted by day. Your games are listed on the left to see only theirs, and one click plays a clip in the built-in player.

EDIT AND SHARE
Hit "Share on Discord" and Cliperino shrinks the clip to 10, 50 or 500 MB and copies it: paste it in the chat with Ctrl+V. In the editor you trim it on the exact frame and turn the PC and your voice up or down separately, hearing the mix live.

TIDY
One folder per game, named the way you want, and an optional space limit that sends the oldest clips to the Recycle Bin. And in light or dark mode, whichever you like.

TRULY PRIVATE
This version doesn't go online on its own: ffmpeg comes included and updates arrive through the Microsoft Store. What you record never leaves your PC.

FREE AND OPEN SOURCE
Cliperino is free and its source code is published on GitHub under the MIT license.
```

### What's new in this version
```text
• New window: all your clips with thumbnails, sorted by day, with your games on the left and a built-in player.
• Share on Discord: one button shrinks the clip to 10, 50 or 500 MB and copies it to paste in the chat.
• PC and microphone volume, in Settings and in the editor, with a live mix while it plays.
• Settings are now part of the Cliperino window.
• Simpler tray menu.
```

### Product features
```text
Saves the last few seconds with one key, from 5 seconds to 20 minutes
```
```text
All your clips in one window, sorted by day and by game
```
```text
Encodes on your graphics card: NVIDIA, AMD or Intel
```
```text
Records just the game window or the whole screen
```
```text
Sound from the whole PC or just the game
```
```text
Your voice on its own track
```
```text
Editor to trim on the exact frame and set the volume of each track
```
```text
Share on Discord with one button: 10, 50 or 500 MB
```
```text
One folder per game and an optional space limit
```
```text
No account, no ads, no cloud
```
```text
Light and dark mode
```
```text
Free and open source
```

### Screenshots (Desktop) and captions
1. `en\1-game.png`
   ```text
   Press Ctrl+Alt+F10 and what just happened is saved.
   ```
2. `en\2-library.png`
   ```text
   All your clips in one place, sorted by day and by game.
   ```
3. `en\3-discord.png`
   ```text
   Share on Discord with one button: it's copied, ready to paste with Ctrl+V.
   ```
4. `en\4-editor.png`
   ```text
   Trim the clip and set the PC and voice volume separately.
   ```
5. `en\5-settings.png`
   ```text
   Choose what to record: just the game or the whole screen, with a live preview.
   ```
6. `en\6-audio.png`
   ```text
   Choose what you hear in the clip and how loud.
   ```
7. `en\7-light.png`
   ```text
   Light or dark mode: it follows Windows or you pick.
   ```

### Store logos
- 9:16 Poster art (1440×2160): `poster-1440x2160.png`
- 1:1 Box art (2160×2160): `caja-2160x2160.png`
- 1:1 App tile icon (300×300): `icono-300x300.png`
- 1:1 150×150 and 71×71: leave empty (the package icons are used).
- 16:9 Super hero art (1920×1080, optional): `hero-1920x1080.png`

### Short description
```text
Free instant replay for Windows. It records in the background while you play and, when something good happens, you press a key and it saves the last few seconds. No account, no ads, no cloud.
```

### Search terms
```text
instant replay
```
```text
game clips
```
```text
game recorder
```
```text
screen recorder
```
```text
gameplay recorder
```
```text
clip recorder
```
```text
replay buffer
```

### Additional system requirements
Minimum hardware:
```text
Windows 10 version 2004 or later, 64-bit
```
```text
NVIDIA, AMD or Intel graphics card to encode without loading the processor (without one, it uses the processor)
```
```text
About 150 MB of disk space per minute of clip at 1080p and 60 FPS
```
Recommended hardware:
```text
Windows 11, to record just the game's sound
```

### Copyright and trademark info
```text
© 2026 LostDou
```

### Additional license terms
```text
Cliperino is free software under the MIT license: https://github.com/dou-tools/cliperino/blob/main/LICENSE
It includes ffmpeg, which has its own license (GPL v3). Its license and a link to its source code are in the app's "licenses" folder.
Terms of use: https://cliperino.lostdou.dev/en/terms.html
```

### Developed by
```text
LostDou
```
