# Manual de Usuario / User Manual — TalkativeToon

> **Idioma / Language:** [Español](#español) | [English](#english)

---

## Español

### Bienvenido a TalkativeToon
**TalkativeToon** es una aplicación ligera para *PNGTubers* en **Windows y Linux** que mueve la boca de tu personaje en tiempo real según los sonidos del micrófono, manteniendo el cuerpo (estático o animado en bucle) completamente independiente.

- **Sitio web y descargas:** https://migueldp4.github.io/TalkativeToon/
- **Apoyar el proyecto (Ko-fi):** https://ko-fi.com/magnusforce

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
- **Escala y encuadre del avatar completo (Cuerpo + Boca juntos):**
  - Ajusta **Escala del Avatar** (`0.01x` hasta `20.0x`, ideal para pantalla completa) y **Posición X / Y en Stage** desde la pestaña *Escenario (Stage)*, o usa directamente la **rueda del ratón para hacer zoom** y **arrastra con el ratón** dentro de la ventana Stage.
  - Todos los sliders de la aplicación (Stage, Audio, Poses/Bocas y Colgantes) incluyen una **casilla numérica** al lado para escribir el valor exacto directamente (solo acepta números).
  - La boca es hija del cuerpo: al agrandar o mover el avatar completo, la boca se escala y se mueve exactamente junto con él.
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
5. **Ajuste fino anti-parpadeo (con explicaciones y barras en vivo):**
   - **Noise Gate (dB):** La barra de volumen superior está alineada 1:1 con este slider y se pone verde al detectar tu voz. Colócalo justo a la derecha de tu ruido ambiental.
   - **Hold Time (ms):** Muestra una barra de *bloqueo anti-parpadeo* cada vez que cambia de boca. Súbelo si la boca cambia demasiado rápido.
   - **Release de silencio (ms):** Muestra una barra de *cuenta regresiva* antes de cerrar la boca en pausas cortas entre sílabas.
   - **Margen de histéresis:** Muestra la *ventaja de confianza* del siguiente fonema; valores más altos dan una boca más estable, valores más bajos la hacen más sensible.

---

### 4. Poses, Cuerpos Animados y Herencia de Bocas (Capas Independientes)
En la pestaña **Poses y Capas**:
1. **Gestión de Poses:** Crea nuevas poses (ej. *Normal*, *Feliz*, *Enojada*), duplícalas, renómbralas o elimínalas. Haz clic en cualquier pose para activarla al instante.
2. **Capa de Cuerpo (Loop continuo):**
   - **Cargar PNG / WebP / APNG / GIF:** Selecciona una imagen estática o animación con transparencia (**WebP animado** y **APNG** recomendados por calidad y transparencia suave).
   - **Cargar Secuencia PNG:** Selecciona múltiples archivos `.png` numerados y ajusta la **Velocidad de Secuencia (FPS)** (1 a 60 FPS).
   - **Cargar Video (`.webm` / `.mp4`):** Sube loops ligeros en `.webm` (con transparencia nativa) o `.mp4` (con casilla opcional **Quitar fondo verde / Chroma Key**). *(Requiere tener `ffmpeg` instalado en tu sistema).*
   - **Usar Avatar por Defecto:** Quita el cuerpo personalizado y regresa al avatar integrado.
   - Si el cuerpo es animado, correrá en **bucle infinito** sin reiniciarse nunca cuando cambie la boca.
3. **Hotkeys Globales de Pose (Toggle y Hold):**
   - Escribe una combinación en **Hotkey Global de Pose** (ej. `Ctrl+Alt+1`, `F8`, `Shift+H`), elige **Toggle** (cambia y se queda) o **Hold** (solo activa mientras mantienes presionada la tecla y regresa a tu pose anterior al soltar) y presiona **Aplicar**. Funciona incluso mientras juegas o usas OBS.
4. **Efectos de Pose (Rebote y Parpadeo):**
   - **Rebote al hablar (Bounce / Squash):** Actívalo por pose y ajusta su intensidad para un rebote sutil al comenzar a hablar.
   - **Parpadeo aleatorio automático:** Actívalo en poses estáticas (o en el avatar por defecto) y opcionalmente carga tu PNG de ojos cerrados.
5. **Exportar e Importar Avatares (`.ttoon`):**
   - Usa **Exportar .ttoon** para guardar todo tu avatar (poses, imágenes, secuencias, bocas, offsets y hotkeys) en un solo archivo portable entre Windows y Linux, e **Importar .ttoon** para cargarlo en cualquier equipo.
6. **Posición y Escala de la Boca (por Pose):**
   - Ajusta `Posición X`, `Posición Y`, `Escala X`, `Escala Y` y `Rotación (°)` independientemente para cada pose, o **arrastra la boca directamente con el ratón** sobre la vista previa en la pestaña *Escenario (Stage)*.
7. **Bocas por Fonema (Herencia Base → Pose y Limpieza):**
   - Presiona **Base** junto a cualquier fonema para asignar su PNG/WebP global (heredado automáticamente por todas las poses), o presiona **`✕`** para quitar la boca Base y volver a la boca vectorial integrada.
   - Presiona **Pose** si deseas sobrescribir ese fonema solo en la pose activa, o **Heredar** para eliminar la sobrescritura.

---

### 5. Accesorios Colgantes con Físicas 2D (Pelo, Aretes, Ropa)
En la pestaña **Colgantes (Físicas)** (pensada para empezar en 3 pasos sencillos):
1. **Agrega tu pieza:** Haz clic en **Agregar Colgante (PNG / WebP)** y selecciona un PNG transparente (por ejemplo, un arete, mechón de cabello o bufanda).
2. **Elige un estilo rápido (1 clic):** Selecciona **Arete / Joyería** *(Sólido)*, **Cabello largo** *(Tela flexible)*, **Ropa / Bufanda** *(Tela)* o **Accesorio rígido** *(Sólido)*. Puedes presionar **Probar Sacudida** para ver inmediatamente cómo se mueve en el Stage.
3. **Coloca el ancla y la capa:** Elige si va **Detrás del cuerpo** (cabello trasero, capa) o **Delante del cuerpo** (aretes, flequillo, collar), y ajusta **Ancla X / Y** y **Tamaño**. Si quieres ajustar física a detalle, abre el panel opcional **Ajustes avanzados de física**.

---

### 6. Configuración: Tema, Idioma y Persistencia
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

- **Website & Downloads:** https://migueldp4.github.io/TalkativeToon/
- **Support the project (Ko-fi):** https://ko-fi.com/magnusforce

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
- **Full Avatar Scale & Framing (Body + Mouth together):**
  - Adjust **Avatar Scale** (`0.01x` up to `20.0x` for full-screen framing) and **Stage Offset X / Y** in the *Stage Window* tab, or use the **mouse wheel to zoom** and **click-and-drag** directly inside the Stage window.
  - Every slider across the entire app (Stage, Audio, Poses/Mouths, and Dangling) includes a paired **numeric input box** so you can type exact values directly (numbers only).
  - The mouth is a child of the body container: scaling or moving the full avatar moves and scales the mouth proportionally with it.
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
5. **Anti-flicker fine tuning (with plain explanations & live visual bars):**
   - **Noise Gate (dB):** The live volume meter above is aligned 1:1 with this slider and turns green when your voice crosses it. Place it just past your room noise.
   - **Hold Time (ms):** Displays a live *hold lock* bar whenever the mouth switches. Raise it if the mouth flickers too fast.
   - **Silence Release Time (ms):** Displays a live *mouth-close delay* progress bar during short pauses between syllables.
   - **Hysteresis Margin:** Displays the live *confidence lead* of the next phoneme; higher values make the mouth steadier, lower values make it more responsive.

---

### 4. Poses, Animated Bodies & Mouth Inheritance (Independent Layers)
In the **Poses & Layers** tab:
1. **Manage Poses:** Create new poses (e.g., *Normal*, *Happy*, *Angry*), duplicate, rename, or delete them. Click any pose to switch to it immediately.
2. **Body Layer (Continuous Loop):**
   - **Load PNG / WebP / APNG / GIF:** Pick a static image or alpha-transparent animation (**animated WebP** and **APNG** are recommended for best quality and smooth edges).
   - **Load PNG Sequence:** Select multiple numbered `.png` files and adjust **Sequence Speed (FPS)** (1–60 FPS).
   - **Load Video (`.webm` / `.mp4`):** Load lightweight `.webm` loops (with native alpha transparency) or `.mp4` loops (with optional **Remove green background / Chroma Key** toggle). *(Requires `ffmpeg` installed on your system).*
   - **Use Default Avatar:** Clear the custom body to return to the built-in avatar.
   - Animated bodies loop seamlessly forever and never restart when your mouth changes phonemes.
3. **Global Pose Hotkeys (Toggle & Hold):**
   - Enter a shortcut in **Global Pose Hotkey** (e.g., `Ctrl+Alt+1`, `F8`, `Shift+H`), pick **Toggle** (switch and stay) or **Hold** (active only while held, then returns to your previous pose), and click **Apply**. Works even while gaming or using OBS.
4. **Pose Effects (Bounce & Blink):**
   - **Speech Bounce / Squash:** Enable per pose and tune intensity for a subtle hop when you start speaking.
   - **Automatic random blinking:** Enable on static poses (or on the built-in default avatar) and optionally assign a closed-eyes PNG.
5. **Export & Import Avatars (`.ttoon`):**
   - Click **Export .ttoon** to bundle all poses, bodies, mouths, transforms, and hotkeys into a single portable file for Windows and Linux, and **Import .ttoon** to load it anywhere.
6. **Mouth Position & Scale (Per Pose):**
   - Tune `Offset X`, `Offset Y`, `Scale X`, `Scale Y`, and `Rotation (°)` independently per pose, or **drag the mouth directly with your mouse** on the preview canvas in the *Stage Window* tab.
7. **Phoneme Mouths (Base → Pose Inheritance & Clear):**
   - Click **Base** next to any phoneme to assign a default PNG/WebP sprite inherited by all poses, or click **`✕`** to clear the Base mouth and revert to the built-in vector mouth.
   - Click **Pose** to override that phoneme only for the active pose, or **Inherit** to remove the override.

---

### 5. Dangling Accessories with 2D Physics (Hair, Earrings, Clothes)
In the **Dangling (Physics)** tab (designed as a 3-step beginner workflow):
1. **Add your piece:** Click **Add Dangling Piece (PNG / WebP)** and pick a transparent PNG (e.g., an earring, hair strand, or scarf).
2. **Pick a 1-click preset:** Choose **Earring / Jewelry** *(Solid)*, **Long Hair** *(Flexible Cloth)*, **Cloth / Scarf** *(Cloth)*, or **Rigid Accessory** *(Solid)*. Click **Test Shake** anytime to preview the motion live on Stage.
3. **Set anchor & layer:** Choose **Behind body** (back hair, cape) or **In front of body** (earrings, bangs, necklace), then tune **Anchor X / Y** and **Size**. Expand the optional **Advanced physics tuning** panel only if you want fine-grained control.

---

### 6. Settings: Theme, Language & Persistence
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
