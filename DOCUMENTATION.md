# Documentación Técnica / Technical Documentation — TalkativeToon

> **Idioma / Language:** [Español](#español) | [English](#english)

---

## Español

### 1. Visión General
**TalkativeToon** es una aplicación multiplataforma (Windows y Linux) desarrollada en **C# (.NET 8 LTS)** con **Avalonia UI 11.2.5** para creadores de contenido *PNGTuber*. Separa la capa del cuerpo (estático o animado en bucle) de la capa de la boca, controlando esta última en tiempo real mediante análisis espectral (**MFCC**, sin modelos de IA locales).

### 2. Arquitectura Final (v1.0.0 — Fases 1 a 5 Completas)
La solución `TalkativeToon.sln` se compone de los siguientes proyectos:
- **`src/TalkativeToon.Core`**: Modelos de dominio (`AppSettings`, `AvatarProfile`, `PoseDefinition`, `VoiceProfile`), tokens `KromaPalette`, persistencia JSON atómica (`JsonSettingsService`, `JsonVoiceProfileService`, `JsonAvatarProfileService`), empaquetado portable `.ttoon` (`ZipAvatarPackageService` con protección Zip-Slip) y sistema bilingüe `LocalizationService` (`es` / `en`).
- **`src/TalkativeToon.Audio`**: Motor espectral 100% C# puro (`MfccExtractor`, `PhonemeClassifier`, `VoiceCalibrator`, `PhonemeAudioEngine`) con telemetría visual en vivo y captura multiplataforma con **MiniAudio (`SoundFlow 1.4.2`)**. **Cero modelos de IA locales.**
- **`src/TalkativeToon.Media`**: Decodificación multiplataforma con `SkiaSharp` (**PNG estático, WebP animado, APNG, GIF y Secuencias de PNGs**), decodificación de video ligero **`.webm` (con canal alfa)** y **`.mp4`** vía `FfmpegVideoDecoder` + `ChromaKeyFilter` en C# puro, reproductor en loop `FrameLoopPlayer`, efecto de rebote `SpeechBounceController` y parpadeo aleatorio `RandomBlinkController`.
- **`src/TalkativeToon.Platform`**: Hotkeys globales multiplataforma (`HotkeyGestureParser`, `HotkeyPoseCoordinator` con modos **Toggle** y **Hold**, y `CrossPlatformGlobalHotkeyService` para Windows Win32 y Linux X11/XWayland).
- **`src/TalkativeToon.App`**: Tema **Kroma Lab**, Panel de Control completo, control vectorial `DefaultMouthView` (9 visemas), jerarquía Padre-Hijo (Cuerpo → Boca) con escala hasta pantalla completa y Ventana Stage para OBS.
- **`tests/TalkativeToon.Tests.Unit`** y **`tests/TalkativeToon.Tests.Integration`**: 71 pruebas automatizadas (61 unitarias + 10 de integración incluyendo Avalonia Headless).

### 3. Estrategia de Ramas (Git Flow) y Empaquetado (Windows / Linux)
- `development`: Rama principal de integración donde caen todos los cambios, features y pruebas.
- `main`: Rama de producción estable; recibe código validado listo para lanzamiento desde `development`.
- **Comandos de distribución Release:**
  - Windows x64: `dotnet publish src/TalkativeToon.App -c Release -r win-x64 --self-contained false -o out/win-x64`
  - Linux x64: `dotnet publish src/TalkativeToon.App -c Release -r linux-x64 --self-contained false -o out/linux-x64`

### 4. Registro de Cambios (Changelog Técnico)

#### [1.2.0-feat] - 2026-12-22 — Rama `feature/node-tree-system`: Sistema Jerárquico de Nodos 2D, Estudio Unificado de Avatar y Paleta de Colores HEX
- **Nuevo paradigma de Árbol de Escena 2D (`AvatarNode`, `AvatarNodeType`, `NodePreset`):**
  - Reemplaza el concepto plano de "colgantes" por nodos jerárquicos universales (árbol puro donde **todo es un nodo**): **Cuerpo Base** (`BaseBody`), **Boca** (`Mouth`, con soporte para **múltiples bocas independientes**, cada una con su propio mapa de sprites por fonema `MouthPaths`, empaquetado en `.ttoon`), **Grupo** (`Group`), **Estático / Gafete** (`Static`), **Péndulo Sólido** (`SolidPendulum`), **Tela / Cabello** (`Cloth` Verlet con malla de triángulos SkiaSharp) y **Flotante** (`Floating`).
  - **Herencia real Padre → Hijo (`NodeTreePhysicsEngine`):** Mover, escalar, rotar u ocultar (ícono de ojo `👁`) un nodo padre o **Grupo** transforma u oculta proporcionalmente a todos sus hijos y nietos. Anidar nodos con física forma **cadenas articuladas** con acoplamiento de inercia.
  - **Orden de capas (Z-Index) y visibilidad por pose:** Botones rápidos (*Detrás `-10`*, *Delante `+5`*, *Sobre Boca `+20`*), Z-Index numérico exacto en avanzados y opción *Mostrar solo en la pose activa* (`VisiblePoseIds`).
- **Pestaña unificada "Avatar (Poses y Nodos)" (3 columnas) + `AvatarStageCanvas` reutilizable:**
  - **Izquierda:** Selector compacto de poses (`.ttoon` Export/Import) + **Árbol Visual de Nodos** interactivo donde `Cuerpo (Raíz) [Z: 0]` y cualquier nodo con hijos actúan como ramas expandibles/colapsables (`▾` / `▸`), con todos los hijos indentados (`└`), ordenados por **`Z-Index` descendente** (más adelante arriba → más atrás abajo) y soporte completo de **arrastrar y soltar (Drag & Drop)** para subir/bajar nodos (recalculando automáticamente su `Z-Index`) o soltarlos dentro de otro nodo/Cuerpo para re-parentarlos en el árbol.
  - **Centro:** **Vista Previa Interactiva 1:1 con Stage** (`AvatarStageCanvas` con orden de dibujo ascendente por `Z-Index` y pivote real alineado) donde arrastrar con el ratón mueve el elemento seleccionado (Cuerpo, Boca o Nodo/Grupo + hijos) y la **rueda del ratón cambia su escala**.
  - **Derecha:** **Inspector Contextual** que muestra únicamente los controles del elemento seleccionado.
- **Paleta de Colores Personalizable con Color Picker HEX (`AppSettings.NodeColorPalette`):**
  - Swatches rápidos persistentes en `settings.json`, botón `+` con **Color Picker HEX (`#RRGGBB`) + deslizadores R/G/B**, edición y eliminación de colores de la paleta.
- **Compatibilidad retroactiva `.ttoon` y `avatar.json` (`SchemaVersion = 2` + `AvatarProfileMigrator`):**
  - Cualquier archivo o paquete `.ttoon` (o `.ttoon.zip` / `.zip`) v1 con `DanglingAccessories` se migra automáticamente a nodos v2 al cargarlo o importarlo, con detección de ciclos (`WouldCreateCycle`) y saneamiento de jerarquía.
  - **Auto-creación y alerta de fonemas faltantes al importar:** Si un `.ttoon` trae bocas asignadas a fonemas personalizados que no existen aún en el Perfil de Voz local, se crean automáticamente, se muestra un banner de alerta ámbar con acceso directo a *Audio y Voz*, y todos los fonemas sin calibrar se resaltan en color ámbar llamativo (`#F59E0B`) tanto en *Audio y Voz* como en la lista de bocas de *Avatar*.
- **Pila de Historial Deshacer / Rehacer (`AvatarHistoryStack`, `Ctrl+Z` / `Ctrl+Y` / `Ctrl+Shift+Z`):**
  - Historial de hasta 50 pasos con *coalescing* temporal (450 ms) para movimientos continuos de sliders y arrastres, cubriendo poses, bocas, transformaciones, nodos, reordenamiento de `Z-Index`, colores y visibilidad, con botones `↶` / `↷` en la barra superior.
  - **Punto de pivote configurable (`PivotX`, `PivotY`):** cada nodo permite elegir libremente el punto exacto alrededor del cual gira, cuelga y escala (`0%–100%` en X/Y + botones rápidos *Arriba*, *Centro*, *Abajo*).
  - **Estabilidad de físicas y renderizado con micrófono activo:** Se corrigió la causa raíz del temblor a 60 Hz al activar el micrófono: `ResolveNodeMouthBitmap` disparaba `HasCustomNodeMouth` en cada frame de audio, provocando `EvaluateAvatarNodes(0, 0, 0)` (que reiniciaba `localPhysicsAngle` a `0°` entre ticks de animación) y guardados redundantes de `avatar.json`. Ahora `NodeTreePhysicsEngine.Step(..., deltaMs: 0)` conserva intactos el ángulo actual del péndulo y la fase flotante, `OnAvatarNodeItemPropertyChanged` ignora todas las propiedades calculadas en tiempo de ejecución, y `OnPhonemeDetected` solo actualiza sprites de boca cuando realmente cambia el fonema.
- **Calidad y pruebas:** **134/134 pruebas en verde** (112 unitarias + 22 de integración incluyendo Avalonia Headless, con pruebas de invarianza de zoom, pivote `0×0`, preservación de estado con `deltaMs == 0` y re-parentado exacto), **0 advertencias**, cobertura combinada superior al **90%**.

#### [1.0.1-dev] - 2026-12-21 — Inputs Numéricos Estrictos en Todos los Sliders y Escalas Desbloqueadas
- **Control reutilizable `NumericSlider` + `NumericInputSanitizer`:** Todos los sliders de la aplicación (Stage, Audio/Voz, Poses/Bocas y Colgantes) ahora cuentan con un campo numérico estricto a la par que bloquea letras y caracteres inválidos al escribir o pegar, normaliza comas decimales (`, → .`), y permite ingresar valores por encima o por debajo del rango cómodo del slider sin que el slider los recorte.
- **Límites de escala y posición ampliados:** Escalas de boca, avatar en Stage y colgantes desbloqueadas de `0.01x` hasta `20.0x` (antes `0.2x–3.0x`), y desplazamientos `Offset / Anchor` hasta `±5000 px`.
- **Pruebas de casos borde:** Agregadas pruebas unitarias (`NumericInputSanitizerTests`) y de integración *headless* (`NumericSliderIntegrationTests`) cubriendo letras, pegado mixto, comas decimales, negativos inválidos, vacíos, `NaN`/`Infinity`, valores fuera de rango y no-coerción del slider.

#### [1.0.0-release] - 2026-12-21 — Lanzamiento Oficial `v1.0.0` en `main`, GitHub Release y GitHub Pages
- **Merge a producción (`development` → `main`):** Se integró todo el proyecto validado (79/79 pruebas en verde, 90.2% cobertura, fix oficial Win32 `RegisterHotKey`) en `main` con etiqueta `v1.0.0`.
- **GitHub Release `v1.0.0`:** Paquetes autocontenidos `TalkativeToon-v1.0.0-win-x64.zip`, `TalkativeToon-v1.0.0-linux-x64.zip` y `SHA256SUMS.txt`.
- **GitHub Pages (`main` → `/docs`):** Tabla de descargas actualizada con enlaces directos a los binarios de `v1.0.0`.

#### [1.1.2] - 2026-12-17 — Fix Windows Defender (`RegisterHotKey` oficial), CI Multiplataforma y Limpieza de Descargas
- **Reemplazo de `GetAsyncKeyState` por `RegisterHotKey` en Windows (`CrossPlatformGlobalHotkeyService.cs`):** Se eliminó el polling con `GetAsyncKeyState` y se migró a la API oficial de Microsoft (`RegisterHotKey` / `UnregisterHotKey` + hilo de mensajes Win32 `WM_HOTKEY`) con soporte completo para modos **Toggle** y **Hold**, evitando falsos positivos heurísticos de Windows Defender.
- **GitHub Actions CI (`.github/workflows/ci-release.yml`):** Pipeline automatizado que compila y ejecuta todas las pruebas en `windows-latest` y `ubuntu-latest`.
- **Limpieza de `docs/index.html`:** Se retiró el enlace temporal a `v1.0.0` de la tabla de descargas hasta publicar el lanzamiento verificado final.

#### [1.1.1] - 2026-12-17 — Merge de Colgantes 2D a `development` y Sitio Web para GitHub Pages (`docs/index.html`)
- **Integración en `development`:** Merge `--no-ff` de `feature/dangling-physics-and-mouth-clear` a `development`.
- **Sitio web en `docs/index.html` (GitHub Pages):** Landing page *Mobile-First* con paleta **Kroma Lab** (Modo Oscuro por defecto + Modo Claro), bilingüe ES/EN con detección automática de `navigator.languages` (y soporte `?lang=es|en`), optimización SEO completa (`canonical`, `hreflang`, Open Graph, Twitter Cards, Schema.org `SoftwareApplication` JSON-LD, `docs/robots.txt`, `docs/sitemap.xml` y favicon SVG), resumen de features, tutorial de 4 pasos, tabla de descargas directas del Release `v1.0.0` y sección de apoyo vinculada a `https://ko-fi.com/magnusforce`.
- **GitHub Release `v1.0.0` publicado:** Paquetes autocontenidos `TalkativeToon-v1.0.0-win-x64.zip` y `TalkativeToon-v1.0.0-linux-x64.zip` adjuntos en `https://github.com/MiguelDP4/TalkativeToon/releases/tag/v1.0.0`.

#### [1.1.0-feat] - 2026-12-17 — Rama `feature/dangling-physics-and-mouth-clear`: Colgantes con Físicas 2D (Sólido/Tela) y Limpieza de Boca Base
- **Botón rápido para quitar boca Base (`ClearBaseMouthCommand`):** Permite eliminar con un clic (`✕`) la imagen Base asignada a un fonema, volviendo a la boca vectorial por defecto.
- **Accesorios colgantes con físicas 2D (`DanglingAccessory`, `DanglingPhysicsSolver`, `DanglingMeshRenderer`):**
  - **Modo Sólido:** Péndulo con resorte y amortiguación que gira rígidamente desde el punto de anclaje (ideal para aretes, dijes y accesorios rígidos).
  - **Modo Tela:** Cadena Verlet multi-nodo renderizada en tiempo real con malla de triángulos `SKCanvas.DrawVertices` (ideal para cabello largo, bufandas y cintas).
  - **Capas Padre-Hijo:** Soporta ubicación **Detrás del cuerpo** y **Delante del cuerpo**, heredando escala, volteo, encuadre y rebote del avatar completo.
  - **UI enfocada en novatos:** Pestaña dedicada **Colgantes (Físicas)** con 4 presets de 1 clic (*Arete / Joyería*, *Cabello largo*, *Ropa / Bufanda*, *Accesorio rígido*), botón **Probar Sacudida**, explicaciones claras y controles avanzados colapsados por defecto en un `Expander`.
  - **Empaquetado `.ttoon`:** Exportación e importación automática de los colgantes y sus imágenes.
- **Calidad y pruebas:** 79/79 pruebas en verde (68 unitarias + 11 de integración), 0 advertencias, cobertura combinada del **90.2%** (`TalkativeToon.Core`: **97.0%**, `TalkativeToon.Audio`: **96.9%**, `TalkativeToon.Media`: **89.8%**, `TalkativeToon.Platform`: **97.8%**, `TalkativeToon.App`: **85.9%**).

#### [1.0.0] - 2026-12-17 — Fases 4 y 5: Hotkeys Globales, Bounce, Parpadeo, Paquetes `.ttoon`, Video WebM/MP4 y Empaquetado Multiplataforma
- **Nuevo módulo `TalkativeToon.Platform`:** Parser de combinaciones (`HotkeyGestureParser`), coordinador de modos **Toggle** y **Hold** (`HotkeyPoseCoordinator`) y escucha global no intrusiva (`CrossPlatformGlobalHotkeyService`) para Windows (Win32) y Linux (X11/XWayland).
- **Efectos de reacción (`TalkativeToon.Media.Effects`):** Rebote elástico configurable al hablar (`SpeechBounceController`, aplicado al contenedor padre Cuerpo+Boca) y parpadeo aleatorio automático (`RandomBlinkController`, compatible con PNG personalizado de ojos cerrados y con los ojos del avatar integrado).
- **Avatares portables `.ttoon`:** Exportación e importación en un solo archivo ZIP (`ZipAvatarPackageService`) con rutas relativas y protección Zip-Slip.
- **Soporte de video ligero (`.webm` con alfa / `.mp4`):** `FfmpegVideoDecoder`, `CompositeMediaDecoder` y filtro `ChromaKeyFilter` en C# puro para remover fondos sólidos en `.mp4`.
- **Empaquetado verificado:** Publicación Release validada para `win-x64` y `linux-x64`.
- **Calidad y pruebas:** 71/71 pruebas en verde (61 unitarias + 10 de integración), 0 advertencias, cobertura combinada del **91.1%** (`TalkativeToon.Core`: **96.5%**, `TalkativeToon.Audio`: **96.9%**, `TalkativeToon.Media`: **89.1%**, `TalkativeToon.Platform`: **97.8%**, `TalkativeToon.App`: **87.5%**).

#### [0.3.2] - 2026-12-17 — Guías para Principiantes e Indicadores Visuales en Vivo de Audio
- **Telemetría DSP en vivo (`PhonemeDetectionResult`):** Se expusieron `HoldRemainingRatio`, `SilenceReleaseProgress` y `HysteresisLead` desde `PhonemeClassifier` para visualizar en tiempo real el comportamiento exacto de cada ajuste.
- **UI didáctica en Audio y Voz:**
  - Barra de volumen (`-90` a `0 dB`) alineada 1:1 justo encima del slider de **Noise Gate** con cambio de color en vivo (azul suave cuando está bloqueado por ruido, verde cuando detecta voz) y etiqueta de estado.
  - Explicaciones claras en español e inglés y barras de actividad en vivo para **Hold Time anti-parpadeo**, **Release de silencio** y **Margen de histéresis**.
- **Calidad y pruebas:** 54/54 pruebas en verde, 0 advertencias, cobertura combinada del **91.3%**.

#### [0.3.1] - 2026-12-16 — Escala y Encuadre del Avatar Completo en Stage (Jerarquía Padre-Hijo)
- **Jerarquía Padre-Hijo (Cuerpo → Boca):** El contenedor raíz del avatar aplica escala uniforme (`0.25x` a `4.0x`, ideal hasta pantalla completa), volteo horizontal y posición (`Offset X/Y`), moviendo y escalando la boca proporcionalmente junto con el cuerpo mientras preserva las transformaciones locales de boca por pose.
- **Interacción directa y persistencia:** Controles de escala/encuadre en la pestaña *Stage*, zoom con rueda del ratón y arrastre directo dentro de `StageWindow`, guardados automáticamente en `settings.json` (`StageAvatarScale`, `StageAvatarOffsetX`, `StageAvatarOffsetY`).
- **Calidad y pruebas:** 54/54 pruebas en verde, 0 advertencias, cobertura combinada del **91.0%**.

#### [0.3.0] - 2026-12-16 — Fase 3: Motor Multimedia, Capas Independientes, Poses, Herencia de Bocas y Posicionamiento Visual
- **Nuevo módulo `TalkativeToon.Media`:** Decodificación nativa con `SkiaSharp` (con canal alfa RGBA completo) de **PNG estático, WebP animado, APNG, GIF y Secuencias de PNGs** (FPS configurable de 1 a 60 FPS) + reproductor en loop continuo `FrameLoopPlayer`.
- **Capas independientes en tiempo real:** Un timer a 60 FPS avanza la animación del cuerpo en bucle sin interrumpir ni reiniciar la secuencia cuando cambia el fonema de la boca.
- **Gestión de Poses y persistencia (`JsonAvatarProfileService`):** Crear, renombrar, duplicar, eliminar y alternar poses con guardado automático en `avatars/default.avatar.json`.
- **Herencia de bocas (Base → Pose):** Asignación de sprites PNG/WebP base por fonema y sobrescritura opcional por pose con botón rápido para volver a heredar (y respaldo automático en el control vectorial `DefaultMouthView`).
- **Posicionamiento visual por pose:** Sliders de `Offset X/Y`, `Escala X/Y` y `Rotación (°)` + arrastre directo con el ratón sobre el lienzo de vista previa.
- **Calidad y pruebas:** 54/54 pruebas en verde (45 unitarias + 9 de integración), 0 advertencias, cobertura combinada del **91.4%** (`TalkativeToon.Core`: **96.7%**, `TalkativeToon.Audio`: **96.8%**, `TalkativeToon.Media`: **90.1%**, `TalkativeToon.App`: **88.0%**).

#### [0.2.1] - 2026-12-16 — Set de 9 Visemas Clásicos de Animación e Ilustración Vectorial por Defecto
- **Perfil de Voz por defecto actualizado (`SchemaVersion = 2`):** Se reemplazó la lista inicial por los **9 visemas estándar de animación**: `BMP` (silencio/cerrada), `AE`, `CDGKNSTXYZ`, `R`, `TH`, `O`, `QW`, `L` y `FV`, con actualización automática de perfiles `default` v1 sin calibrar.
- **Control vectorial `DefaultMouthView`:** Se implementaron las 9 bocas ilustradas vectorialmente (cavidad, dientes superiores/inferiores, lengua y labios cerrados/mordida) reutilizadas en la vista previa del Panel de Control y en la Ventana Stage.
- **Calidad y pruebas:** 42/42 pruebas en verde, 0 advertencias, cobertura combinada de líneas del **93.9%** (`TalkativeToon.Core`: **97.5%**, `TalkativeToon.Audio`: **96.8%**, `TalkativeToon.App`: **91.0%**).

#### [0.2.0] - 2026-12-16 — Fase 2: Captura de Micrófono Multiplataforma, Motor Espectral MFCC y Calibrador de Voz
- **Nuevo módulo `TalkativeToon.Audio`:** Captura de micrófono en tiempo real con MiniAudio (`SoundFlow 1.4.2`) compatible con Windows (WASAPI) y Linux (PipeWire/PulseAudio/ALSA).
- **Motor DSP puro en C# (sin IA local):** Implementados `MfccExtractor`, `PhonemeClassifier`, `VoiceCalibrator` y `PhonemeAudioEngine` con ventanas solapadas de ~16 ms, *Noise Gate*, *Hold Time*, margen de histéresis y *Silence Release Time*.
- **Perfiles de Voz desacoplados:** Añadidos `VoiceProfile` y `JsonVoiceProfileService` para guardar calibraciones de voz independientes del avatar.
- **UI de Audio y Calibrador en vivo:** Selector de micrófono con persistencia, botón rápido de encendido/apagado en la barra superior, medidor de dB en vivo, fonema detectado actual, barras de similitud por fonema, calibración guiada (~1.2 s) y alta/baja de fonemas personalizados. El avatar integrado por defecto reacciona en vivo a tu voz.
- **Calidad y pruebas:** 42/42 pruebas en verde (35 unitarias + 7 de integración), 0 advertencias, cobertura combinada de líneas del **94.2%** (`TalkativeToon.Core`: **97.6%**, `TalkativeToon.Audio`: **96.8%**, `TalkativeToon.App`: **91.4%**).

#### [0.1.0] - 2026-12-16 — Fase 1: Fundamentos, UI Kroma Lab, i18n, Persistencia y Ventana Stage
- **Solución .NET 8 + Avalonia UI:** Se creó `TalkativeToon.sln` con `TalkativeToon.Core`, `TalkativeToon.App`, `TalkativeToon.Tests.Unit` y `TalkativeToon.Tests.Integration`.
- **Sistema de diseño Kroma Lab:** Implementados todos los tokens de `kromalab.gt` en `KromaTheme.axaml` y `KromaPalette.cs`, con Modo Oscuro por defecto, Modo Claro y opción de seguir al sistema.
- **Internacionalización ES/EN:** Catálogo completo con paridad de claves 100%, autodetección del idioma del sistema operativo cuando está en modo Automático y cambio instantáneo sin reiniciar.
- **Persistencia de configuración:** Guardado atómico en JSON con restauración automática al abrir la app y normalización de valores fuera de rango.
- **Ventana Stage (OBS):** Ventana independiente conectada al Panel de Control con fondo transparente, Chroma Key, modo sin bordes, *Always on Top*, volteo horizontal y simulador de fonemas para pruebas.
- **Calidad y pruebas:** 29/29 pruebas en verde (24 unitarias + 5 de integración incluyendo Avalonia Headless), 0 advertencias, cobertura combinada de líneas del **97.3%** (`TalkativeToon.Core`: **99.2%**, `TalkativeToon.App`: **96.3%**).

#### [0.0.1] - 2026-12-16
- **Inicialización del repositorio:** Creación de la estructura base siguiendo Git Flow (`main` y `development`) con `.gitignore`, `README.md`, `DOCUMENTATION.md` y `USER_MANUAL.md`.

---

## English

### 1. Overview
**TalkativeToon** is a cross-platform desktop application (Windows & Linux) built with **C# (.NET 8 LTS)** and **Avalonia UI 11.2.5** for *PNGTuber* content creators. It decouples the body layer (static or looping animation) from the mouth layer, driving real-time phoneme lip-sync via microphone spectral analysis (**MFCC**, zero local AI models).

### 2. Final Architecture (v1.0.0 — Phases 1 through 5 Complete)
The `TalkativeToon.sln` solution consists of:
- **`src/TalkativeToon.Core`**: Domain models (`AppSettings`, `AvatarProfile`, `PoseDefinition`, `VoiceProfile`), `KromaPalette` tokens, atomic JSON services, portable `.ttoon` packaging (`ZipAvatarPackageService` with Zip-Slip protection), and bilingual `LocalizationService` (`es` / `en`).
- **`src/TalkativeToon.Audio`**: Pure C# spectral engine (`MfccExtractor`, `PhonemeClassifier`, `VoiceCalibrator`, `PhonemeAudioEngine`) with live visual telemetry and cross-platform **MiniAudio (`SoundFlow 1.4.2`)** capture. **Zero local AI models.**
- **`src/TalkativeToon.Media`**: Cross-platform `SkiaSharp` decoding (**static PNG, animated WebP, APNG, GIF, and PNG sequences**), lightweight video decoding **`.webm` (with alpha)** & **`.mp4`** via `FfmpegVideoDecoder` + pure C# `ChromaKeyFilter`, `FrameLoopPlayer`, `SpeechBounceController`, and `RandomBlinkController`.
- **`src/TalkativeToon.Platform`**: Cross-platform global hotkeys (`HotkeyGestureParser`, `HotkeyPoseCoordinator` for **Toggle** and **Hold** modes, and `CrossPlatformGlobalHotkeyService` for Windows Win32 and Linux X11/XWayland).
- **`src/TalkativeToon.App`**: **Kroma Lab** theme, complete Control Panel, 9-viseme vector `DefaultMouthView`, parent-child Body→Mouth hierarchy with full-screen scaling, and OBS Stage Window.
- **`tests/TalkativeToon.Tests.Unit`** & **`tests/TalkativeToon.Tests.Integration`**: 71 automated tests (61 unit + 10 integration including Avalonia Headless).

### 3. Branching Strategy (Git Flow) & Distribution Packaging
- `development`: Primary integration branch where all features, fixes, and tests land.
- `main`: Stable production branch; receives validated, release-ready code from `development`.
- **Release publish commands:**
  - Windows x64: `dotnet publish src/TalkativeToon.App -c Release -r win-x64 --self-contained false -o out/win-x64`
  - Linux x64: `dotnet publish src/TalkativeToon.App -c Release -r linux-x64 --self-contained false -o out/linux-x64`

### 4. Technical Changelog

#### [1.2.0-feat] - 2026-12-22 — Branch `feature/node-tree-system`: Hierarchical 2D Node Tree System, Unified Avatar Studio & Custom HEX Color Palette
- **Universal 2D Scene Tree Paradigm (`AvatarNode`, `AvatarNodeType`, `NodePreset`):**
  - Replaces flat dangling accessories with universal hierarchical nodes (pure scene graph where **everything is a node**): **Base Body** (`BaseBody`), **Mouth** (`Mouth`, supporting **multiple independent mouths**, each with its own per-phoneme sprite map `MouthPaths` bundled in `.ttoon`), **Group** (`Group`), **Static / Badge** (`Static`), **Solid Pendulum** (`SolidPendulum`), **Cloth / Hair** (`Cloth` Verlet + SkiaSharp triangle-strip mesh), and **Floating** (`Floating`).
  - **True Parent → Child Inheritance (`NodeTreePhysicsEngine`):** Moving, scaling, rotating, or hiding (Eye icon `👁`) any parent node or **Group** proportionally transforms or hides all descendants. Nesting physics nodes forms **articulated chains** with coupled anchor inertia.
  - **Z-Index Ordering & Per-Pose Visibility:** Quick layer buttons (*Behind `-10`*, *In Front `+5`*, *Over Mouth `+20`*), exact numeric Z-Index in advanced, and *Show only in active pose* (`VisiblePoseIds`).
- **Unified "Avatar (Poses & Nodes)" Tab (3-Column Studio) + Shared `AvatarStageCanvas`:**
  - **Left:** Compact Poses bar (`.ttoon` Export/Import) + interactive **Visual Node Tree** where `Body (Root) [Z: 0]` and any node with children act as expandable/collapsible branches (`▾` / `▸`), with all children indented (`└`), sorted by **`Z-Index` descending** (front-most at top → back-most at bottom), and full **Drag & Drop** support to move nodes up/down (automatically recalculating their `Z-Index`) or drop them inside another node/Body to reparent them in the tree.
  - **Center:** **1:1 Interactive Stage Live Preview** (`AvatarStageCanvas` with ascending Z-Index render order and true top-center pivot marker) — **left-click drag** moves the selected item (Body, Mouth, or Node/Group + children) and **mouse wheel** scales it.
  - **Right:** **Contextual Inspector** showing only the controls for the selected item.
- **Customizable Node Color Palette + HEX Color Picker (`AppSettings.NodeColorPalette`):**
  - Quick color swatches persisted in `settings.json`, `+` button opening an inline **HEX (`#RRGGBB`) + R/G/B Color Picker**, plus Edit and Remove actions.
- **Backward-Compatible `.ttoon` & `avatar.json` (`SchemaVersion = 2` + `AvatarProfileMigrator`):**
  - Automatically migrates legacy v1 `.ttoon` (or `.ttoon.zip` / `.zip`) `DanglingAccessories` into v2 `Nodes` on load or import, with cycle prevention (`WouldCreateCycle`) and orphan hierarchy sanitization.
  - **Auto-create & alert missing phonemes on import:** If an imported `.ttoon` references custom phonemes not yet present in the local Voice Profile, they are created automatically, an amber warning banner with a shortcut to *Audio & Voice* is shown, and all uncalibrated phonemes are highlighted in vivid amber (`#F59E0B`) in both *Audio & Voice* and *Avatar* mouth slots.
- **Undo / Redo Action History Stack (`AvatarHistoryStack`, `Ctrl+Z` / `Ctrl+Y` / `Ctrl+Shift+Z`):**
  - 50-step snapshot history with time-based coalescing (450 ms) for continuous drags and slider adjustments, covering poses, mouths, transforms, nodes, `Z-Index` drag-drop, colors, and visibility, plus `↶` / `↷` buttons in the top bar.
  - **Configurable Pivot Point (`PivotX`, `PivotY`):** every node lets you freely adjust the exact point around which it rotates, swings, and scales (`0%–100%` on X/Y + quick *Top*, *Center*, *Bottom* presets).
  - **Physics & rendering stability with active microphone:** Fixed the root cause of 60 Hz vibration when enabling the microphone: `ResolveNodeMouthBitmap` raised `HasCustomNodeMouth` on every audio frame, triggering `EvaluateAvatarNodes(0, 0, 0)` (which snapped `localPhysicsAngle` back to `0°` between animation ticks) and redundant `avatar.json` disk saves. `NodeTreePhysicsEngine.Step(..., deltaMs: 0)` now preserves live pendulum angles and floating phase, `OnAvatarNodeItemPropertyChanged` ignores all runtime/computed properties, and `OnPhonemeDetected` only updates mouth bitmaps when the phoneme actually changes.
- **Quality & Testing:** **134/134 tests passing** (112 unit + 22 integration including Avalonia Headless, covering zoom invariance, configurable `0×0` pivot, zero-delta physics preservation, and exact world-to-local reparenting), **0 warnings**, **>90%** combined line coverage.

#### [1.0.1-dev] - 2026-12-21 — Strictly-Numeric Inputs on All Sliders & Unlocked Scale Limits
- **Reusable `NumericSlider` + `NumericInputSanitizer`:** Every slider across the entire app (Stage, Audio/Voice, Poses/Mouths, and Dangling Physics) now includes a paired numeric input box that blocks letters/invalid characters on typing and paste, normalizes `,` to `.`, and supports typing values beyond the comfortable slider range without slider coercion.
- **Unlocked scale & offset ranges:** Mouth, Stage avatar, and dangling accessory scales unlocked from `0.01x` to `20.0x` (previously `0.2x–3.0x`), and `Offset / Anchor` ranges expanded to `±5000 px`.
- **Edge-case test suite:** Added `NumericInputSanitizerTests` and Avalonia Headless `NumericSliderIntegrationTests` verifying letters, mixed paste, decimal commas, invalid negatives, empty inputs, `NaN`/`Infinity`, clamping, and non-coercing slider behavior.

#### [1.0.0-release] - 2026-12-21 — Official `v1.0.0` Release on `main`, GitHub Release & GitHub Pages
- **Merged to production (`development` → `main`):** Integrated the full validated codebase (79/79 tests passing, 90.2% coverage, official Win32 `RegisterHotKey` fix) into `main` tagged `v1.0.0`.
- **GitHub Release `v1.0.0`:** Self-contained `TalkativeToon-v1.0.0-win-x64.zip`, `TalkativeToon-v1.0.0-linux-x64.zip`, and `SHA256SUMS.txt`.
- **GitHub Pages (`main` → `/docs`):** Updated downloads table with direct `v1.0.0` binary links.

#### [1.1.2] - 2026-12-17 — Windows Defender Fix (Official `RegisterHotKey`), Cross-Platform CI & Downloads Cleanup
- **Replaced `GetAsyncKeyState` with official Win32 `RegisterHotKey` (`CrossPlatformGlobalHotkeyService.cs`):** Removed keylogger-like `GetAsyncKeyState` polling in favor of Microsoft's official `RegisterHotKey` / `UnregisterHotKey` + dedicated `WM_HOTKEY` message loop (supporting both **Toggle** and **Hold** modes) to prevent Windows Defender heuristic false positives.
- **GitHub Actions CI (`.github/workflows/ci-release.yml`):** Automated build and test matrix across `windows-latest` and `ubuntu-latest`.
- **Downloads Table Cleanup (`docs/index.html`):** Removed the temporary `v1.0.0` download entry until the verified release is published.

#### [1.1.1] - 2026-12-17 — Merged 2D Dangling Physics into `development` & Added GitHub Pages Site (`docs/index.html`)
- **Merged into `development`:** `--no-ff` merge of `feature/dangling-physics-and-mouth-clear` into `development`.
- **GitHub Pages Site (`docs/index.html`):** Mobile-First landing page styled with the **Kroma Lab** palette (Dark default + Light toggle), automatic browser language detection via `navigator.languages` (plus `?lang=es|en`), full SEO optimization (`canonical`, `hreflang`, Open Graph, Twitter Cards, Schema.org `SoftwareApplication` JSON-LD, `docs/robots.txt`, `docs/sitemap.xml`, and SVG favicon), feature overview, 4-step beginner tutorial, direct `v1.0.0` download links, and Ko-fi tip jar (`https://ko-fi.com/magnusforce`).
- **GitHub Release `v1.0.0` Published:** Self-contained `TalkativeToon-v1.0.0-win-x64.zip` and `TalkativeToon-v1.0.0-linux-x64.zip` uploaded to `https://github.com/MiguelDP4/TalkativeToon/releases/tag/v1.0.0`.

#### [1.1.0-feat] - 2026-12-17 — Branch `feature/dangling-physics-and-mouth-clear`: 2D Dangling Physics (Solid/Cloth) & Clear Base Mouth
- **One-Click Clear Base Mouth (`ClearBaseMouthCommand`):** Added quick `✕` button to remove an assigned Base mouth sprite from any phoneme, reverting to the built-in vector mouth.
- **2D Dangling Accessories (`DanglingAccessory`, `DanglingPhysicsSolver`, `DanglingMeshRenderer`):**
  - **Solid Mode:** Damped spring pendulum rotating rigidly from the top anchor (ideal for earrings, charms, and rigid props).
  - **Cloth Mode:** Multi-node Verlet chain rendered live with `SKCanvas.DrawVertices` triangle strips (ideal for long hair, scarves, and ribbons).
  - **Parent-Child Z-Order:** Supports **Behind body** and **In front of body** layers, inheriting full avatar scale, flip, framing, and speech bounce.
  - **Beginner-First UI:** Dedicated **Dangling (Physics)** tab with 4 one-click presets (*Earring / Jewelry*, *Long Hair*, *Cloth / Scarf*, *Rigid Accessory*), **Test Shake** button, plain-language guidance, and advanced physics sliders tucked inside a collapsed-by-default `Expander`.
  - **`.ttoon` Packaging:** Automatically bundles and extracts dangling accessory textures and physics parameters.
- **Quality & Testing:** 79/79 tests passing (68 unit + 11 integration), 0 warnings, **90.2%** combined line coverage (`TalkativeToon.Core`: **97.0%**, `TalkativeToon.Audio`: **96.9%**, `TalkativeToon.Media`: **89.8%**, `TalkativeToon.Platform`: **97.8%**, `TalkativeToon.App`: **85.9%**).

#### [1.0.0] - 2026-12-17 — Phases 4 & 5: Global Hotkeys, Bounce, Blink, `.ttoon` Packages, WebM/MP4 Video & Cross-Platform Packaging
- **New `TalkativeToon.Platform` module:** Gesture parser (`HotkeyGestureParser`), **Toggle** & **Hold** coordinator (`HotkeyPoseCoordinator`), and non-intrusive global hotkey service (`CrossPlatformGlobalHotkeyService`) for Windows (Win32) and Linux (X11/XWayland).
- **Reaction Effects (`TalkativeToon.Media.Effects`):** Per-pose speech bounce/squash (`SpeechBounceController`, applied to parent Body+Mouth container) and automatic random blinking (`RandomBlinkController`, works with custom closed-eyes PNGs and the built-in avatar).
- **Portable `.ttoon` Avatars:** Single-file ZIP export/import (`ZipAvatarPackageService`) with relative asset packing and Zip-Slip path validation.
- **Lightweight Video Support (`.webm` alpha / `.mp4`):** `FfmpegVideoDecoder`, `CompositeMediaDecoder`, and pure C# `ChromaKeyFilter` for green-screen `.mp4` loops.
- **Verified Packaging:** Clean Release publish builds for both `win-x64` and `linux-x64`.
- **Quality & Testing:** 71/71 tests passing (61 unit + 10 integration), 0 warnings, **91.1%** combined line coverage (`TalkativeToon.Core`: **96.5%**, `TalkativeToon.Audio`: **96.9%**, `TalkativeToon.Media`: **89.1%**, `TalkativeToon.Platform`: **97.8%**, `TalkativeToon.App`: **87.5%**).

#### [0.3.2] - 2026-12-17 — Beginner-Friendly Audio Explanations & Live Visual Indicators
- **Live DSP Telemetry (`PhonemeDetectionResult`):** Exposed `HoldRemainingRatio`, `SilenceReleaseProgress`, and `HysteresisLead` from `PhonemeClassifier` to visualize each setting's live effect.
- **Beginner-Friendly Audio UI:**
  - Live volume meter (`-90` to `0 dB`) aligned 1:1 directly above the **Noise Gate** slider with live color feedback (muted blue when gated, green when voice is active) and status pill.
  - Plain-language ES/EN explanations and live activity bars for **Anti-flicker Hold Time**, **Silence Release Time**, and **Hysteresis Margin**.
- **Quality & Testing:** 54/54 tests passing, 0 warnings, **91.3%** combined line coverage.

#### [0.3.1] - 2026-12-16 — Full Avatar Scale & Stage Framing (Parent-Child Hierarchy)
- **Parent-Child Hierarchy (Body → Mouth):** The root avatar container applies uniform scale (`0.25x` to `4.0x`, up to full-screen), horizontal flip, and Stage position (`Offset X/Y`), scaling and moving the child mouth layer in lockstep with the body while preserving per-pose local mouth transforms.
- **Direct Stage Interaction & Persistence:** Framing sliders in the *Stage* tab plus mouse-wheel zoom and click-and-drag framing directly inside `StageWindow`, automatically persisted in `settings.json` (`StageAvatarScale`, `StageAvatarOffsetX`, `StageAvatarOffsetY`).
- **Quality & Testing:** 54/54 tests passing, 0 warnings, **91.0%** combined line coverage.

#### [0.3.0] - 2026-12-16 — Phase 3: Media Engine, Independent Layers, Poses, Mouth Inheritance & Visual Positioning
- **New `TalkativeToon.Media` module:** Native `SkiaSharp` decoding (full 32-bit RGBA alpha) for **static PNG, animated WebP, APNG, GIF, and PNG sequences** (1–60 FPS configurable) + `FrameLoopPlayer` seamless looping.
- **Independent real-time layers:** A 60 FPS animation loop advances the body independently without ever resetting or interrupting when the mouth phoneme changes.
- **Poses & Persistence (`JsonAvatarProfileService`):** Create, rename, duplicate, delete, and switch poses with automatic persistence in `avatars/default.avatar.json`.
- **Mouth Inheritance (Base → Pose):** Assign base PNG/WebP mouth sprites per phoneme and optionally override per pose with one-click fallback to Base (and automatic fallback to the built-in vector `DefaultMouthView`).
- **Visual Mouth Positioning per Pose:** Per-pose `Offset X/Y`, `Scale X/Y`, and `Rotation (°)` sliders plus direct mouse dragging on the preview canvas.
- **Quality & Testing:** 54/54 tests passing (45 unit + 9 integration), 0 warnings, **91.4%** combined line coverage (`TalkativeToon.Core`: **96.7%**, `TalkativeToon.Audio`: **96.8%**, `TalkativeToon.Media`: **90.1%**, `TalkativeToon.App`: **88.0%**).

#### [0.2.1] - 2026-12-16 — 9 Classic Animation Visemes & Default Vector Mouth Illustration
- **Updated Default Voice Profile (`SchemaVersion = 2`):** Replaced initial list with the **9 standard animation visemes**: `BMP` (silence/closed), `AE`, `CDGKNSTXYZ`, `R`, `TH`, `O`, `QW`, `L`, and `FV`, with automatic upgrade for legacy uncalibrated v1 `default` profiles.
- **`DefaultMouthView` Vector Control:** Added illustrated vector shapes for all 9 visemes (mouth cavity, upper/lower teeth, tongue, closed smile, and lip bite), shared across both the Control Panel mini preview and the OBS Stage Window.
- **Quality & Testing:** 42/42 tests passing, 0 warnings, **93.9%** combined line coverage (`TalkativeToon.Core`: **97.5%**, `TalkativeToon.Audio`: **96.8%**, `TalkativeToon.App`: **91.0%**).

#### [0.2.0] - 2026-12-16 — Phase 2: Cross-Platform Microphone Capture, MFCC Spectral Engine & Voice Calibrator
- **New `TalkativeToon.Audio` module:** Real-time microphone capture using MiniAudio (`SoundFlow 1.4.2`) supporting Windows (WASAPI) and Linux (PipeWire/PulseAudio/ALSA).
- **Pure C# DSP Engine (Zero Local AI):** Implemented `MfccExtractor`, `PhonemeClassifier`, `VoiceCalibrator`, and `PhonemeAudioEngine` with ~16 ms overlapping frames, Noise Gate, Hold Time, Hysteresis Margin, and Silence Release Time.
- **Decoupled Voice Profiles:** Added `VoiceProfile` and `JsonVoiceProfileService` to persist reusable voice calibrations independently from avatars.
- **Live Audio & Calibrator UI:** Persisted microphone selector, header mic toggle button, live dB meter, detected phoneme badge, per-phoneme similarity bars, 1.2s guided calibration, and custom phoneme management driving the built-in default avatar live.
- **Quality & Testing:** 42/42 tests passing (35 unit + 7 integration), 0 warnings, **94.2%** combined line coverage (`TalkativeToon.Core`: **97.6%**, `TalkativeToon.Audio`: **96.8%**, `TalkativeToon.App`: **91.4%**).

#### [0.1.0] - 2026-12-16 — Phase 1: Foundation, Kroma Lab UI, i18n, Persistence & Stage Window
- **.NET 8 + Avalonia UI Solution:** Created `TalkativeToon.sln` with `TalkativeToon.Core`, `TalkativeToon.App`, `TalkativeToon.Tests.Unit`, and `TalkativeToon.Tests.Integration`.
- **Kroma Lab Design System:** Implemented exact `kromalab.gt` design tokens in `KromaTheme.axaml` and `KromaPalette.cs`, supporting Dark (default), Light, and System themes.
- **Bilingual i18n (ES/EN):** Full catalog with 100% key parity, automatic OS language detection in Auto mode, and instant live switching without restart.
- **Settings Persistence:** Atomic JSON persistence with automatic restore at startup and bounds normalization.
- **Stage Window (OBS):** Independent window controlled from the Control Panel with Transparent/Chroma backgrounds, Borderless mode, Always on Top, Horizontal Flip, and interactive phoneme preview simulator.
- **Quality & Testing:** 29/29 tests passing (24 unit + 5 integration including Avalonia Headless), 0 warnings, **97.3%** combined line coverage (`TalkativeToon.Core`: **99.2%**, `TalkativeToon.App`: **96.3%**).

#### [0.0.1] - 2026-12-16
- **Repository initialization:** Created base repository structure using Git Flow (`main` and `development`) with `.gitignore`, `README.md`, `DOCUMENTATION.md`, and `USER_MANUAL.md`.
