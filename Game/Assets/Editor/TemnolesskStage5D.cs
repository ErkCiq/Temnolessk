using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Temnolessk.UI;
namespace Temnolessk.EditorTools {
 public static class TemnolesskStage5D {
  [MenuItem("Temnolessk/Gameplay/Apply Stage 5D Background Fix")]
  public static void Apply(){if(EditorApplication.isPlayingOrWillChangePlaymode||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;string old=SceneManager.GetActiveScene().path;
   try{const string path="Assets/Art/Backgrounds/alchemist_outside.png";var ti=AssetImporter.GetAtPath(path) as TextureImporter;if(!ti)throw new Exception("Missing "+path);if(ti.textureType!=TextureImporterType.Sprite||ti.spriteImportMode!=SpriteImportMode.Single){ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;ti.SaveAndReimport();}var sprite=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    var s=EditorSceneManager.OpenScene("Assets/Scenes/TownSquare.unity");var presenter=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NarrativePresenter>(true)).Single();var so=new SerializedObject(presenter);var arr=so.FindProperty("artwork");bool found=false;for(int i=0;i<arr.arraySize;i++){var e=arr.GetArrayElementAtIndex(i);if(e.FindPropertyRelative("id").stringValue=="alchemist_house"){e.FindPropertyRelative("sprite").objectReferenceValue=sprite;found=true;}}if(!found)throw new Exception("Missing alchemist_house mapping");so.ApplyModifiedProperties();Save(s);
    s=EditorSceneManager.OpenScene("Assets/Scenes/BattleHunters.unity");var im=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Image>(true)).Single(i=>i.name=="BattleBackground");im.sprite=sprite;im.overrideSprite=null;im.color=Color.white;Save(s);AssetDatabase.SaveAssets();Debug.Log("Stage 5D: alchemist and hunters backgrounds configured.");
   }catch(Exception e){Debug.LogException(e);}finally{if(!string.IsNullOrEmpty(old)&&!SceneManager.GetActiveScene().isDirty)EditorSceneManager.OpenScene(old);}}
  static void Save(Scene s){EditorSceneManager.MarkSceneDirty(s);if(!EditorSceneManager.SaveScene(s))throw new Exception("Could not save "+s.name);}
 }
}
