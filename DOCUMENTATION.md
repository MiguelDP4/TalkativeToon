# Documentación Técnica / Technical Documentation — TalkativeToon

> **Idioma / Language:** [Español](#español) | [English](#english)

---

## Español

### 1. Visión General
**TalkativeToon** es una aplicación multiplataforma (Windows y Linux) desarrollada en **C# (.NET)** con **Avalonia UI** para creadores de contenido *PNGTuber*. Permite separar la capa del cuerpo (estático o animado en bucle) de la capa de la boca, controlando esta última en tiempo real mediante análisis espectral (**MFCC**) del audio del micrófono, sin modelos de IA locales.

### 2. Arquitectura Planificada
El proyecto se organizará en una solución `.NET` modular:
- `src/TalkativeToon.Core`: Modelos de dominio, configuración persistente, sistema de internacionalización (`es` / `en`) y empaquetado `.ttoon`.
- `src/TalkativeToon.Audio`: Captura de micrófono multiplataforma (MiniAudio), *Noise Gate*, extracción MFCC y suavizado anti-parpadeo.
- `src/TalkativeToon.Media`: Decodificación y reproducción en loop de PNG, WebP animado, APNG, secuencias de PNGs, GIF y video (WebM/MP4).
- `src/TalkativeToon.Platform`: Hotkeys globales para Windows (Win32) y Linux (X11 / Wayland).
- `src/TalkativeToon.App`: Interfaz gráfica Avalonia UI con paleta de diseño **Kroma Lab** (Modo Oscuro por defecto + Modo Claro), Panel de Control y Ventana Stage.
- `tests/TalkativeToon.Tests.Unit`: Pruebas unitarias.
- `tests/TalkativeToon.Tests.Integration`: Pruebas de integración.

### 3. Estrategia de Ramas (Git Flow)
- `development`: Rama principal de integración donde se incorporan todos los cambios, features y pruebas.
- `main`: Rama de producción estable; únicamente recibe código validado listo para lanzamiento desde `development`.

### 4. Registro de Cambios (Changelog Técnico)

#### [0.0.1] - 2026-12-16
- **Inicialización del repositorio:** Creación de la estructura base del repositorio siguiendo Git Flow (`main` y `development`).
- **Configuración inicial:** Se agregaron `.gitignore` para .NET/C#, `README.md`, `DOCUMENTATION.md` (bilingüe) y `USER_MANUAL.md` (bilingüe).

---

## English

### 1. Overview
**TalkativeToon** is a cross-platform desktop application (Windows & Linux) built with **C# (.NET)** and **Avalonia UI** for *PNGTuber* content creators. It decouples the character body layer (static or looping animation) from the mouth layer, driving real-time phoneme lip-sync via microphone spectral analysis (**MFCC**) with zero local AI models.

### 2. Planned Architecture
The project will be organized as a modular `.NET` solution:
- `src/TalkativeToon.Core`: Domain models, persistent settings, internationalization (`es` / `en`), and `.ttoon` avatar packaging.
- `src/TalkativeToon.Audio`: Cross-platform microphone capture (MiniAudio), Noise Gate, MFCC extraction, and anti-flicker smoothing.
- `src/TalkativeToon.Media`: Decoding and looping playback for static PNG, animated WebP, APNG, PNG sequences, GIF, and video (WebM/MP4).
- `src/TalkativeToon.Platform`: Global hotkeys for Windows (Win32) and Linux (X11 / Wayland).
- `src/TalkativeToon.App`: Avalonia UI desktop application styled with the **Kroma Lab** design system (Dark Mode default + Light Mode), Control Panel, and Stage Window.
- `tests/TalkativeToon.Tests.Unit`: Unit tests.
- `tests/TalkativeToon.Tests.Integration`: Integration tests.

### 3. Branching Strategy (Git Flow)
- `development`: Primary integration branch where all features, fixes, and tests land.
- `main`: Stable production branch; receives validated, release-ready code from `development`.

### 4. Technical Changelog

#### [0.0.1] - 2026-12-16
- **Repository initialization:** Created base repository structure using Git Flow (`main` and `development` branches).
- **Initial files:** Added `.NET/C#` `.gitignore`, `README.md`, bilingual `DOCUMENTATION.md`, and bilingual `USER_MANUAL.md`.
