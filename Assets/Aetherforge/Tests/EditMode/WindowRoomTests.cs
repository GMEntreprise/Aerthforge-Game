using System.Linq;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>
    /// 3.1A, capture of 17:44: every window glowed the same flat orange. The window shader builds a room and picks a
    /// lamp from each window's own origin; a static batch merges the panes and gives them all one origin.
    /// </summary>
    public sealed class WindowRoomTests
    {
        [Test]
        public void NoWindowIsMergedIntoAStaticBatch()
        {
            EditorSceneManager.OpenScene(Paths.Scene, OpenSceneMode.Single);
            var windows = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r.sharedMaterials.Any(m => m != null && m.shader.name == "Aetherforge/Window")).ToList();
            Assert.That(windows.Count, Is.GreaterThan(20), "Béthel has its windows");
            var batched = windows.Where(r => GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.BatchingStatic)).ToList();
            Assert.That(batched.Select(r => r.name).Take(5), Is.Empty, batched.Count + " windows are statically batched");
        }

        [Test]
        public void TheWindowShaderShowsARoomNotAFlatFill()
        {
            Shader shader = Shader.Find("Aetherforge/Window");
            Assert.That(shader, Is.Not.Null);
            foreach (string property in new[] { "_RoomDepth", "_RoomWidth", "_StoreyHeight", "_LitShare" })
                Assert.That(shader.FindPropertyIndex(property), Is.GreaterThanOrEqualTo(0), property);
        }

        [Test]
        public void GroundFloorWindowsLookIntoTheRealRoom()
        {
            EditorSceneManager.OpenScene(Paths.Scene, OpenSceneMode.Single);
            var clear = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r.sharedMaterials.Any(m => m != null && m.shader.name == "Aetherforge/WindowClear")).ToList();
            Assert.That(clear.Count, Is.GreaterThanOrEqualTo(WorldBuilder.Houses.Count()), "at least one clear pane per house");
            foreach (MeshRenderer pane in clear)
            {
                Transform house = pane.transform;
                while (house.parent != null && house.Find("Interior") == null) house = house.parent;
                Assert.That(house.Find("Interior"), Is.Not.Null, pane.name + " belongs to a furnished house");
                Assert.That(pane.transform.position.y - house.position.y, Is.LessThan(1f), pane.name + " is on the ground floor");
            }
        }
    }
}
