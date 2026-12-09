using System;
using System.IO;
using System.Linq;
using TMPro;
using Temnolessk.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.EditorTools
{
    public static class TemnolesskMenuPolish
    {
        const string Local = "Assets/UI/ThirdParty/GothicNoir";
        const string ScenePath = "Assets/Scenes/MainMenu.unity";
        [MenuItem("Temnolessk/UI/Apply Visual Polish Stage 3")]
        static void ApplyStage3() => Apply();
        [MenuItem("Temnolessk/UI/Polish Main Menu")]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = AssetDatabase.GetAssetPath(Selection.activeObject);
            var selected = PublicSprite(path);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var controller = UnityEngine.Object.FindFirstObjectByType<TemnolesskMainMenu>();
            if (controller == null) { Debug.LogError("Main menu controller not found."); return; }
            var root = controller.transform as RectTransform;
            if (root == null) return;
            string[] names = {"NewGame", "Continue", "Settings", "Quit"};
            var buttons = new Button[4];
            for (int i=0;i<4;i++)
            {
                var t = root.Find(names[i]);
                if (t == null || !t.TryGetComponent(out buttons[i])) { Debug.LogError("Missing button: " + names[i]); return; }
            }
            var title = root.Find("Title");
            if (title == null || title.GetComponent<TMP_Text>() == null) { Debug.LogError("Missing title."); return; }
            if (selected == null)
            {
                var current = root.Find("Polish Background/Picture");
                var currentImage = current != null ? current.GetComponent<Image>() : null;
                if (currentImage != null && currentImage.sprite != null)
                    selected = PublicSprite(AssetDatabase.GetAssetPath(currentImage.sprite));
            }
            if (selected == null)
            {
                var paths = AssetDatabase.FindAssets("t:Texture2D", new[] {"Assets/Art/Backgrounds"}).Select(AssetDatabase.GUIDToAssetPath);
                var candidates = paths.Where(p => string.Equals(Path.GetFileNameWithoutExtension(p), "main_menu", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (candidates.Length == 1) selected = PublicSprite(candidates[0]);
            }
            if (selected == null)
            {
                EditorUtility.DisplayDialog("Main menu", "Select a public background sprite in Assets/Art before running this tool. No scene changes were made.", "OK"); return;
            }
            if (!EditorUtility.DisplayDialog("Main menu", "Apply Stage 3 typography, layout, intro and music to MainMenu? Existing button events are preserved. Save manually after inspection.", "Apply", "Cancel")) return;
            TemnolesskFontSetup.Fonts fonts;
            try { fonts = TemnolesskFontSetup.GetFonts(); }
            catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Stage 3 fonts", ex.Message, "OK"); return; }
            // Copy via AssetDatabase so sprite import settings are preserved. Entire destination is ignored by Git.
            string dest = Local + "/Resources/TemnolesskGothic";
            if (AssetDatabase.IsValidFolder(Local)) { Directory.CreateDirectory(dest); AssetDatabase.Refresh(); }
            foreach (string name in new[] {"button_hover"})
            {
                string src = Local + "/" + name + ".png", target = dest + "/" + name + ".png";
                if (AssetDatabase.LoadAssetAtPath<Sprite>(src) != null && !File.Exists(target))
                    if (!AssetDatabase.CopyAsset(src,target)) Debug.LogWarning("Could not copy local sprite: " + name);
            }
            Undo.RegisterFullObjectHierarchyUndo(root.gameObject,"Polish Main Menu");
            foreach (string name in new[]{"Right field","Right inner field","Left panel","Vertical divider","Outer frame","Artwork frame","Artwork placeholder","Artwork note","Artwork rule","Title rule","Genre","Subtitle"})
            { var t=root.Find(name); if(t!=null) t.gameObject.SetActive(false); }
            var bg = root.Find("Background");
            if (bg != null) bg.gameObject.SetActive(false);
            var old = root.Find("Polish Background");
            if(old!=null) Undo.DestroyObjectImmediate(old.gameObject);
            var background = NewRect(root,"Polish Background",0,0,1,1);
            background.SetAsFirstSibling();
            var mask=Undo.AddComponent<RectMask2D>(background.gameObject);
            var picture = NewRect(background,"Picture",0,0,1,1);
            var image=Undo.AddComponent<Image>(picture.gameObject);
            image.sprite=selected;
            var cover=Undo.AddComponent<BackgroundCover>(picture.gameObject);
            cover.SetSprite(selected); cover.SetTint(Color.white);
            var shade=NewRect(background,"Shade",0,0,1,1).gameObject.AddComponent<Image>();
            shade.color=new Color(.04f,.02f,.015f,.40f); shade.raycastTarget=false;
            Place(title,.10f,.70f,.90f,.90f); Style(title,112,new Color(.94f,.82f,.66f),true);
            TemnolesskFontSetup.Assign(title.GetComponent<TMP_Text>(), fonts.Bold);
            for(int i=0;i<4;i++)
            {
                float y=.54f-i*.108f;
                Place(buttons[i].transform,.34f,y,.66f,y+.088f);
                if (buttons[i].image != null) buttons[i].image.color = new Color(.26f,.105f,.12f,1f);
                var border=buttons[i].transform.Find("Border"); if(border!=null) border.gameObject.SetActive(false);
                var label=buttons[i].transform.Find("Label"); if(label!=null) { Style(label,42,buttons[i].interactable?new Color(.98f,.90f,.77f):new Color(.67f,.60f,.55f),false); TemnolesskFontSetup.Assign(label.GetComponent<TMP_Text>(), fonts.SemiBold); }
            }
            PlaceLabel(root,"Status",.2f,.075f,.8f,.15f,22);
            PlaceLabel(root,"Version",.025f,.025f,.25f,.065f,19,false);
            foreach (string name in new[]{"Status","Version"}) { var label = root.Find(name); if (label != null) TemnolesskFontSetup.Assign(label.GetComponent<TMP_Text>(), fonts.Body); }
            var group=root.GetComponent<CanvasGroup>(); if(group==null) group=Undo.AddComponent<CanvasGroup>(root.gameObject);
            var skin=root.GetComponent<GothicMenuSkin>(); if(skin==null) skin=Undo.AddComponent<GothicMenuSkin>(root.gameObject);
            skin.Configure(buttons,group);
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/main_theme.mp3");
            if(clip!=null)
            {
                var audio=root.GetComponent<AudioSource>(); if(audio==null) audio=Undo.AddComponent<AudioSource>(root.gameObject);
                audio.clip=clip; audio.loop=true; audio.playOnAwake=true; audio.spatialBlend=0; audio.volume=.35f;
            }
            EditorUtility.SetDirty(skin);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Stage 3 applied. Inspect, save (Ctrl+S), then test Play Mode. Local Gothic sprites appear in Play Mode only.");
        }
        static Sprite PublicSprite(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/Art/", StringComparison.Ordinal)) return null;
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }
        static RectTransform NewRect(RectTransform parent,string name,float x0,float y0,float x1,float y1)
        {
            var go=new GameObject(name,typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go,"Menu polish");
            var r=(RectTransform)go.transform; r.SetParent(parent,false); Place(r,x0,y0,x1,y1); return r;
        }
        static void Place(Transform t,float x0,float y0,float x1,float y1)
        {
            var r=(RectTransform)t; r.anchorMin=new Vector2(x0,y0); r.anchorMax=new Vector2(x1,y1); r.offsetMin=r.offsetMax=Vector2.zero;
        }
        static void Style(Transform t,float size,Color color,bool title)
        {
            var label=t.GetComponent<TMP_Text>(); if(label==null)return;
            label.alignment=TextAlignmentOptions.Center; label.fontSize=size; label.enableAutoSizing=true;
            label.fontSizeMin=size*.55f; label.fontSizeMax=size; label.color=color;
            if(title) {label.fontStyle=FontStyles.Normal; label.characterSpacing=3;}
        }
        static void PlaceLabel(RectTransform root,string name,float x0,float y0,float x1,float y1,float size,bool centered=true)
        {
            var t=root.Find(name); if(t==null)return; Place(t,x0,y0,x1,y1);
            var l=t.GetComponent<TMP_Text>(); if(l==null)return;
            l.fontSize=size; l.fontSizeMin=size*.55f; l.fontSizeMax=size;
            if(centered) l.alignment=TextAlignmentOptions.Center;
        }
    }
}
