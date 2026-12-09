using System;
using System.IO;
using System.Linq;
using Temnolessk.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace Temnolessk.EditorTools
{
    public static class TemnolesskStage4C
    {
        private static readonly string[] Names={"TownSquare","Tavern","Church","Casino","MayorHouse"};
        [MenuItem("Temnolessk/UI/Apply Stage 4C - Dialogue and History")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            string previous=SceneManager.GetActiveScene().path;
            try
            {
                var street=FindArt("street","streets","street_inside","улица","ulitsa","ulica");
                if(!street)street=PickArt("Select STREET illustration");
                var casino=FindArt("casino_inside","casino","казино");
                if(!casino)casino=PickArt("Select CASINO illustration");
                if(!street||!casino){Debug.LogWarning("Stage 4C cancelled: both new illustrations are required.");return;}
                // Preflight all five scenes before saving any scene.
                foreach(var name in Names){var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");FindRoot(scene);}
                foreach(var name in Names)
                {
                    var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");var vn=FindRoot(scene);var root=vn.transform;
                    if(!root.GetComponent<DialogueExtras>())root.gameObject.AddComponent<DialogueExtras>();
                    vn.SetIntroStreet(name=="TownSquare"?street:null);EditorUtility.SetDirty(vn);
                    if(name=="Casino")
                    {
                        var bg=root.Find("Artwork viewport/BackgroundImage");var image=bg.GetComponent<Image>();image.sprite=casino;image.color=Color.white;
                        var cover=bg.GetComponent<BackgroundCover>()??bg.gameObject.AddComponent<BackgroundCover>();cover.SetSprite(casino);cover.SetTint(Color.white);EditorUtility.SetDirty(cover);
                        var fit=bg.GetComponent<AspectRatioFitter>();if(fit)fit.aspectRatio=casino.rect.width/casino.rect.height;
                    }
                    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed: "+name);
                }
                AssetDatabase.SaveAssets();Debug.Log("Stage 4C: saved 5 location scenes. Test from MainMenu.");
            }
            catch(Exception e){Debug.LogException(e);EditorUtility.DisplayDialog("Stage 4C",e.Message,"OK");}
            finally{if(!string.IsNullOrEmpty(previous)&&!SceneManager.GetActiveScene().isDirty)EditorSceneManager.OpenScene(previous);}
        }
        private static VNDialogue FindRoot(Scene scene)
        {
            var vn=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<VNDialogue>(true)).FirstOrDefault(v=>v.gameObject.activeInHierarchy);
            if(!vn||!vn.transform.Find("Stage 4 HUD/Dialogue panel")||!vn.transform.Find("Artwork viewport/BackgroundImage"))throw new Exception("Stage 4B must be applied and saved in "+scene.name);
            return vn;
        }
        private static Sprite FindArt(params string[] names)
        {
            foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Art/Backgrounds"}).Select(AssetDatabase.GUIDToAssetPath))
                if(names.Any(n=>string.Equals(n,Path.GetFileNameWithoutExtension(path),StringComparison.OrdinalIgnoreCase)))return SpriteAt(path);
            return null;
        }
        private static Sprite PickArt(string title)
        {
            var path=EditorUtility.OpenFilePanel(title,Application.dataPath+"/Art/Backgrounds","");if(string.IsNullOrEmpty(path))return null;
            path=path.Replace('\\','/');var prefix=Application.dataPath.Replace('\\','/')+"/Art/Backgrounds/";
            if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new Exception("Select an image under Assets/Art/Backgrounds.");
            return SpriteAt("Assets/Art/Backgrounds/"+path.Substring(prefix.Length));
        }
        private static Sprite SpriteAt(string path)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(!importer)return null;
            if(importer.textureType!=TextureImporterType.Sprite||importer.spriteImportMode!=SpriteImportMode.Single){importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();}
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)??AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }
    }
}
