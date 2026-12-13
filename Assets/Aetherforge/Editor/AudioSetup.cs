using System;
using System.Linq;
using System.Reflection;
using Aetherforge.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Aetherforge.EditorTools
{
    internal static class AudioSetup
    {
        private const string Clips = Paths.Content + "/Audio/";
        private const string MixerPath = Paths.Settings + "/Audio/AetherforgeMixer.mixer";
        public const string BankPath = Paths.Settings + "/Audio/SoundBank.asset";

        public static AudioMixer Mixer => Paths.Require<AudioMixer>(MixerPath);
        public static AudioMixerGroup Group(string name) => Mixer.FindMatchingGroups(name).First(g => g.name == name);
        public static AudioClip Clip(string name) => Paths.Require<AudioClip>(Clips + name + ".wav");

        public static void Configure()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Paths.Content + "/Audio" })) Import(AssetDatabase.GUIDToAssetPath(guid));
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) == null) CreateMixer();

            SoundBank bank = Paths.LoadOrCreate(BankPath, ScriptableObject.CreateInstance<SoundBank>);
            bank.Mixer = Mixer;
            bank.Effects = Group("Effects");
            bank.Interface = Group("UI");
            bank.Footsteps = ((GroundSurface[])Enum.GetValues(typeof(GroundSurface))).Select(s => new SoundBank.FootstepSet
            {
                Surface = s,
                Clips = Enumerable.Range(1, 5).Select(i => Clip("Step_" + s + "_" + i)).ToArray()
            }).ToArray();
            bank.Discover = Clip("Aether_Discover");
            bank.Gather = Clip("Aether_Gather");
            bank.Collect = Clip("Aether_Collect");
            bank.Open = Clip("UI_Open");
            bank.Close = Clip("UI_Close");
            bank.Confirm = Clip("UI_Confirm");
            bank.Denied = Clip("UI_Denied");
            EditorUtility.SetDirty(bank);
        }

        private static void Import(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            if (importer.userData == "aetherforge") return;
            bool music = path.Contains("Music_"), ambience = path.Contains("Amb_");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music || ambience ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = music;
            importer.userData = "aetherforge";
            importer.SaveAndReimport();
        }

        /// <summary>Unity exposes no public API to author mixers, hence the reflection. Runs once; the asset is then edited normally.</summary>
        private static void CreateMixer()
        {
            Paths.EnsureFolder(Paths.Settings + "/Audio");
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Assembly editor = typeof(AudioImporter).Assembly;
            Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
            Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            object mixer = controllerType.GetMethod("CreateMixerControllerAtPath", any).Invoke(null, new object[] { MixerPath });
            object master = controllerType.GetProperty("masterGroup", any).GetValue(mixer);
            MethodInfo create = controllerType.GetMethod("CreateNewGroup", any), attach = controllerType.GetMethod("AddChildToParent", any);
            object music = null;
            foreach (string name in new[] { "Ambience", "Music", "Effects", "UI" })
            {
                object group = create.Invoke(mixer, new object[] { name, false });
                attach.Invoke(mixer, new[] { group, master });
                if (name == "Music") music = group;
            }
            foreach ((object group, string exposed) in new[] { (master, "MasterVolume"), (music, "MusicVolume") })
            {
                object guid = group.GetType().GetMethod("GetGUIDForVolume", any).Invoke(group, null);
                controllerType.GetMethod("AddExposedParameter", any).Invoke(mixer, new[] { Activator.CreateInstance(pathType, any, null, new[] { group, guid }, null) });
                PropertyInfo list = controllerType.GetProperty("exposedParameters", any);
                var parameters = (Array)list.GetValue(mixer);
                for (int i = 0; i < parameters.Length; i++)
                {
                    object entry = parameters.GetValue(i);
                    if (!entry.GetType().GetField("guid", any).GetValue(entry).Equals(guid)) continue;
                    entry.GetType().GetField("name", any).SetValue(entry, exposed);
                    parameters.SetValue(entry, i);
                }
                list.SetValue(mixer, parameters);
            }
            EditorUtility.SetDirty((UnityEngine.Object)mixer);
            AssetDatabase.SaveAssets();
        }
    }
}
