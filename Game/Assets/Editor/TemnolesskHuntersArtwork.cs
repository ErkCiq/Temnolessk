using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Temnolessk.EditorTools
{
    public static class TemnolesskHuntersArtwork
    {
        [MenuItem("Temnolessk/Gameplay/Apply Hunters Artwork")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string assetPath = "Assets/Art/Backgrounds/hunters_battle.png";
            const string scenePath = "Assets/Scenes/BattleHunters.unity";
            string previous = SceneManager.GetActiveScene().path;
            try
            {
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (!importer) throw new InvalidOperationException("Missing " + assetPath);
                if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().Single();
                var scene = EditorSceneManager.OpenScene(scenePath);
                var image = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Image>(true))
                    .Single(i => i.name == "BattleBackground");
                Undo.RecordObject(image, "Assign hunters artwork");
                image.sprite = sprite;
                image.overrideSprite = null;
                image.color = Color.white;
                EditorUtility.SetDirty(image);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save BattleHunters");
                AssetDatabase.SaveAssets();
                Debug.Log("Hunters artwork assigned and BattleHunters saved.");
            }
            catch (Exception e) { Debug.LogException(e); }
            finally
            {
                if (!string.IsNullOrEmpty(previous) && previous != SceneManager.GetActiveScene().path && !SceneManager.GetActiveScene().isDirty)
                    EditorSceneManager.OpenScene(previous);
            }
        }
    }
}
