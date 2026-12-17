using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    public static class SetupMenu
    {
        [MenuItem("Aetherforge/Setup/Create Initial Configuration")]
        public static void CreateConfiguration()
        {
            ProjectSetup.Apply();
            ModelImport.ConfigureTextures();
            TripoProps.Configure();
            AnimalImport.Configure();
            AubinBuilder.ImportTripo();
            MaterialLibrary.Build();
            ModelImport.ConfigureModels();
            ModelImport.ConfigureMixamo();
            AudioSetup.Configure();
            ContentSetup.Configure();
            AubinBuilder.Build();
            TripoCharacters.Build();
            CharacterModels.AddModelField();
            CharacterModels.AddWeaponField();
            AssetDatabase.SaveAssets();
            Debug.Log("AETHERFORGE configuration ready");
        }

        [MenuItem("Aetherforge/Setup/Create First Playable Scene")]
        public static void CreateScene()
        {
            WorldBuilder.Build();
            GameplayBuilder.Build();
            MapBaker.Bake();
            WorldBuilder.Save();
            TitleBuilder.Build();
            Debug.Log("AETHERFORGE scene ready");
        }

        /// <summary>Full rebuild used by command-line tooling.</summary>
        public static void CreateAll()
        {
            CreateConfiguration();
            CreateScene();
        }

        [MenuItem("Aetherforge/Setup/Validate Project")]
        public static void ValidateProject() => Report("Project", Validation.Project());

        [MenuItem("Aetherforge/Setup/Validate Scene References")]
        public static void ValidateScene()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Paths.Scene);
            Report("Scene", Validation.Scene());
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Paths.Title);
            Report("Title", Validation.TitleScene());
        }

        [MenuItem("Aetherforge/Setup/Run Content Validation")]
        public static void ValidateContent() => Report("Content", Validation.Content());

        private static void Report(string subject, System.Collections.Generic.List<string> problems)
        {
            foreach (string problem in problems) Debug.LogError(subject + ": " + problem);
            if (problems.Count == 0) Debug.Log("AETHERFORGE " + subject + " validation passed");
        }
    }
}
