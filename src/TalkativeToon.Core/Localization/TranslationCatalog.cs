namespace TalkativeToon.Core.Localization;

public static class TranslationCatalog
{
    public const string SpanishCode = "es";
    public const string EnglishCode = "en";

    private static readonly IReadOnlyDictionary<string, string> Spanish = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["App.Title"] = "TalkativeToon",
        ["App.Subtitle"] = "Estudio PNGTuber por Fonemas • Kroma Lab",
        ["App.VersionBadge"] = "Fase 1 • Fundación",

        ["Nav.Stage"] = "Escenario (Stage)",
        ["Nav.Audio"] = "Audio y Voz",
        ["Nav.Poses"] = "Poses y Capas",
        ["Nav.Settings"] = "Configuración",

        ["Header.OpenStage"] = "Abrir Ventana Stage",
        ["Header.CloseStage"] = "Cerrar Ventana Stage",
        ["Header.StageRunning"] = "Stage Activo",
        ["Header.StageStopped"] = "Stage Cerrado",

        ["Stage.Title"] = "TalkativeToon — Stage (OBS)",
        ["Stage.SectionTitle"] = "Ventana de Escenario para OBS",
        ["Stage.SectionDesc"] = "Controla la ventana independiente que capturarás en OBS Studio con fondo transparente o Chroma Key.",
        ["Stage.BackgroundMode"] = "Fondo del Stage",
        ["Stage.BgTransparent"] = "Transparente (Alfa)",
        ["Stage.BgChromaGreen"] = "Chroma Verde (#00FF00)",
        ["Stage.BgChromaMagenta"] = "Chroma Magenta (#FF00FF)",
        ["Stage.BgChromaBlue"] = "Chroma Azul (#0000FF)",
        ["Stage.BgCustom"] = "Color personalizado",
        ["Stage.CustomHex"] = "Color HEX personalizado",
        ["Stage.AlwaysOnTop"] = "Mantener siempre visible (Always on Top)",
        ["Stage.Borderless"] = "Ocultar bordes de ventana",
        ["Stage.FlipHorizontal"] = "Voltear personaje horizontalmente",
        ["Stage.PreviewHint"] = "Vista previa del lienzo independiente (Cuerpo + Boca)",
        ["Stage.PlaceholderBody"] = "Capa de Cuerpo",
        ["Stage.PlaceholderMouth"] = "Capa de Boca (Fonema activo)",
        ["Stage.TestPhonemeLabel"] = "Simular fonema en Stage",

        ["Audio.SectionTitle"] = "Motor de Audio Espectral (MFCC)",
        ["Audio.SectionDesc"] = "Ajusta los parámetros base del Noise Gate y anti-parpadeo. La captura en vivo y calibración de fonemas se integran en la Fase 2.",
        ["Audio.NoiseGate"] = "Umbral Noise Gate (dB)",
        ["Audio.HoldTime"] = "Hold Time anti-parpadeo (ms)",
        ["Audio.ReleaseTime"] = "Release de silencio (ms)",
        ["Audio.Hysteresis"] = "Margen de histéresis",
        ["Audio.NoAiBadge"] = "100% Análisis Espectral (MFCC) • Sin IA Local",

        ["Poses.SectionTitle"] = "Poses, Capas Independientes y Hotkeys",
        ["Poses.SectionDesc"] = "La boca y el cuerpo operan de forma independiente. Soportará PNG, WebP animado, APNG, Secuencia de PNGs, GIF y WebM/MP4 en la Fase 3.",
        ["Poses.ActivePose"] = "Pose activa (vista previa)",
        ["Poses.MouthInheritanceHint"] = "Cada pose hereda el set de bocas base y permite sobrescribir fonemas y posición (X, Y, escala, rotación).",

        ["Settings.SectionTitle"] = "Preferencias de la Aplicación",
        ["Settings.SectionDesc"] = "Todos los cambios se guardan automáticamente y se recuerdan al volver a abrir TalkativeToon.",
        ["Settings.Appearance"] = "Apariencia y Tema (Kroma Lab)",
        ["Settings.ThemeLabel"] = "Tema visual",
        ["Settings.ThemeDark"] = "Oscuro (Cyber-Industrial)",
        ["Settings.ThemeLight"] = "Claro (Corporativo)",
        ["Settings.ThemeSystem"] = "Seguir tema del sistema",
        ["Settings.LanguageSection"] = "Idioma de la Interfaz",
        ["Settings.LanguageLabel"] = "Idioma",
        ["Settings.LanguageAuto"] = "Automático (Idioma del sistema)",
        ["Settings.LanguageSpanish"] = "Español",
        ["Settings.LanguageEnglish"] = "English",
        ["Settings.DetectedLanguage"] = "Idioma activo actual",
        ["Settings.ConfigPath"] = "Archivo de configuración",
        ["Settings.ResetButton"] = "Restablecer valores por defecto",
        ["Settings.SavedToast"] = "Configuración guardada automáticamente",

        ["Status.Ready"] = "Listo • Configuración persistente activa"
    };

    private static readonly IReadOnlyDictionary<string, string> English = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["App.Title"] = "TalkativeToon",
        ["App.Subtitle"] = "Phoneme PNGTuber Studio • Kroma Lab",
        ["App.VersionBadge"] = "Phase 1 • Foundation",

        ["Nav.Stage"] = "Stage Window",
        ["Nav.Audio"] = "Audio & Voice",
        ["Nav.Poses"] = "Poses & Layers",
        ["Nav.Settings"] = "Settings",

        ["Header.OpenStage"] = "Open Stage Window",
        ["Header.CloseStage"] = "Close Stage Window",
        ["Header.StageRunning"] = "Stage Active",
        ["Header.StageStopped"] = "Stage Closed",

        ["Stage.Title"] = "TalkativeToon — Stage (OBS)",
        ["Stage.SectionTitle"] = "OBS Stage Window",
        ["Stage.SectionDesc"] = "Control the dedicated character window for OBS Studio capture with transparent or Chroma Key backgrounds.",
        ["Stage.BackgroundMode"] = "Stage Background",
        ["Stage.BgTransparent"] = "Transparent (Alpha)",
        ["Stage.BgChromaGreen"] = "Chroma Green (#00FF00)",
        ["Stage.BgChromaMagenta"] = "Chroma Magenta (#FF00FF)",
        ["Stage.BgChromaBlue"] = "Chroma Blue (#0000FF)",
        ["Stage.BgCustom"] = "Custom Color",
        ["Stage.CustomHex"] = "Custom HEX Color",
        ["Stage.AlwaysOnTop"] = "Always on Top",
        ["Stage.Borderless"] = "Hide window borders",
        ["Stage.FlipHorizontal"] = "Flip character horizontally",
        ["Stage.PreviewHint"] = "Independent layer canvas preview (Body + Mouth)",
        ["Stage.PlaceholderBody"] = "Body Layer",
        ["Stage.PlaceholderMouth"] = "Mouth Layer (Active Phoneme)",
        ["Stage.TestPhonemeLabel"] = "Simulate phoneme on Stage",

        ["Audio.SectionTitle"] = "Spectral Audio Engine (MFCC)",
        ["Audio.SectionDesc"] = "Tune base Noise Gate and anti-flicker parameters. Live mic capture and phoneme calibration arrive in Phase 2.",
        ["Audio.NoiseGate"] = "Noise Gate Threshold (dB)",
        ["Audio.HoldTime"] = "Anti-flicker Hold Time (ms)",
        ["Audio.ReleaseTime"] = "Silence Release Time (ms)",
        ["Audio.Hysteresis"] = "Hysteresis Margin",
        ["Audio.NoAiBadge"] = "100% Spectral Analysis (MFCC) • Zero Local AI",

        ["Poses.SectionTitle"] = "Poses, Independent Layers & Hotkeys",
        ["Poses.SectionDesc"] = "Mouth and body run independently. Supports PNG, animated WebP, APNG, PNG sequences, GIF, and WebM/MP4 in Phase 3.",
        ["Poses.ActivePose"] = "Active Pose (preview)",
        ["Poses.MouthInheritanceHint"] = "Each pose inherits the base mouth set and can override individual phonemes and transforms (X, Y, scale, rotation).",

        ["Settings.SectionTitle"] = "Application Preferences",
        ["Settings.SectionDesc"] = "All changes are saved automatically and remembered across sessions.",
        ["Settings.Appearance"] = "Appearance & Theme (Kroma Lab)",
        ["Settings.ThemeLabel"] = "Visual Theme",
        ["Settings.ThemeDark"] = "Dark (Cyber-Industrial)",
        ["Settings.ThemeLight"] = "Light (Clean Corporate)",
        ["Settings.ThemeSystem"] = "Follow System Theme",
        ["Settings.LanguageSection"] = "Interface Language",
        ["Settings.LanguageLabel"] = "Language",
        ["Settings.LanguageAuto"] = "Automatic (System Language)",
        ["Settings.LanguageSpanish"] = "Español",
        ["Settings.LanguageEnglish"] = "English",
        ["Settings.DetectedLanguage"] = "Current active language",
        ["Settings.ConfigPath"] = "Configuration file",
        ["Settings.ResetButton"] = "Reset to defaults",
        ["Settings.SavedToast"] = "Settings saved automatically",

        ["Status.Ready"] = "Ready • Persistent settings active"
    };

    public static IReadOnlyDictionary<string, string> GetDictionary(string languageCode) =>
        string.Equals(languageCode, SpanishCode, StringComparison.OrdinalIgnoreCase)
            ? Spanish
            : English;

    public static IReadOnlyCollection<string> GetAllKeys() => English.Keys.ToArray();
}
