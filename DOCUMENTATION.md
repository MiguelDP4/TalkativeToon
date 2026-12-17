# Documentación Técnica / Technical Documentation — TalkativeToon

> **Idioma / Language:** [Español](#español) | [English](#english)

---

## Español

### 1. Visión General
**TalkativeToon** es una aplicación multiplataforma (Windows y Linux) desarrollada en **C# (.NET 8 LTS)** con **Avalonia UI 11.2.5** para creadores de contenido *PNGTuber*. Separa la capa del cuerpo (estático o animado en bucle) de la capa de la boca, controlando esta última en tiempo real mediante análisis espectral (**MFCC**, sin modelos de IA locales).

### 2. Arquitectura Actual (Fase 2)
La solución `TalkativeToon.sln` se compone de los siguientes proyectos:
- **`src/TalkativeToon.Core`**:
  - `Models/Enums.cs`: Enumeraciones de dominio (`AppThemePreference`, `LanguagePreference`, `StageBackgroundMode`, `BodyMediaType`, `HotkeyTriggerMode`).
  - `Models/AppSettings.cs`: Configuración persistente del usuario con normalización y validación de rangos (`Normalize()`, `Clone()`).
  - `Models/AvatarProfile.cs`: Modelos de avatar, fonemas, poses, transformaciones de boca y lógica de herencia de bocas (`ResolveMouthPath()`).
  - `Models/VoiceProfile.cs`: Modelo de Perfil de Voz desacoplado del avatar (`PhonemeSample` con centroide MFCC y ZCR promedio).
  - `Theme/KromaPalette.cs`: Tokens de color oficiales de **Kroma Lab (`kromalab.gt`)** para Modo Oscuro, Modo Claro y fondos Chroma del Stage.
  - `Services/ISettingsService.cs` & `JsonSettingsService.cs`: Persistencia atómica en JSON (`%APPDATA%/TalkativeToon/settings.json` en Windows; `~/.config/TalkativeToon/settings.json` en Linux).
  - `Services/IVoiceProfileService.cs` & `JsonVoiceProfileService.cs`: Persistencia independiente de Perfiles de Voz (`voice-profiles/*.voice.json`).
  - `Localization/ILocalizationService.cs`, `LocalizationService.cs`, `TranslationCatalog.cs`: Sistema bilingüe (`es` / `en`) con detección automática del SO y actualización reactiva en vivo.
- **`src/TalkativeToon.Audio`**:
  - `Dsp/MfccExtractor.cs`: Extractor espectral 100% C# puro (Pre-énfasis, ventana Hann, FFT Radix-2, banco de 26 filtros Mel, DCT-II para 13 MFCC invariantes a volumen, RMS/dB y Zero-Crossing Rate). **Cero modelos de IA locales.**
  - `Dsp/PhonemeClassifier.cs`: Clasificación por similitud coseno contra centroides calibrados (con heurística de respaldo antes de calibrar), *Noise Gate*, *Hold Time*, margen de histéresis y *Silence Release Time*.
  - `Dsp/VoiceCalibrator.cs`: Acumulación de frames sobre el *Noise Gate* y cálculo de centroides MFCC/ZCR por fonema.
  - `Capture/IAudioCaptureService.cs` & `MiniAudioCaptureService.cs`: Captura de micrófono multiplataforma con **MiniAudio (`SoundFlow 1.4.2`)** (WASAPI en Windows; PipeWire/PulseAudio/ALSA en Linux).
  - `Pipeline/PhonemeAudioEngine.cs`: Pipeline de ventanas solapadas (`512` muestras, salto `256` ≈ 16 ms a 16 kHz) que conecta captura, calibración y clasificación en tiempo real.
- **`src/TalkativeToon.App`**:
  - `Styles/KromaTheme.axaml` & `Services/ThemeService.cs`: Tema **Kroma Lab** (Oscuro por defecto, Claro y Sistema).
  - `ViewModels/MainWindowViewModel.cs` & `PhonemeCalibrationItemViewModel.cs`: Control en vivo de micrófono, medidor de volumen en dB, barras de similitud por fonema, calibración guiada y gestión de fonemas personalizados.
  - `Views/MainWindow.axaml(.cs)` & `Views/StageWindow.axaml(.cs)`: Panel de Control, avatar integrado por defecto de prueba y Ventana Stage para OBS.
- **`tests/TalkativeToon.Tests.Unit`** y **`tests/TalkativeToon.Tests.Integration`**:
  - Pruebas unitarias de Core, DSP/MFCC, Clasificador, Calibrador y ViewModels; pruebas de integración de persistencia, pipeline de audio completo y Avalonia Headless UI.

### 3. Estrategia de Ramas (Git Flow)
- `development`: Rama principal de integración donde caen todos los cambios, features y pruebas.
- `main`: Rama de producción estable; únicamente recibe código validado listo para lanzamiento desde `development`.

### 4. Registro de Cambios (Changelog Técnico)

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

### 2. Current Architecture (Phase 2)
The `TalkativeToon.sln` solution consists of:
- **`src/TalkativeToon.Core`**:
  - `Models/Enums.cs`, `AppSettings.cs`, `AvatarProfile.cs`, `VoiceProfile.cs`: Core domain models, persistent settings with validation, mouth inheritance, and decoupled Voice Profiles.
  - `Theme/KromaPalette.cs`: Official **Kroma Lab (`kromalab.gt`)** color tokens.
  - `Services/JsonSettingsService.cs` & `JsonVoiceProfileService.cs`: Atomic JSON persistence for app settings and decoupled voice profiles.
  - `Localization/LocalizationService.cs` & `TranslationCatalog.cs`: Bilingual ES/EN localization with automatic OS language detection and live switching.
- **`src/TalkativeToon.Audio`**:
  - `Dsp/MfccExtractor.cs`: Pure C# spectral feature extractor (Pre-emphasis, Hann window, Radix-2 FFT, 26-band Mel filterbank, DCT-II for 13 volume-invariant MFCCs, RMS/dB, and Zero-Crossing Rate). **Zero local AI models.**
  - `Dsp/PhonemeClassifier.cs`: Cosine-similarity phoneme classifier with uncalibrated fallback heuristic, Noise Gate, Hold Time, Hysteresis Margin, and Silence Release Time.
  - `Dsp/VoiceCalibrator.cs`: Guided per-phoneme MFCC/ZCR centroid calibrator.
  - `Capture/MiniAudioCaptureService.cs`: Cross-platform microphone capture via **MiniAudio (`SoundFlow 1.4.2`)** (Windows WASAPI; Linux PipeWire/PulseAudio/ALSA).
  - `Pipeline/PhonemeAudioEngine.cs`: Low-latency overlapping-frame pipeline (`512` samples, hop `256` ≈ 16 ms @ 16 kHz).
- **`src/TalkativeToon.App`**:
  - Kroma Lab Dark/Light theme, Control Panel with live Audio & Voice Profile Calibrator, built-in default test avatar, and OBS Stage Window.
- **`tests/TalkativeToon.Tests.Unit`** & **`tests/TalkativeToon.Tests.Integration`**:
  - Unit tests for Core, DSP/MFCC, Classifier, Calibrator, and ViewModels; integration tests for persistence, end-to-end audio pipeline, and Avalonia Headless UI.

### 3. Branching Strategy (Git Flow)
- `development`: Primary integration branch where all features, fixes, and tests land.
- `main`: Stable production branch; receives validated, release-ready code from `development`.

### 4. Technical Changelog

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
