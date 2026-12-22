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

### 4. Estudio de Avatar: Poses, Árbol de Nodos 2D, Grupos y Cadenas
En la pestaña unificada **Avatar (Poses y Nodos)** tienes un estudio en 3 columnas:
1. **Columna Izquierda — Poses y Árbol Visual de Nodos:**
   - **Poses y `.ttoon`:** Crea, duplica, elimina o cambia de pose, y exporta/importa tu avatar completo en formato portable `.ttoon` (también acepta `.ttoon.zip` / `.zip` y es 100% compatible con v1). Si el avatar importado trae fonemas personalizados que aún no existen en tu Perfil de Voz, se crean automáticamente con una alerta ámbar para recordarte calibrarlos en *Audio y Voz*, donde todos los fonemas sin calibrar aparecen resaltados en ámbar (`⚠ Sin calibrar`).
   - **Árbol de Nodos puro (expandible + arrastrar y soltar):** Bajo **Escena (Raíz del Árbol)** **todo es un nodo normal** —incluido **`Cuerpo Base` (`🧍`)**, **`Boca` (`👄`)**, **Grupos** y cualquier pieza— como ramas expandibles/colapsables (`▾`/`▸`) ordenadas de adelante hacia atrás por `Z-Index`. Puedes arrastrar tanto **`Cuerpo Base`** como **`Boca`** a cualquier lugar del árbol (meter la boca dentro del cuerpo, dentro de un grupo, o sobre/debajo de otros nodos). Incluso puedes agregar **múltiples bocas independientes** con **`+ Boca`**, donde cada boca tiene sus propios sprites por fonema. Agrega piezas con **`+ Nodo`**, **`+ Hijo`**, **`+ Grupo`** o **`+ Boca`**.
   - **Visibilidad rápida (`👁`):** Haz clic en el ícono de ojo de cualquier nodo o grupo para mostrarlo u ocultarlo al instante (ocultar un grupo oculta automáticamente a todos sus hijos).
   - **Deshacer / Rehacer (`Ctrl+Z` / `Ctrl+Y`):** Usa `Ctrl+Z` para deshacer (o `Ctrl+Y` / `Ctrl+Shift+Z` para rehacer) cualquier edición del avatar (mover/escalar nodos, arrastrar capas, borrar nodos, cambiar colores, poses o bocas), o usa los botones **`↶`** y **`↷`** en la barra superior.
   - **Probar Sacudida:** Simula un movimiento brusco para ver reaccionar las físicas de tus nodos y cadenas en tiempo real.
2. **Columna Central — Vista Previa Interactiva (idéntica al Stage):**
   - **Arrastra con clic izquierdo** para mover el elemento seleccionado (el avatar completo si elegiste *Cuerpo*, la boca si elegiste *Boca*, o el nodo/grupo y todos sus hijos).
   - **Usa la rueda del ratón (scroll)** para agrandar o achicar el elemento seleccionado al instante.
3. **Columna Derecha — Inspector Contextual:**
   - **Si seleccionas Cuerpo (Raíz):** Carga tu cuerpo (PNG, WebP animado, APNG, GIF, Secuencia PNG o Video `.webm`/`.mp4` con Chroma Key), configura su **Hotkey Global** (*Toggle* o *Hold*) y activa **Rebote al hablar (Bounce)** o **Parpadeo aleatorio**.
   - **Si seleccionas Boca (Fonemas):** Ajusta la posición, escala y rotación de la boca por pose y asigna las bocas **Base** (con botón **`✕`** para limpiar) o sobrescrituras por **Pose**.
   - **Si seleccionas un Nodo o Grupo:**
     - **Tipos de nodo:** *Cuerpo Base*, *Boca (fonemas independientes)*, *Grupo* (contenedor que hereda posición, escala, rotación y visibilidad a sus hijos), *Estático / Gafete* (fijo sin física), *Péndulo Sólido* (aretes/dijes rígidos), *Tela / Cabello* (cadena flexible Verlet) y *Flotante* (levitación suave).
     - **Punto de pivote (`Pivote X / Y %`):** elige exactamente alrededor de qué punto gira o cuelga el nodo (botones rápidos **Arriba**, **Centro**, **Abajo** o porcentaje exacto de `0%` a `100%`).
     - **Cadenas articuladas:** Elige cualquier otro nodo como **Nodo Padre** (o usa `+ Hijo`) para encadenar accesorios que se balancean juntos.
     - **Estilos rápidos (1 clic) y Orden de capas (Z-Index):** Elige entre *Gafete estático*, *Arete / Joyería*, *Cabello largo*, *Ropa / Bufanda* o *Flotante*, y coloca el nodo *Detrás*, *Delante* o *Sobre Boca* (con opción de mostrarlo solo en la pose activa).
     - **Paleta de colores personalizable (HEX):** Haz clic en un color para etiquetar tu nodo visualmente en el árbol, presiona **`+`** para abrir el **Selector de Color HEX / RGB** y agregar nuevos colores a tu paleta, o usa **Editar** / **Quitar** para personalizarla (se guarda automáticamente).
     - **Ajustes avanzados (opcionales):** Expande el panel colapsado para afinar Z-Index exacto, gravedad, rigidez, amortiguación, brisa, segmentos o flotación.

---

### 5. Configuración: Tema, Idioma y Persistencia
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

### 4. Avatar Studio: Poses, 2D Node Tree, Groups & Articulated Chains
In the unified **Avatar (Poses & Nodes)** tab you have a 3-column Studio workspace:
1. **Left Column — Poses & Visual Node Tree:**
   - **Poses & `.ttoon`:** Create, duplicate, delete, or switch poses, and export/import your full avatar as a portable `.ttoon` package (also accepts `.ttoon.zip` / `.zip` and is 100% backward-compatible with v1). If an imported avatar includes custom phonemes not yet in your Voice Profile, they are auto-created with an amber alert banner reminding you to calibrate them in *Audio & Voice*, where all uncalibrated phonemes are highlighted in amber (`⚠ Uncalibrated`).
   - **Pure Node Tree (expandable + drag & drop):** Under **Scene (Tree Root)**, **everything is a first-class node** —including **`Base Body` (`🧍`)**, **`Mouth` (`👄`)**, **Groups**, and any piece— as expandable/collapsible branches (`▾`/`▸`) sorted front-to-back by `Z-Index`. You can drag both **`Base Body`** and **`Mouth`** anywhere in the tree (nest Mouth inside Base Body, inside a Group, or above/below any node). You can even add **multiple independent mouths** with **`+ Mouth`**, each with its own phoneme sprites. Add pieces with **`+ Node`**, **`+ Child`**, **`+ Group`**, or **`+ Mouth`**.
   - **Quick Visibility (`👁`):** Click the eye button on any node or group to show/hide it instantly (hiding a group automatically hides all its descendants).
   - **Undo / Redo (`Ctrl+Z` / `Ctrl+Y`):** Press `Ctrl+Z` to undo (or `Ctrl+Y` / `Ctrl+Shift+Z` to redo) any avatar edit (moving/scaling nodes, drag-dropping layers, deleting nodes, changing colors, poses, or mouths), or click the **`↶`** and **`↷`** buttons in the top bar.
   - **Test Shake:** Triggers a physics impulse to preview your nodes and chains swinging live.
2. **Center Column — Interactive Live Preview (1:1 with Stage):**
   - **Left-click drag** to move the selected item (full avatar when *Body* is selected, mouth when *Mouth* is selected, or the selected node/group and all its children).
   - **Mouse wheel scroll** to scale the selected item directly on the canvas.
3. **Right Column — Contextual Inspector:**
   - **When Body (Root) is selected:** Load your body media (PNG, animated WebP, APNG, GIF, PNG Sequence, or `.webm`/`.mp4` video with Chroma Key), configure **Global Hotkeys** (*Toggle* / *Hold*), and enable **Speech Bounce** or **Random Blink**.
   - **When Mouth (Phonemes) is selected:** Fine-tune per-pose mouth transform and assign **Base** mouths (with quick **`✕`** clear button) or per-**Pose** overrides.
   - **When a Node or Group is selected:**
     - **Node types:** *Base Body*, *Mouth (independent phonemes)*, *Group* (container whose position, scale, rotation, and visibility cascade to all children), *Static / Badge* (fixed, no physics), *Solid Pendulum* (rigid swing), *Cloth / Hair* (flexible Verlet chain), and *Floating* (gentle hover).
     - **Pivot Point (`Pivot X / Y %`):** choose the exact point around which the node rotates or swings (quick **Top**, **Center**, **Bottom** buttons or exact `0%–100%` sliders).
     - **Articulated chains:** Pick any parent node under **Parent Node** (or use `+ Child`) to chain physics pieces together.
     - **1-Click Presets & Layer Order (Z-Index):** Pick *Static Badge*, *Earring / Jewelry*, *Long Hair*, *Cloth / Scarf*, or *Floating*, place it *Behind*, *In Front*, or *Over Mouth*, and optionally restrict visibility to the active pose.
     - **Customizable Color Palette (HEX):** Click a swatch to color-tag your node in the tree, click **`+`** to open the inline **HEX / RGB Color Picker** and add custom colors, or **Edit** / **Remove** swatches (saved automatically).
     - **Advanced physics (optional):** Expand the collapsed panel to tune exact Z-Index, gravity, stiffness, damping, breeze, segments, or float settings.

---

### 5. Settings: Theme, Language & Persistence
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
