using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 2.8 graphics pipeline: provenance of every CC0 file, import settings of the scans, complete materials,
    /// and the scanned vegetation actually standing in the valley.
    /// </summary>
    public sealed class UnityGraphicsTests
    {
        private const string ThirdParty = "Assets/Aetherforge/Content/ThirdParty/";

        /// <summary>The manifest written by Tools/fetch_cc0.py (indented JSON, one key per line).</summary>
        private static string Manifest(string source) => File.ReadAllText(ThirdParty + source + "/MANIFEST.json");

        private static HashSet<string> ListedFiles(string manifest) =>
            new HashSet<string>(Regex.Matches(manifest, "\"([^\"/]+\\.(?:jpg|png|exr))\": \\{").Cast<Match>().Select(m => m.Groups[1].Value));

        private static IEnumerable<string> FilesOf(string source) => Directory.GetFiles(ThirdParty + source, "*", SearchOption.AllDirectories)
            .Select(f => f.Replace('\\', '/')).Where(f => !f.EndsWith(".meta") && !f.EndsWith("MANIFEST.json") && !f.EndsWith(".DS_Store"));

        [Test]
        public void EveryPolyHavenFileIsListedWithItsSourceAndLicence()
        {
            string manifest = Manifest("PolyHaven");
            Assert.That(manifest, Does.Contain("\"license\": \"CC0 1.0\""));
            HashSet<string> listed = ListedFiles(manifest);
            foreach (string file in FilesOf("PolyHaven"))
            {
                string name = Path.GetFileName(file);
                // Foliage atlases are packed from two listed maps of the same model (colour and alpha).
                if (name.EndsWith("_rgba.png"))
                {
                    string folder = Path.GetFileName(Path.GetDirectoryName(file));
                    Assert.That(listed.Any(l => l.StartsWith(folder) && l.Contains("alpha")), name + " is packed from an unlisted alpha map");
                    continue;
                }
                Assert.That(listed, Does.Contain(name), name + " has no recorded source");
            }
        }

        [Test]
        public void EveryAmbientCgScanIsListedWithItsArchiveChecksum()
        {
            string manifest = Manifest("AmbientCG");
            Assert.That(manifest, Does.Contain("\"license\": \"CC0 1.0\""));
            foreach (string file in FilesOf("AmbientCG"))
            {
                string id = Path.GetFileName(Path.GetDirectoryName(file));
                Match entry = Regex.Match(manifest, "\"" + Regex.Escape(id) + "\": \\{[^}]*\"sha256\": \"([0-9a-f]{64})\"");
                Assert.That(entry.Success, file + " has no recorded source and checksum");
            }
        }

        [Test]
        public void ScansImportWithTheRightColourSpaceAndType()
        {
            foreach (string folder in new[] { ThirdParty + "PolyHaven", ThirdParty + "AmbientCG" })
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    string name = Path.GetFileNameWithoutExtension(path);
                    if (name.EndsWith("_nor") || name.EndsWith("_nor_gl"))
                        Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.NormalMap), path);
                    else if (name.EndsWith("_arm"))
                        Assert.That(importer.sRGBTexture, Is.False, path + " holds data, not colour");
                    else if (name.EndsWith("_diff") || name.EndsWith("_diffuse") || name.EndsWith("_rgba"))
                        Assert.That(importer.sRGBTexture, Is.True, path + " is colour");
                }
        }

        [Test]
        public void ScannedSurfacesCarryAllThreeMaps()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Paths.Materials }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(material.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"), material.name + " would render pink");
                Texture albedo = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                string source = albedo != null ? AssetDatabase.GetAssetPath(albedo) : string.Empty;
                if (!source.Contains("/ThirdParty/PolyHaven/Textures/") && !source.Contains("/ThirdParty/AmbientCG/")) continue;
                if (!material.HasProperty("_BumpMap") || !material.HasProperty("_OrmMap")) continue; // cloth on the foliage shader: weave only
                Assert.That(material.GetTexture("_BumpMap"), Is.Not.Null, material.name + " lacks its scanned normal map");
                Assert.That(material.GetTexture("_OrmMap"), Is.Not.Null, material.name + " lacks its scanned roughness");
            }
        }

        [TestCase("Pine_3", "Conifer_3")]
        [TestCase("Pine_5", "Conifer_1")]
        [TestCase("CommonTree_5", "Broadleaf_2")]
        [TestCase("TwistedTree_1", "Broadleaf_1")]
        [TestCase("Fern_1", "Fern_1")]
        [TestCase("Bush_Common", "Shrub_1")]
        [TestCase("Bush_Common_Flowers", "Shrub_2")]
        [TestCase("Flower_3_Group", "Wildflower_1")]
        [TestCase("Flower_4_Single", "Wildflower_2")]
        [TestCase("Clover_2", "GrassClump_2")]
        [TestCase("Mushroom_Common", null)]
        [TestCase("Rock_Medium_1", null)]
        public void EachStylisedPlantHasItsScannedReplacement(string stylised, string scanned) =>
            Assert.That(WorldBuilder.RealisticPlant(stylised), Is.EqualTo(scanned));

        [Test]
        public void TheValleyGrowsOnlyScannedTreesAndShrubs()
        {
            EditorSceneManager.OpenScene(Paths.Scene, OpenSceneMode.Single);
            var stylised = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
                .Where(f => f.sharedMesh != null)
                .Select(f => AssetDatabase.GetAssetPath(f.sharedMesh))
                .Where(p => p.Contains("/Quaternius/Nature/Models/") && WorldBuilder.RealisticPlant(Path.GetFileNameWithoutExtension(p)) != null)
                .Distinct().ToList();
            Assert.That(stylised, Is.Empty, "Stylised plants left in the valley");
            int scanned = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
                .Count(f => f.sharedMesh != null && AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(WorldBuilder.Vegetation));
            Assert.That(scanned, Is.GreaterThan(400), "Scanned trees, shrubs and ferns in the valley");
            Terrain terrain = Object.FindAnyObjectByType<Terrain>();
            Assert.That(terrain.terrainData.detailPrototypes.All(d => d.prototype.name.StartsWith("GrassClump")), "Meadow grass is scanned");
            Assert.That(terrain.terrainData.terrainLayers.All(l => AssetDatabase.GetAssetPath(l.diffuseTexture).Contains("/ThirdParty/")), "Ground layers are scanned");
        }
    }
}
