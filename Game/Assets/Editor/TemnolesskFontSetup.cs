using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Temnolessk.EditorTools
{
    public static class TemnolesskFontSetup
    {
        private const string Root = "Assets/UI/Fonts";
        private const string Output = Root + "/Generated";
        private const string Required = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789"
            + "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя"
            + " .,:;!?-—«»/()";
        private const string Extra = "–…„“”‘’№%+−=<>[]{}*_&@#\"'\\|~₽";
        internal sealed class Fonts
        {
            public TMP_FontAsset Bold, SemiBold, Body, Medium;
        }
        [MenuItem("Temnolessk/UI/Prepare Stage 3 Fonts")]
        private static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            try { GetFonts(); Debug.Log("Stage 3: fonts ready in " + Output); }
            catch (Exception ex) { Debug.LogException(ex); }
        }
        internal static Fonts GetFonts()
        {
            if (!AssetDatabase.IsValidFolder(Root)) throw new InvalidOperationException("Missing " + Root);
            var names = new[] {"CormorantGaramond-Bold", "CormorantGaramond-SemiBold", "EBGaramond-Regular", "EBGaramond-Medium"};
            // Locate every font before writing any assets. Folder spelling can vary.
            var paths = AssetDatabase.FindAssets("t:Font", new[] {Root}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var sources = names.Select(n => paths.FirstOrDefault(p => string.Equals(Path.GetFileNameWithoutExtension(p), n, StringComparison.OrdinalIgnoreCase))).ToArray();
            for (int i = 0; i < names.Length; i++)
                if (sources[i] == null) throw new InvalidOperationException("Missing static TTF: " + names[i] + ".ttf under " + Root);
            if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder(Root, "Generated");
            var assets = names.Select((n,i) => Create(n, sources[i])).ToArray();
            AssetDatabase.SaveAssets();
            return new Fonts { Bold = assets[0], SemiBold = assets[1], Body = assets[2], Medium = assets[3] };
        }
        private static TMP_FontAsset Create(string name, string sourcePath)
        {
            string path = Output + "/" + name + " SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null)
            {
                if (!Required.All(c => existing.HasCharacter(c))) throw new InvalidOperationException("Existing TMP font misses required glyphs: " + path);
                return existing;
            }
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null) throw new InvalidOperationException("Cannot import font: " + sourcePath);
            var asset = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            if (asset == null) throw new InvalidOperationException("Cannot generate TMP font: " + name);
            asset.name = name + " SDF";
            if (!asset.TryAddCharacters(Required, out string missing))
                throw new InvalidOperationException(name + " lacks required characters: " + missing);
            if (!asset.TryAddCharacters(Extra, out string optionalMissing)) Debug.Log("Optional glyphs unavailable in " + name + ": " + optionalMissing);
            // Stable atlas, no runtime modifications to generated assets.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/MenuCyrillic.asset");
            if (fallback != null && asset.fallbackFontAssetTable != null && !asset.fallbackFontAssetTable.Contains(fallback)) asset.fallbackFontAssetTable.Add(fallback);
            AssetDatabase.CreateAsset(asset, path);
            if (asset.material != null && !AssetDatabase.Contains(asset.material)) AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (var texture in asset.atlasTextures)
                if (texture != null && !AssetDatabase.Contains(texture)) AssetDatabase.AddObjectToAsset(texture, asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }
        internal static void Assign(TMP_Text label, TMP_FontAsset font)
        {
            if (label == null) return;
            Undo.RecordObject(label, "Stage 3 typography");
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.fontStyle = FontStyles.Normal;
            EditorUtility.SetDirty(label);
        }
        [MenuItem("Temnolessk/UI/Apply Fonts to Current Location")]
        private static void ApplyLocation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!new[]{"TownSquare","Tavern","Church","Casino","MayorHouse"}.Contains(scene.name))
            { EditorUtility.DisplayDialog("Stage 3", "Open a location scene first.", "OK"); return; }
            try
            {
                var fonts = GetFonts();
                foreach (var root in scene.GetRootGameObjects())
                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    string n = label.gameObject.name;
                    if (n == "Narrative text" || n == "Dialogue text") Assign(label, fonts.Body);
                    else if (n == "Label") Assign(label, fonts.Medium);
                    else if (n == "Speaker") Assign(label, fonts.Bold);
                    else Assign(label, fonts.SemiBold);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("Stage 3: location fonts applied. Inspect and save Ctrl+S.");
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }
    }
}
