using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aetherforge.EditorTools
{
    /// <summary>Editor-time captures used to review composition without entering Play mode.</summary>
    internal static class Screenshots
    {
        public static void Scout()
        {
            EditorSceneManager.OpenScene(Paths.Scene);
            foreach ((string name, Vector3 eye, Vector3 target) in new[]
            {
                ("arrival", new Vector3(-2f, 7.6f, -52f), new Vector3(1f, 3.6f, -20f)),
                ("square", new Vector3(-3f, 2.6f, -14f), new Vector3(2f, 2.6f, 10f)),
                ("workshop", new Vector3(4f, 2.6f, -5f), new Vector3(16f, 2f, -2f)),
                ("inn", new Vector3(3f, 2.8f, -4f), new Vector3(-16f, 3f, 4f)),
                ("bridge", new Vector3(-6f, 2.8f, 18f), new Vector3(5f, 0.3f, 27f)),
                ("arch", new Vector3(3f, 3.2f, 37f), new Vector3(7f, 3.2f, 48f)),
                ("viewpoint", new Vector3(-42f, 10.5f, -22f), new Vector3(0f, 2f, 5f)),
                ("aerial", new Vector3(-45f, 45f, -65f), new Vector3(2f, 0f, 5f))
            }) Capture(name, eye, target);
        }

        private static void Capture(string name, Vector3 eye, Vector3 target)
        {
            var go = new GameObject("Scout", typeof(Camera));
            Camera camera = go.GetComponent<Camera>();
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            camera.fieldOfView = 55f;
            camera.farClipPlane = 1500f;
            camera.allowHDR = true;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var texture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = texture;
            camera.Render();
            camera.Render();
            RenderTexture.active = texture;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Logs/Scout");
            File.WriteAllBytes("Logs/Scout/" + name + ".png", image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(go);
        }
    }
}
