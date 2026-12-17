# Manual de Usuario / User Manual — TalkativeToon

> **Idioma / Language:** [Español](#español) | [English](#english)

---

## Español

### Bienvenido a TalkativeToon
**TalkativeToon** es una aplicación ligera para *PNGTubers* en **Windows y Linux** que mueve la boca de tu personaje en tiempo real según los sonidos del micrófono, manteniendo el cuerpo (estático o animado en bucle) completamente independiente.

---

### 1. Cómo Ejecutar TalkativeToon (Versión de Desarrollo — Fase 1)
1. Asegúrate de tener instalado el **.NET 8 SDK**.
2. Abre una terminal dentro de la carpeta del repositorio `TalkativeToon` y ejecuta:
   ```bash
   dotnet run --project src/TalkativeToon.App
   ```
3. Se abrirá el **Panel de Control** con el tema oscuro de **Kroma Lab** por defecto y en el idioma detectado automáticamente de tu sistema operativo.

---

### 2. Ventana de Escenario (Stage) para OBS
En la pestaña **Escenario (Stage)** y en el botón superior derecho **Abrir Ventana Stage**:
- **Abrir / Cerrar Stage:** Abre una ventana independiente dedicada exclusivamente al personaje para capturarla en OBS Studio.
- **Fondo del Stage:** Elige entre:
  - **Transparente (Alfa)** para captura directa con transparencia.
  - **Chroma Verde (`#00FF00`)**, **Chroma Magenta (`#FF00FF`)** o **Chroma Azul (`#0000FF`)** para usar el filtro *Fondo Chroma* en OBS.
  - **Color personalizado:** Ingresa cualquier código HEX (ej. `#1C7293`).
- **Opciones de ventana:**
  - *Mantener siempre visible (Always on Top)*.
  - *Ocultar bordes de ventana* (modo sin barra de título).
  - *Voltear personaje horizontalmente* (efecto espejo).
- **Simular fonema en Stage:** Haz clic en los botones de los 9 visemas integrados (`BMP`, `AE`, `CDGKNSTXYZ`, `R`, `TH`, `O`, `QW`, `L`, `FV`) para probar en tiempo real cómo cambia la boca ilustrada del avatar por defecto tanto en la vista previa como en la ventana Stage.

---

### 3. Micrófono en Vivo y Calibrador de Perfil de Voz (Motor MFCC)
En la pestaña **Audio y Voz** (o desde el botón superior **Iniciar Micrófono**):
1. **Selecciona tu micrófono:** Elige tu dispositivo de entrada en la lista desplegable (se guarda automáticamente para la próxima vez) y presiona **Iniciar Micrófono**.
2. **Ajusta el Noise Gate:** Observa la barra de **Nivel de entrada en vivo (dB)** mientras estás en silencio y mientras hablas. Coloca el **Umbral Noise Gate** justo por encima del ruido ambiental para que la boca permanezca en `BMP` (cerrada) cuando no hablas.
3. **Prueba inmediata con el avatar integrado:** Incluso antes de calibrar, habla al micrófono y verás cómo la boca del personaje integrado se mueve en tiempo real en la vista previa y en la **Ventana Stage**.
4. **Calibra tu voz (recomendado para máxima precisión):**
   - En el panel **Calibrador de Perfil de Voz**, presiona **Calibrar** junto a cada visema (`AE`, `CDGKNSTXYZ`, `R`, `TH`, `O`, `QW`, `L`, `FV`) y pronuncia sostenidamente ese sonido durante ~1.2 segundos.
   - Al terminar, el fonema cambiará a **Calibrado** y tu Perfil de Voz se guardará automáticamente.
   - Puedes **agregar nuevos fonemas** personalizados o eliminar cualquiera excepto `BMP` (silencio).
5. **Ajuste fino anti-parpadeo:**
   - **Hold Time (ms):** Tiempo mínimo antes de cambiar de un fonema a otro.
   - **Release de silencio (ms):** Retardo suave antes de cerrar la boca entre sílabas.
   - **Margen de histéresis:** Margen de confianza requerido para cambiar de fonema.

---

### 4. Configuración: Tema, Idioma y Persistencia
En la pestaña **Configuración**:
- **Tema visual (Kroma Lab):** Cambia al instante entre **Oscuro (Cyber-Industrial)**, **Claro (Corporativo)** o **Seguir tema del sistema**.
- **Idioma:** Por defecto está en **Automático (Idioma del sistema)** (si tu Windows/Linux está en español, inicia en español; en otro caso, en inglés). Puedes cambiar manualmente entre **Español** e **English** en cualquier momento sin reiniciar.
- **Guardado automático:** Todos tus ajustes (tema, idioma, tamaño de ventana, opciones del Stage y parámetros de audio) se guardan automáticamente en `settings.json` y se restauran al volver a abrir la aplicación.
- **Restablecer valores por defecto:** Restaura toda la configuración a sus valores originales con un solo clic.

---

### 5. Próximas Funcionalidades
- **Fase 2:** Captura de micrófono multiplataforma (MiniAudio), motor MFCC en tiempo real y calibrador de Perfiles de Voz.
- **Fase 3:** Carga de cuerpos (PNG, WebP animado, APNG, Secuencia de PNGs, GIF), poses, herencia de bocas y posicionamiento visual.
- **Fase 4:** Hotkeys globales (Toggle/Hold), parpadeo, rebote (*Bounce*) y paquetes portables `.ttoon`.
- **Fase 5:** Soporte de video `.webm` (con alfa) / `.mp4` y empaquetado final Windows/Linux.

---

## English

### Welcome to TalkativeToon
**TalkativeToon** is a lightweight *PNGTuber* desktop application for **Windows and Linux** that animates your character's mouth in real time based on microphone sounds, while keeping the body (static or looping animation) completely independent.

---

### 1. Running TalkativeToon (Development Build — Phase 1)
1. Make sure you have the **.NET 8 SDK** installed.
2. Open a terminal in the `TalkativeToon` repository folder and run:
   ```bash
   dotnet run --project src/TalkativeToon.App
   ```
3. The **Control Panel** opens in **Kroma Lab Dark Mode** by default, automatically matching your operating system language.

---

### 2. OBS Stage Window
In the **Stage Window** tab or via the top-right **Open Stage Window** button:
- **Open / Close Stage:** Launches a dedicated character window for clean OBS Studio capture.
- **Stage Background:** Choose from:
  - **Transparent (Alpha)** for direct alpha capture.
  - **Chroma Green (`#00FF00`)**, **Chroma Magenta (`#FF00FF`)**, or **Chroma Blue (`#0000FF`)** for OBS Chroma Key filters.
  - **Custom Color:** Enter any HEX code (e.g. `#1C7293`).
- **Window options:**
  - *Always on Top*.
  - *Hide window borders* (borderless mode).
  - *Flip character horizontally* (mirror mode).
- **Simulate phoneme on Stage:** Click any of the 9 built-in viseme buttons (`BMP`, `AE`, `CDGKNSTXYZ`, `R`, `TH`, `O`, `QW`, `L`, `FV`) to preview the illustrated mouths on both the mini preview and the Stage window.

---

### 3. Live Microphone & Voice Profile Calibrator (MFCC Engine)
In the **Audio & Voice** tab (or using the top **Start Microphone** button):
1. **Select your microphone:** Pick your input device from the dropdown (saved automatically across sessions) and click **Start Microphone**.
2. **Tune the Noise Gate:** Watch the **Live input level (dB)** bar while silent and while speaking. Set **Noise Gate Threshold** just above background noise so the mouth stays on `BMP` (closed) when silent.
3. **Instant test with the built-in avatar:** Even before calibrating, speak into your mic and watch the built-in character's mouth react live on both the mini preview and the **Stage Window**.
4. **Calibrate your voice (recommended for best accuracy):**
   - In the **Voice Profile Calibrator** panel, click **Calibrate** next to each viseme (`AE`, `CDGKNSTXYZ`, `R`, `TH`, `O`, `QW`, `L`, `FV`) and hold that sound steadily for ~1.2 seconds.
   - Once captured, the badge changes to **Calibrated** and your Voice Profile is saved automatically.
   - You can **add custom phonemes** or remove any non-silence phoneme (`BMP`).
5. **Anti-flicker fine tuning:**
   - **Hold Time (ms):** Minimum duration before switching to another phoneme.
   - **Silence Release Time (ms):** Smooth delay before closing the mouth between syllables.
   - **Hysteresis Margin:** Confidence margin required before switching phonemes.

---

### 4. Settings: Theme, Language & Persistence
In the **Settings** tab:
- **Visual Theme (Kroma Lab):** Switch live between **Dark (Cyber-Industrial)**, **Light (Clean Corporate)**, or **Follow System Theme**.
- **Language:** Defaults to **Automatic (System Language)** (uses Spanish on Spanish OS installations and English otherwise). You can switch manually between **Español** and **English** live without restarting.
- **Automatic Persistence:** Every change (theme, language, window size, Stage options, and audio parameters) is saved automatically to `settings.json` and restored on next launch.
- **Reset to defaults:** Restore all settings to factory defaults with one click.

---

### 5. Upcoming Features
- **Phase 2:** Cross-platform microphone capture (MiniAudio), real-time MFCC engine, and Voice Profile calibrator.
- **Phase 3:** Animated body loader (PNG, animated WebP, APNG, PNG sequences, GIF), poses, mouth inheritance, and visual mouth positioning.
- **Phase 4:** Global hotkeys (Toggle/Hold), optional blinking, speech bounce, and portable `.ttoon` avatar packages.
- **Phase 5:** Video support (`.webm` with alpha / `.mp4`) and final Windows/Linux distribution packages.
