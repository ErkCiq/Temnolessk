using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Temnolessk.EditorTools
{
    public static class GothicNoirImporter
    {
        private const string Destination = "Assets/UI/ThirdParty/GothicNoir";
        private static readonly string[] Names =
        {
            "dialog_box",
            "name_plate",
            "choice",
            "choice_hover",
            "choice_pressed",
            "round_button",
            "round_button_alt",
            "save_thumb_frame",
            "portrait_frame",
            "settings_panel",
            "scrollbar",
            "round_button_swords",
            "slider_track",
            "toggle_off",
            "slider_fill",
            "toggle_on",
            "close_button",
            "round_button_rose",
            "round_button_rose_alt",
            "checkbox",
            "checkbox_checked",
            "save_slot",
            "gallery_locked",
            "gallery_frame",
            "gallery_locked_hover",
            "title_plate",
            "button",
            "button_hover",
            "back_button",
            "quickmenu_strip",
            "icon_auto",
            "icon_skip",
            "icon_save",
            "icon_load",
            "icon_log",
            "icon_settings",
            "icon_hide",
            "icon_home",
            "icon_sound",
            "icon_favorite",
        };
        // Unity order: left, bottom, right, top. Full-size v1.0 sprites.
        private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "dialog_box", new Vector4(198, 132, 198, 132) },
            { "name_plate", new Vector4(85, 56, 85, 56) },
            { "choice", new Vector4(78, 52, 78, 52) },
            { "choice_hover", new Vector4(85, 57, 85, 57) },
            { "choice_pressed", new Vector4(78, 52, 78, 52) },
            { "round_button", new Vector4(61, 61, 61, 61) },
            { "save_thumb_frame", new Vector4(158, 157, 158, 157) },
            { "settings_panel", new Vector4(198, 132, 198, 132) },
            { "scrollbar", new Vector4(38, 38, 38, 38) },
            { "slider_track", new Vector4(54, 36, 54, 36) },
            { "slider_fill", new Vector4(53, 35, 53, 35) },
            { "close_button", new Vector4(130, 130, 130, 130) },
            { "save_slot", new Vector4(198, 132, 198, 132) },
            { "gallery_frame", new Vector4(183, 147, 183, 147) },
            { "title_plate", new Vector4(242, 161, 242, 161) },
            { "button", new Vector4(88, 59, 88, 59) },
            { "button_hover", new Vector4(79, 53, 79, 53) },
            { "back_button", new Vector4(71, 71, 71, 71) },
            { "quickmenu_strip", new Vector4(54, 36, 54, 36) },
        };

        [MenuItem("Temnolessk/UI/Import Gothic Noir (local only)")]
        public static void Import()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorUtility.DisplayDialog("Local licensed assets", "Before importing, exclude /Game/Assets/UI/ThirdParty/GothicNoir/ and /Game/Assets/UI/ThirdParty/GothicNoir.meta from Git. Never publish these paid assets. Select the unpacked GothicNoir_VN_UI_Kit folder next.", "I have configured Git ignore", "Cancel")) return;
            string root = EditorUtility.OpenFolderPanel("Select GothicNoir_VN_UI_Kit", "", "");
            if (string.IsNullOrEmpty(root)) return;
            string source = Path.Combine(root, "PNG", "full");
            string dest = Path.GetFullPath(Path.Combine(Application.dataPath, "UI/ThirdParty/GothicNoir"));
            try
            {
                foreach (string name in Names)
                {
                    string src = Path.Combine(source, name + ".png");
                    if (!File.Exists(src)) throw new FileNotFoundException("Expected v1.0 file missing: " + src);
                    string target = Path.Combine(dest, name + ".png");
                    if (File.Exists(target) && !SameBytes(src, target))
                        throw new IOException("Existing modified file will not be overwritten: " + target);
                }
                Directory.CreateDirectory(dest);
                foreach (string name in Names)
                {
                    string target = Path.Combine(dest, name + ".png");
                    if (!File.Exists(target)) File.Copy(Path.Combine(source, name + ".png"), target);
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                int count = 0;
                foreach (string name in Names)
                {
                    string path = Destination + "/" + name + ".png";
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) throw new InvalidOperationException("Texture importer not found: " + path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize = 2048;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.filterMode = FilterMode.Bilinear;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteBorder = Borders.TryGetValue(name, out Vector4 border) ? border : Vector4.zero;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                    if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                        throw new InvalidOperationException("Sprite not imported: " + path);
                    count++;
                }
                Debug.Log($"Gothic Noir: imported {count} local sprites; {Borders.Count} with 9-slice borders.");
                EditorUtility.DisplayDialog("Gothic Noir", $"Imported {count} sprites. No scenes changed. Check Git status before committing.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogError("Gothic Noir import failed (some local files may already exist): " + ex);
                EditorUtility.DisplayDialog("Import failed", ex.Message, "OK");
            }
        }

        private static bool SameBytes(string a, string b)
        {
            byte[] x = File.ReadAllBytes(a), y = File.ReadAllBytes(b);
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
            return true;
        }
    }
}
