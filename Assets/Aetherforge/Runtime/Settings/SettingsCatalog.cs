using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherforge.Settings
{
    public enum SettingSection { General, Character, Camera, Gamepad, Graphics, Display, Audio, Accessibility, Interface }
    public enum SettingKind { Toggle, Slider, Choice }

    public enum SettingId
    {
        Language, Hints, QuestTracker, ConfirmQuit,
        SprintToggle, CrouchToggle, WalkByDefault,
        MouseX, MouseY, InvertX, InvertY, CameraDistance, FieldOfView, CameraSmoothing, Recentre,
        PadSensitivity, DeadZone, Vibration,
        Quality, Shadows, Vegetation, Textures, AntiAliasing, AmbientOcclusion, RenderScale,
        Resolution, Fullscreen, VSync, FrameLimit,
        MasterVolume, MusicVolume, AmbienceVolume, EffectsVolume, InterfaceVolume,
        InterfaceScale, TextSize, ReducedMotion, ResidentGreetings, GreetingInterval, VoiceVolume, Subtitles,
        Tutorials, HudMode, MinimapRotation, SubtitleBackground, FishingAssist,
        BellVolume
    }

    public sealed class SettingDefinition
    {
        internal SettingDefinition(SettingId id, SettingSection section, SettingKind kind, string key, float fallback, float min, float max, float step, string format, string[] choices)
        {
            Id = id; Section = section; Kind = kind; StoreKey = key; Default = fallback; Min = min; Max = max; Step = step; Format = format; Choices = choices;
        }

        public SettingId Id { get; }
        public SettingSection Section { get; }
        public SettingKind Kind { get; }
        public string StoreKey { get; }
        public float Default { get; }
        public float Min { get; }
        public float Max { get; }
        public float Step { get; }
        /// <summary>How a slider value reads: percent, degrees, metres…</summary>
        public string Format { get; }
        /// <summary>Text keys of the choices.</summary>
        public IReadOnlyList<string> Choices { get; }
        public string LabelKey => "settings." + Id;

        public float Sanitize(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return Default;
            return Math.Max(Min, Math.Min(Max, (float)(Math.Round((value - Min) / Step) * Step + Min)));
        }
    }

    /// <summary>Every preference of the game. The settings screen is generated from this list.</summary>
    public static class SettingsCatalog
    {
        public const int MaxResolutions = 64;

        public static readonly IReadOnlyList<SettingDefinition> All = new[]
        {
            // Stored under its first name, so that a language chosen before Spanish existed is kept.
            new SettingDefinition(SettingId.Language, SettingSection.General, SettingKind.Choice, "settings.English", 0f, 0f, 2f, 1f, null, new[] { "language.fr", "language.en", "language.es" }),
            Toggle(SettingId.ResidentGreetings, SettingSection.General, true),
            Slider(SettingId.GreetingInterval, SettingSection.General, 75f, 60f, 120f, 5f, "s"),
            Slider(SettingId.VoiceVolume, SettingSection.Audio, 0.8f, 0f, 1f, 0.01f, "%"),
            // The belfry's own volume (phase 1.4E), applied to the bell itself, on top of the ambience group.
            Slider(SettingId.BellVolume, SettingSection.Audio, 0.8f, 0f, 1f, 0.01f, "%"),
            Toggle(SettingId.Subtitles, SettingSection.Accessibility, true),
            Toggle(SettingId.SubtitleBackground, SettingSection.Accessibility, true),
            Toggle(SettingId.FishingAssist, SettingSection.Accessibility, false),
            Toggle(SettingId.Tutorials, SettingSection.Interface, true),
            Choice(SettingId.HudMode, SettingSection.Interface, 0, "choice.full", "choice.minimal", "choice.hidden"),
            Toggle(SettingId.MinimapRotation, SettingSection.Interface, true),
            Toggle(SettingId.Hints, SettingSection.Interface, true),
            Toggle(SettingId.QuestTracker, SettingSection.Interface, true),
            Toggle(SettingId.ConfirmQuit, SettingSection.General, true),

            Choice(SettingId.SprintToggle, SettingSection.Character, 0, "choice.hold", "choice.toggle"),
            Choice(SettingId.CrouchToggle, SettingSection.Character, 0, "choice.hold", "choice.toggle"),
            Choice(SettingId.WalkByDefault, SettingSection.Character, 0, "choice.run", "choice.walk"),

            Slider(SettingId.MouseX, SettingSection.Camera, 1f, 0.2f, 3f, 0.05f, "x", "settings.sensitivity"),
            Slider(SettingId.MouseY, SettingSection.Camera, 1f, 0.2f, 3f, 0.05f, "x"),
            Toggle(SettingId.InvertX, SettingSection.Camera, false),
            Toggle(SettingId.InvertY, SettingSection.Camera, false),
            Slider(SettingId.CameraDistance, SettingSection.Camera, 4.5f, 2.5f, 6.5f, 0.1f, "m"),
            Slider(SettingId.FieldOfView, SettingSection.Camera, 55f, 45f, 75f, 1f, "deg"),
            Slider(SettingId.CameraSmoothing, SettingSection.Camera, 0.4f, 0f, 1f, 0.05f, "%"),
            Toggle(SettingId.Recentre, SettingSection.Camera, false),

            Slider(SettingId.PadSensitivity, SettingSection.Gamepad, 1f, 0.2f, 3f, 0.05f, "x"),
            Slider(SettingId.DeadZone, SettingSection.Gamepad, 0.15f, 0.05f, 0.4f, 0.01f, "%"),
            Toggle(SettingId.Vibration, SettingSection.Gamepad, true),

            Choice(SettingId.Quality, SettingSection.Graphics, 2, "quality.low", "quality.medium", "quality.high"),
            Choice(SettingId.Shadows, SettingSection.Graphics, 2, "choice.off", "choice.hard", "choice.soft"),
            Slider(SettingId.Vegetation, SettingSection.Graphics, 1f, 0.2f, 1f, 0.1f, "%"),
            Choice(SettingId.Textures, SettingSection.Graphics, 2, "quality.low", "quality.medium", "quality.high"),
            Choice(SettingId.AntiAliasing, SettingSection.Graphics, 2, "choice.off", "choice.fxaa", "choice.smaa"),
            Toggle(SettingId.AmbientOcclusion, SettingSection.Graphics, true),
            Slider(SettingId.RenderScale, SettingSection.Graphics, 1f, 0.6f, 1f, 0.05f, "%"),

            // Index into the resolutions of the current monitor; 0 keeps the desktop resolution.
            Slider(SettingId.Resolution, SettingSection.Display, 0f, 0f, MaxResolutions, 1f, "resolution"),
            Toggle(SettingId.Fullscreen, SettingSection.Display, true),
            Toggle(SettingId.VSync, SettingSection.Display, true),
            Choice(SettingId.FrameLimit, SettingSection.Display, 2, "choice.unlimited", "choice.30", "choice.60", "choice.120"),

            Slider(SettingId.MasterVolume, SettingSection.Audio, 0.8f, 0f, 1f, 0.01f, "%", "settings.volume"),
            Slider(SettingId.MusicVolume, SettingSection.Audio, 0.7f, 0f, 1f, 0.01f, "%", "settings.music"),
            Slider(SettingId.AmbienceVolume, SettingSection.Audio, 1f, 0f, 1f, 0.01f, "%"),
            Slider(SettingId.EffectsVolume, SettingSection.Audio, 1f, 0f, 1f, 0.01f, "%"),
            Slider(SettingId.InterfaceVolume, SettingSection.Audio, 1f, 0f, 1f, 0.01f, "%"),

            Slider(SettingId.InterfaceScale, SettingSection.Interface, 1f, 0.8f, 1.2f, 0.05f, "%"),
            Choice(SettingId.TextSize, SettingSection.Interface, 1, "choice.small", "choice.normal", "choice.large", "choice.very_large"),
            Toggle(SettingId.ReducedMotion, SettingSection.Accessibility, false)
        };

        private static readonly Dictionary<SettingId, SettingDefinition> ById = All.ToDictionary(d => d.Id);

        public static SettingDefinition Of(SettingId id) => ById[id];
        /// <summary>Settings of a section, followed by those of other sections that help accessibility.</summary>
        public static IEnumerable<SettingDefinition> In(SettingSection section)
        {
            IEnumerable<SettingDefinition> own = All.Where(d => d.Section == section);
            return section == SettingSection.Accessibility ? own.Concat(new[] { SettingId.SprintToggle, SettingId.CrouchToggle, SettingId.TextSize, SettingId.InterfaceScale }.Select(Of)) : own;
        }

        public static bool IsDisplay(SettingId id) => id == SettingId.Resolution || id == SettingId.Fullscreen;

        private static SettingDefinition Toggle(SettingId id, SettingSection section, bool on) => new SettingDefinition(id, section, SettingKind.Toggle, "settings." + id, on ? 1f : 0f, 0f, 1f, 1f, null, null);
        private static SettingDefinition Choice(SettingId id, SettingSection section, int index, params string[] keys) => new SettingDefinition(id, section, SettingKind.Choice, "settings." + id, index, 0f, keys.Length - 1, 1f, null, keys);
        private static SettingDefinition Slider(SettingId id, SettingSection section, float value, float min, float max, float step, string format, string key = null) => new SettingDefinition(id, section, SettingKind.Slider, key ?? "settings." + id, value, min, max, step, format, null);
    }
}
