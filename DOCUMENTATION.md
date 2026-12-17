# Documentación Técnica / Technical Documentation — TalkativeToon

> **Idioma / Language:** [Español](#español) | [English](#english)

---

## Español

### 1. Visión General
**TalkativeToon** es una aplicación multiplataforma (Windows y Linux) desarrollada en **C# (.NET 8 LTS)** con **Avalonia UI 11.2.5** para creadores de contenido *PNGTuber*. Separa la capa del cuerpo (estático o animado en bucle) de la capa de la boca, controlando esta última en tiempo real mediante análisis espectral (**MFCC**, sin modelos de IA locales).

### 2. Arquitectura Actual (Fase 1)
La solución `TalkativeToon.sln` se compone de los siguientes proyectos:
- **`src/TalkativeToon.Core`**:
  - `Models/Enums.cs`: Enumeraciones de dominio (`AppThemePreference`, `LanguagePreference`, `StageBackgroundMode`, `BodyMediaType`, `HotkeyTriggerMode`).
  - `Models/AppSettings.cs`: Configuración persistente del usuario con normalización y validación de rangos (`Normalize()`, `Clone()`).
  - `Models/AvatarProfile.cs`: Modelos de avatar, fonemas, poses, transformaciones de boca y lógica de herencia de bocas (`ResolveMouthPath()`).
  - `Theme/KromaPalette.cs`: Tokens de color oficiales de **Kroma Lab (`kromalab.gt`)** para Modo Oscuro, Modo Claro y fondos Chroma del Stage.
  - `Services/ISettingsService.cs` & `JsonSettingsService.cs`: Persistencia atómica en JSON (`%APPDATA%/TalkativeToon/settings.json` en Windows; `~/.config/TalkativeToon/settings.json` en Linux) con recuperación segura ante archivos faltantes o corruptos.
  - `Localization/ILocalizationService.cs`, `LocalizationService.cs`, `TranslationCatalog.cs`: Sistema bilingüe (`es` / `en`) con detección automática de `CultureInfo.CurrentUICulture` y actualización reactiva en vivo.
- **`src/TalkativeToon.App`**:
  - `Styles/KromaTheme.axaml`: `ThemeDictionaries` nativos de Avalonia (`Dark` por defecto y `Light`) siguiendo `kromalab.gt`.
  - `Services/ThemeService.cs`: Aplicación en caliente de temas (`Dark`, `Light`, `System`).
  - `ViewModels/MainWindowViewModel.cs`: ViewModel MVVM (`CommunityToolkit.Mvvm`) que coordina configuración persistente, cambio de tema/idioma en vivo, controles de Stage y simulador de fonemas.
  - `Views/MainWindow.axaml(.cs)`: Panel de Control con navegación por pestañas (Escenario, Audio y Voz, Poses y Capas, Configuración).
  - `Views/StageWindow.axaml(.cs)`: Ventana independiente optimizada para OBS (fondo transparente, Chroma Verde/Magenta/Azul o HEX personalizado, *Always on Top*, modo sin bordes y volteo horizontal).
- **`tests/TalkativeToon.Tests.Unit`** y **`tests/TalkativeToon.Tests.Integration`**:
  - Pruebas unitarias con xUnit + FluentAssertions.
  - Pruebas de integración de persistencia en disco real y pruebas de UI *headless* con `Avalonia.Headless.XUnit`.

### 3. Estrategia de Ramas (Git Flow)
- `development`: Rama principal de integración donde caen todos los cambios, features y pruebas.
- `main`: Rama de producción estable; únicamente recibe código validado listo para lanzamiento desde `development`.

### 4. Registro de Cambios (Changelog Técnico)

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

### 2. Current Architecture (Phase 1)
The `TalkativeToon.sln` solution consists of:
- **`src/TalkativeToon.Core`**:
  - `Models/Enums.cs`: Core domain enums (`AppThemePreference`, `LanguagePreference`, `StageBackgroundMode`, `BodyMediaType`, `HotkeyTriggerMode`).
  - `Models/AppSettings.cs`: Persistent user settings with clamping and validation (`Normalize()`, `Clone()`).
  - `Models/AvatarProfile.cs`: Avatar, phoneme, pose, mouth transform models, and mouth inheritance logic (`ResolveMouthPath()`).
  - `Theme/KromaPalette.cs`: Official **Kroma Lab (`kromalab.gt`)** color tokens for Dark Mode, Light Mode, and Stage Chroma presets.
  - `Services/ISettingsService.cs` & `JsonSettingsService.cs`: Atomic JSON persistence (`%APPDATA%/TalkativeToon/settings.json` on Windows; `~/.config/TalkativeToon/settings.json` on Linux) with safe fallback on missing or corrupted files.
  - `Localization/ILocalizationService.cs`, `LocalizationService.cs`, `TranslationCatalog.cs`: Bilingual localization (`es` / `en`) with automatic OS culture detection (`CultureInfo.CurrentUICulture`) and live UI updates.
- **`src/TalkativeToon.App`**:
  - `Styles/KromaTheme.axaml`: Native Avalonia `ThemeDictionaries` (`Dark` default and `Light`) matching `kromalab.gt`.
  - `Services/ThemeService.cs`: Live theme switching (`Dark`, `Light`, `System`).
  - `ViewModels/MainWindowViewModel.cs`: MVVM ViewModel (`CommunityToolkit.Mvvm`) orchestrating persistent settings, live theme/language switching, Stage controls, and phoneme preview simulation.
  - `Views/MainWindow.axaml(.cs)`: Control Panel with tabbed navigation (Stage, Audio & Voice, Poses & Layers, Settings).
  - `Views/StageWindow.axaml(.cs)`: Dedicated OBS Stage window (Transparent, Chroma Green/Magenta/Blue, or Custom HEX background, Always on Top, Borderless mode, and Horizontal Flip).
- **`tests/TalkativeToon.Tests.Unit`** & **`tests/TalkativeToon.Tests.Integration`**:
  - Unit tests using xUnit + FluentAssertions.
  - Real filesystem persistence integration tests and headless UI integration tests using `Avalonia.Headless.XUnit`.

### 3. Branching Strategy (Git Flow)
- `development`: Primary integration branch where all features, fixes, and tests land.
- `main`: Stable production branch; receives validated, release-ready code from `development`.

### 4. Technical Changelog

#### [0.1.0] - 2026-12-16 — Phase 1: Foundation, Kroma Lab UI, i18n, Persistence & Stage Window
- **.NET 8 + Avalonia UI Solution:** Created `TalkativeToon.sln` with `TalkativeToon.Core`, `TalkativeToon.App`, `TalkativeToon.Tests.Unit`, and `TalkativeToon.Tests.Integration`.
- **Kroma Lab Design System:** Implemented exact `kromalab.gt` design tokens in `KromaTheme.axaml` and `KromaPalette.cs`, supporting Dark (default), Light, and System themes.
- **Bilingual i18n (ES/EN):** Full catalog with 100% key parity, automatic OS language detection in Auto mode, and instant live switching without restart.
- **Settings Persistence:** Atomic JSON persistence with automatic restore at startup and bounds normalization.
- **Stage Window (OBS):** Independent window controlled from the Control Panel with Transparent/Chroma backgrounds, Borderless mode, Always on Top, Horizontal Flip, and interactive phoneme preview simulator.
- **Quality & Testing:** 29/29 tests passing (24 unit + 5 integration including Avalonia Headless), 0 warnings, **97.3%** combined line coverage (`TalkativeToon.Core`: **99.2%**, `TalkativeToon.App`: **96.3%**).

#### [0.0.1] - 2026-12-16
- **Repository initialization:** Created base repository structure using Git Flow (`main` and `development`) with `.gitignore`, `README.md`, `DOCUMENTATION.md`, and `USER_MANUAL.md`.
