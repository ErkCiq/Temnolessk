using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Temnolessk.Battle;
namespace Temnolessk.EditorTools
{
 public static class TemnolesskStage5C
 {
  [MenuItem("Temnolessk/Gameplay/Apply Stage 5C Combat Polish")]
  public static void Apply()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
   string previous=SceneManager.GetActiveScene().path;
   try {
    var body=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Generated/EBGaramond-Regular SDF.asset");
    var heading=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Generated/CormorantGaramond-SemiBold SDF.asset");
    if(!body||!heading)throw new Exception("Stage 3 fonts missing. Run Prepare Stage 3 Fonts first.");
    foreach(var name in new[]{"Battle","BattleHunters"}){
     var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
     var controller=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BattleController>(true)).Single();
     controller.ConfigureFonts(body,heading);EditorUtility.SetDirty(controller);
     EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed: "+name);
    }
    UnityEngine.Debug.Log("Stage 5C: both combat scenes configured. Test from MainMenu.");
   }catch(Exception e){UnityEngine.Debug.LogException(e);}
   finally{if(!string.IsNullOrEmpty(previous)&&!SceneManager.GetActiveScene().isDirty)EditorSceneManager.OpenScene(previous);}
  }
 }
}
