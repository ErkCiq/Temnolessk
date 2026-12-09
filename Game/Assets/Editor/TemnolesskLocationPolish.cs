using System;
using System.IO;
using System.Linq;
using TMPro;
using Temnolessk.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Temnolessk.EditorTools
{
    public static class TemnolesskLocationPolish
    {
        private const string Local = "Assets/UI/ThirdParty/GothicNoir";
        private static readonly string[] Names = {"TownSquare","Tavern","Church","Casino","MayorHouse"};
        private static readonly Color Gold = new Color(.80f,.66f,.43f,1), Paper = new Color(.96f,.89f,.76f,1);
        [MenuItem("Temnolessk/UI/Apply Stage 4B - All Locations")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Stage 4", "Restyle and save the five existing location scenes. Dialogue data and button events will be preserved. MainMenu is unchanged. Back up local edits first.", "Apply", "Cancel")) return;
            var previous = SceneManager.GetActiveScene().path;
            try
            {
                var fonts = TemnolesskFontSetup.GetFonts();
                CopyLocalSkins();
                int count = 0;
                foreach (string name in Names)
                {
                    var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
                    var vn = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<VNDialogue>(true)).FirstOrDefault();
                    if (!vn || !vn.gameObject.activeInHierarchy) throw new InvalidOperationException("Active VN Interface missing in " + name);
                    var root = (RectTransform)vn.transform;
                    var existingHud = root.Find("Stage 4 HUD");
                    if (existingHud)
                    {
                        AssignArtwork(root, name);
                        AssignMusic(root, name);
                        var oldPanel = existingHud.Find("Dialogue panel").GetComponent<Image>();
                        var oldPlate = existingHud.Find("Nameplate").GetComponent<Image>();
                        var oldGroup = existingHud.GetComponent<CanvasGroup>() ?? existingHud.gameObject.AddComponent<CanvasGroup>();
                        var oldSkin = root.GetComponent<GothicLocationSkin>() ?? root.gameObject.AddComponent<GothicLocationSkin>();
                        oldSkin.Configure(existingHud.GetComponentsInChildren<Button>(true), oldPanel, oldPlate, oldGroup);
                        EditorUtility.SetDirty(oldSkin);
                        EditorSceneManager.MarkSceneDirty(scene);
                        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Save failed: " + name);
                        count++;
                        continue;
                    }
                    string[] required = {"BackgroundImage","Location","Speaker","Dialogue text","Nameplate","Next","Menu"};
                    foreach (var item in required) if (!root.Find(item)) throw new InvalidOperationException("Missing " + item + " in " + name);
                    var buttons = root.GetComponentsInChildren<Button>(false);
                    if (buttons.Length < 3) throw new InvalidOperationException("Missing navigation in " + name);
                    Undo.RegisterFullObjectHierarchyUndo(root.gameObject,"Stage 4 HUD");
                    var bg = root.Find("BackgroundImage");
                    var image = bg.GetComponent<Image>();
                    AssignArtwork(root, name);
                    var mask = Rect(root,"Artwork viewport",0,0,1,1);
                    mask.SetAsFirstSibling(); mask.gameObject.AddComponent<RectMask2D>();
                    bg.SetParent(mask,false); Place(bg,0,0,1,1);
                    if (image.sprite != null)
                    {
                        var cover = bg.GetComponent<BackgroundCover>() ?? bg.gameObject.AddComponent<BackgroundCover>();
                        cover.SetSprite(image.sprite); cover.SetTint(Color.white);
                    }
                    else Debug.LogWarning("No background sprite assigned in " + name + "; existing fallback preserved.");
                    var children = Enumerable.Range(0,root.childCount).Select(i=>root.GetChild(i)).Where(t=>t!=mask && t.name!="CharacterLayer").ToArray();
                    var hud = Rect(root,"Stage 4 HUD",0,0,1,1);
                    foreach (var child in children) child.SetParent(hud,false);
                    var group = hud.gameObject.AddComponent<CanvasGroup>();
                    var panel = Rect(hud,"Dialogue panel",.025f,.105f,.975f,.385f).gameObject.AddComponent<Image>();
                    panel.color = new Color(.075f,.045f,.045f,.95f); panel.raycastTarget=false;
                    panel.transform.SetAsFirstSibling();
                    // The gradient must remain behind the dialogue panel.
                    var gradient = hud.Find("Dialogue gradient"); if(gradient) gradient.SetAsFirstSibling();
                    var plate = hud.Find("Nameplate").GetComponent<Image>();
                    plate.color = new Color(.22f,.085f,.10f,.98f); plate.raycastTarget=false;
                    Place(plate.transform,.045f,.345f,.32f,.415f);
                    foreach (string old in new[]{"Nameplate accent","Gold rule","Bottom shade"}) { var t=hud.Find(old); if(t) t.gameObject.SetActive(false); }
                    Label(hud.Find("Location"),fonts.Bold,46,Gold,TextAlignmentOptions.Left,.04f,.895f,.76f,.975f);
                    Label(hud.Find("Speaker"),fonts.SemiBold,33,Gold,TextAlignmentOptions.Center,.06f,.352f,.305f,.407f);
                    Label(hud.Find("Dialogue text"),fonts.Body,39,Paper,TextAlignmentOptions.TopLeft,.065f,.18f,.935f,.335f);
                    var menu = hud.Find("Menu"); Place(menu,.83f,.90f,.97f,.97f);
                    var next = hud.Find("Next"); Place(next,.75f,.118f,.945f,.177f);
                    var nav = buttons.Where(b=>b.transform!=menu && b.transform!=next).ToArray();
                    for(int i=0;i<nav.Length;i++)
                    {
                        float width = nav.Length==1 ? .36f : .91f/nav.Length;
                        float x = nav.Length==1 ? .32f : .045f+i*width;
                        Place(nav[i].transform,x,.021f,x+width-.012f,.092f);
                    }
                    foreach (var b in buttons)
                    {
                        if(b.image) { b.image.sprite=null; b.image.overrideSprite=null; b.image.type=Image.Type.Simple; b.image.color=new Color(.28f,.10f,.13f,1); }
                        foreach (string edge in new[]{"Border top","Border bottom","Border"}) { var t=b.transform.Find(edge); if(t) t.gameObject.SetActive(false); }
                        var label=b.GetComponentInChildren<TMP_Text>(true);
                        if(label) Label(label.transform,fonts.SemiBold,32,Paper,TextAlignmentOptions.Center,.07f,.08f,.93f,.92f);
                    }
                    AssignMusic(root, name);
                    var skin = root.GetComponent<GothicLocationSkin>() ?? root.gameObject.AddComponent<GothicLocationSkin>(); skin.Configure(buttons,panel,plate,group);
                    var scaler = root.GetComponentInParent<CanvasScaler>();
                    if(scaler) { scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f; }
                    EditorUtility.SetDirty(skin);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Save failed: " + name);
                    count++;
                }
                AssetDatabase.SaveAssets();
                Debug.Log("Stage 4: saved " + count + " location scenes. Test from MainMenu in Play Mode.");
            }
            catch(Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Stage 4", "Stopped: " + ex.Message + "\nEarlier scenes may already be saved. Check Git diff.", "OK"); }
            finally { if(!string.IsNullOrEmpty(previous) && !SceneManager.GetActiveScene().isDirty) EditorSceneManager.OpenScene(previous); }
        }
        private static void AssignArtwork(RectTransform root, string sceneName)
        {
            string file;
            switch(sceneName)
            {
                case "TownSquare": file="town_square"; break;
                case "Tavern": file="tavern_inside"; break;
                case "Church": file="church_inside"; break;
                case "Casino": file="casino_inside"; break;
                default: file="burgomistr_house_outside"; break;
            }
            var bg = root.Find("Artwork viewport/BackgroundImage") ?? root.Find("BackgroundImage");
            if (!bg) throw new InvalidOperationException("Missing BackgroundImage in " + sceneName);
            string path="Assets/Art/Backgrounds/"+file+".png";
            if (sceneName=="Casino" && !File.Exists(path))
            {
                path="Assets/Art/Backgrounds/tavern_inside.png";
                Debug.LogWarning("Casino uses temporary tavern artwork. Replace with casino_inside.png and rerun Stage 4B.");
            }
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer==null) { Debug.LogWarning("Missing artwork: "+path); return; }
            if(importer.textureType!=TextureImporterType.Sprite || importer.spriteImportMode!=SpriteImportMode.Single)
            {
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if(!sprite) { Debug.LogWarning("Cannot import sprite: "+path); return; }
            var image=bg.GetComponent<Image>();
            image.sprite=sprite; image.color=Color.white; image.raycastTarget=false;
            var cover=bg.GetComponent<BackgroundCover>() ?? bg.gameObject.AddComponent<BackgroundCover>();
            cover.SetSprite(sprite); cover.SetTint(Color.white);
            EditorUtility.SetDirty(cover);
        }
        private static void AssignMusic(RectTransform root,string sceneName)
        {
            string[] tracks={"streets","tavern","church","casino","burgomistr_house"};
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+tracks[Array.IndexOf(Names,sceneName)]+".mp3");
            if(!clip) { Debug.LogWarning("Missing music for "+sceneName); return; }
            var music=root.GetComponent<LocationMusic>() ?? root.gameObject.AddComponent<LocationMusic>();
            music.Configure(clip);
            EditorUtility.SetDirty(music);
        }
        private static void CopyLocalSkins()
        {
            if (!AssetDatabase.IsValidFolder(Local)) { Debug.LogWarning("Gothic Noir unavailable: using built-in colors."); return; }
            string dest = Local + "/Resources/TemnolesskGothic";
            Directory.CreateDirectory(dest); AssetDatabase.Refresh();
            foreach(var name in new[]{"dialog_box","name_plate","choice_hover","button_hover"})
            {
                string src=Local+"/"+name+".png", target=dest+"/"+name+".png";
                if (AssetDatabase.LoadAssetAtPath<Sprite>(src) && !File.Exists(target) && !AssetDatabase.CopyAsset(src,target)) Debug.LogWarning("Local copy failed: "+name);
            }
        }
        private static RectTransform Rect(RectTransform parent,string name,float x0,float y0,float x1,float y1)
        { var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false); Place(r,x0,y0,x1,y1); return r; }
        private static void Place(Transform t,float x0,float y0,float x1,float y1)
        { var r=(RectTransform)t; r.anchorMin=new Vector2(x0,y0); r.anchorMax=new Vector2(x1,y1); r.offsetMin=r.offsetMax=Vector2.zero; }
        private static void Label(Transform t,TMP_FontAsset font,float size,Color color,TextAlignmentOptions align,float x0,float y0,float x1,float y1)
        {
            Place(t,x0,y0,x1,y1); var label=t.GetComponent<TMP_Text>();
            TemnolesskFontSetup.Assign(label,font); label.color=color; label.alignment=align;
            label.enableAutoSizing=true; label.fontSize=size; label.fontSizeMin=size*.65f; label.fontSizeMax=size; label.raycastTarget=false;
        }
    }
}
