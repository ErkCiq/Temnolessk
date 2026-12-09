using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Temnolessk.UI;
namespace Temnolessk.EditorTools
{
    public static class TemnolesskStage5B
    {
        [MenuItem("Temnolessk/Gameplay/Apply Stage 5B Integration")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            string previous=SceneManager.GetActiveScene().path;
            try {
                var street=SpriteAt("street","town_square");if(!street)throw new Exception("Missing street.png or town_square.png");
                var lab=SpriteAt("laboratory_outside","alchemist_house","alchemist_outside");
                if(!lab){Debug.LogWarning("Alchemist exterior absent. Using street as a temporary background.");lab=street;}
                var night=SpriteAt("pereulok_with_vampire","street_night")??street;
                var entries=new[]{
                    Entry("street","Городская площадь",street,"streets"),
                    Entry("tavern","Таверна",SpriteAt("tavern_inside")??street,"tavern"),
                    Entry("church","Церковь",SpriteAt("church_inside")??street,"church"),
                    Entry("crypt","Крипта",SpriteAt("crypt")??street,"crypt"),
                    Entry("casino","Казино",SpriteAt("casino","casino_inside")??street,"casino"),
                    Entry("alchemist_house","Дом алхимика",lab,"streets"),
                    Entry("room_night","Комната",SpriteAt("dorogaya_komnata")??night,"night_theme"),
                    Entry("stable_night","Конюшня",SpriteAt("konushnya")??night,"night_theme"),
                    Entry("street_night","Улица",night,"night_theme"),
                    Entry("night","Ночное столкновение",night,"night_theme")};
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/TownSquare.unity");
                var vn=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<VNDialogue>(true)).FirstOrDefault(v=>v.gameObject.activeInHierarchy);
                if(!vn||!vn.transform.Find("Stage 4 HUD")||!vn.transform.Find("Artwork viewport/BackgroundImage")||!vn.GetComponent<DialogueExtras>())throw new Exception("Stage 4F HUD missing in TownSquare");
                // Respect the background manually corrected by the developer in Stage 4F.
                var existing=vn.transform.Find("Artwork viewport/BackgroundImage").GetComponent<Image>().sprite;
                if(existing && !string.Equals(Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(existing)),"main_menu",StringComparison.OrdinalIgnoreCase))entries[0].sprite=existing;
                var presenter=vn.GetComponent<NarrativePresenter>()??vn.gameObject.AddComponent<NarrativePresenter>();presenter.Configure(entries);EditorUtility.SetDirty(presenter);
                var locationMusic=vn.GetComponent<LocationMusic>()??vn.gameObject.AddComponent<LocationMusic>();locationMusic.Configure(entries[0].music);EditorUtility.SetDirty(locationMusic);
                Save(scene);
                foreach(var name in new[]{"Battle","BattleHunters"}){
                    scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                    var background=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Image>(true)).FirstOrDefault(i=>i.name=="BattleBackground");
                    if(!background)throw new Exception("BattleBackground missing in "+name);
                    background.sprite=name=="BattleHunters"?lab:night;background.color=Color.white;background.raycastTarget=false;
                    var audio=background.GetComponent<LocationMusic>()??background.gameObject.AddComponent<LocationMusic>();audio.Configure(Track("fight_theme"));EditorUtility.SetDirty(audio);Save(scene);
                }
                AssetDatabase.SaveAssets();Debug.Log("Stage 5B: narrative and both combat scenes configured. Test from MainMenu.");
            }catch(Exception e){Debug.LogException(e);}
            finally{if(!string.IsNullOrEmpty(previous)&&!SceneManager.GetActiveScene().isDirty)EditorSceneManager.OpenScene(previous);}
        }
        private static void Save(Scene scene){EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed: "+scene.name);}
        private static NarrativePresenter.Art Entry(string id,string title,Sprite sprite,string music)=>new NarrativePresenter.Art{id=id,title=title,sprite=sprite,music=Track(music)};
        private static AudioClip Track(string name){var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name+".mp3");if(!clip)Debug.LogWarning("Missing music: "+name);return clip;}
        private static Sprite SpriteAt(params string[] names)
        {
            foreach(var name in names){var path="Assets/Art/Backgrounds/"+name+".png";var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(!importer)continue;
                if(importer.textureType!=TextureImporterType.Sprite||importer.spriteImportMode!=SpriteImportMode.Single){importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();}
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path)??AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();if(sprite)return sprite;
            }
            Debug.LogWarning("Missing artwork: "+string.Join(", ",names));return null;
        }
    }
}
