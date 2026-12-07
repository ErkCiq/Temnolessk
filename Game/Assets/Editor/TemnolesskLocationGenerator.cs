using System;
using System.Linq;
using TMPro;
using Temnolessk.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Temnolessk.EditorTools
{
    public static class TemnolesskLocationGenerator
    {
        private const string Folder = "Assets/Scenes/";
        private const string FontPath = "Assets/UI/Fonts/MenuCyrillic.asset";
        private static readonly string[] Names = { "TownSquare", "Tavern", "Church", "Casino", "MayorHouse" };
        private static readonly string[] Titles = { "Городская площадь", "Таверна", "Церковь", "Казино", "Дом бургомистра" };
        private static readonly string[] Descriptions = {
            "Ты на городской площади Темнолесска. Куда отправишься?",
            "В таверне тепло. Здесь можно отдохнуть и поговорить с местными.",
            "Внутри церкви царит тишина. Слышны тихие шаги.",
            "Из казино доносятся голоса и звон монет.",
            "Перед тобой дом бургомистра. Дверь пока закрыта."
        };
        private static readonly Color Ink = Hex("101713"), Panel = Hex("19241D"), Gold = Hex("C6AD78"), Paper = Hex("E5DCC6"), Muted = Hex("A5AB9C");

        [MenuItem("Temnolessk/Generate Base Locations")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Folder + "MainMenu.unity"))
            { EditorUtility.DisplayDialog("Temnolessk", "MainMenu scene is required.", "OK"); return; }
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (!font) { EditorUtility.DisplayDialog("Temnolessk", "MenuCyrillic font is missing.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                for (int i = 0; i < Names.Length; i++)
                {
                    string path = Folder + Names[i] + ".unity";
                    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) continue;
                    CreateLocation(i, font, path);
                }
                var paths = new[] { Folder + "MainMenu.unity" }.Concat(Names.Select(n => Folder + n + ".unity")).ToArray();
                var others = EditorBuildSettings.scenes.Where(s => !paths.Contains(s.path))
                    .Select(s => s.path == Folder + "SampleScene.unity" ? new EditorBuildSettingsScene(s.path, false) : s);
                EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).Concat(others).ToArray();
                AssetDatabase.SaveAssets();
                EditorSceneManager.OpenScene(Folder + "MainMenu.unity");
                Debug.Log("Temnolessk: Base locations ready. Existing location scenes were not overwritten. Verify active Build Profile.");
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        private static void CreateLocation(int index, TMP_FontAsset font, string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(0, 0, -10);
            cam.GetComponent<Camera>().orthographic = true;
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            cam.GetComponent<Camera>().backgroundColor = Ink;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            scaler.matchWidthOrHeight = .5f;
            var root = canvas.GetComponent<RectTransform>();
            Block(root,"Background",0,0,1,1,Ink);
            Block(root,"Header",0,.88f,1,1,Panel);
            Label(root,"Location title",.045f,.89f,.72f,.98f,Titles[index],48,Gold,font,TextAlignmentOptions.Left);
            Button(root,"Menu","Меню","MainMenu",.81f,.905f,.965f,.97f,font);
            Block(root,"Artwork background",.035f,.43f,.965f,.86f,Hex("26342B"));
            var art = Rect(root,"Location artwork",.045f,.445f,.955f,.845f);
            var artImage = art.gameObject.AddComponent<Image>();
            artImage.color = new Color(1,1,1,0);
            artImage.raycastTarget = false;
            Label(root,"Artwork placeholder",.16f,.56f,.84f,.73f,Titles[index]+"\nМесто для фоновой иллюстрации",38,Muted,font,TextAlignmentOptions.Center);
            Block(root,"Gold separator",.035f,.412f,.965f,.415f,Gold);
            Block(root,"Narrative panel",.035f,.035f,.965f,.40f,Panel);
            Label(root,"Narrative heading",.055f,.345f,.94f,.385f,"ПОВЕСТВОВАНИЕ",22,Gold,font,TextAlignmentOptions.Left);
            Label(root,"Narrative text",.055f,.22f,.94f,.34f,Descriptions[index],35,Paper,font,TextAlignmentOptions.TopLeft);
            if(index==0)
            {
                for(int i=1;i<Names.Length;i++)
                {
                    float x=.055f+(i-1)*.225f;
                    Button(root,Names[i],Titles[i],Names[i],x,.085f,x+.215f,.18f,font);
                }
            }
            else Button(root,"Return","Вернуться на площадь","TownSquare",.055f,.085f,.45f,.18f,font);
            Label(root,"Prototype note",.055f,.042f,.94f,.075f,"Прототип / навигация",20,Muted,font,TextAlignmentOptions.Left);
            if (!EditorSceneManager.SaveScene(scene,path)) throw new InvalidOperationException("Could not save " + path);
        }

        private static void Button(RectTransform parent,string name,string text,string destination,float x0,float y0,float x1,float y1,TMP_FontAsset font)
        {
            var r=Rect(parent,name,x0,y0,x1,y1);
            var img=r.gameObject.AddComponent<Image>();
            var button=r.gameObject.AddComponent<Button>();
            button.targetGraphic=img;
            var colors=button.colors;
            colors.normalColor=Hex("4A412C"); colors.highlightedColor=Hex("685738"); colors.pressedColor=Hex("38301F"); colors.selectedColor=Hex("51472F");
            button.colors=colors;
            var nav=r.gameObject.AddComponent<SceneNavigation>();
            nav.SetDestination(destination);
            UnityEventTools.AddPersistentListener(button.onClick,nav.Navigate);
            Label(r,"Label",.04f,.05f,.96f,.95f,text,30,Paper,font,TextAlignmentOptions.Center);
        }
        private static RectTransform Rect(RectTransform parent,string name,float x0,float y0,float x1,float y1)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false); r.anchorMin=new Vector2(x0,y0); r.anchorMax=new Vector2(x1,y1); r.offsetMin=r.offsetMax=Vector2.zero; return r;
        }
        private static void Block(RectTransform parent,string name,float x0,float y0,float x1,float y1,Color color)
        { var img=Rect(parent,name,x0,y0,x1,y1).gameObject.AddComponent<Image>(); img.color=color; img.raycastTarget=false; }
        private static void Label(RectTransform parent,string name,float x0,float y0,float x1,float y1,string text,float size,Color color,TMP_FontAsset font,TextAlignmentOptions alignment)
        {
            var t=Rect(parent,name,x0,y0,x1,y1).gameObject.AddComponent<TextMeshProUGUI>();
            t.font=font; t.text=text; t.color=color; t.alignment=alignment; t.fontSize=size; t.enableAutoSizing=true; t.fontSizeMin=size*.55f; t.fontSizeMax=size; t.raycastTarget=false;
        }
        private static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out Color color); return color; }
    }
}
