using System;
using System.IO;
using System.Linq;
using TMPro;
using Temnolessk.UI;
using Temnolessk.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Temnolessk.EditorTools
{
    public static class TemnolesskVNUpgrade
    {
        private const string RootName="VN Interface";
        private const string FontPath="Assets/UI/Fonts/MenuCyrillic.asset";
        private const string GradientPath="Assets/UI/VN/DialogueGradient.png";
        private static readonly string[] Names={"TownSquare","Tavern","Church","Casino","MayorHouse"};
        private static readonly string[] Titles={"Городская площадь","Таверна","Церковь","Казино","Дом бургомистра"};
        private static readonly string[] First={"Ты стоишь на площади Темнолесска. Сырой туман скрывает дальние улицы.","В таверне тепло. За столами слышны приглушённые разговоры.","Под сводами церкви царит тишина.","Из зала доносятся голоса и звон монет.","Перед тобой дом бургомистра. Дверь пока закрыта."};
        private static readonly string[] Second={"Куда отправишься?","Добро пожаловать, путник. Осмотрись, если угодно.","Сохраняй тишину, путник.","Сегодня удача может улыбнуться каждому.","Ты решаешь вернуться на площадь."};
        private static readonly string[] Speakers={"Рассказчик","Трактирщик","Служитель","Посетитель","Рассказчик"};
        private static readonly Color Gold=Hex("C6AD78"), Paper=Hex("F2E8D4"), Muted=Hex("B5B1A1"), Ink=Hex("101713");

        [MenuItem("Temnolessk/Upgrade Locations to VN")]
        public static void Upgrade()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if(!font) { Debug.LogError("VN: MenuCyrillic font missing."); return; }
            if(Names.Any(n=>!AssetDatabase.LoadAssetAtPath<SceneAsset>(PathFor(n)))) { Debug.LogError("VN: generate base locations first."); return; }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=SceneManager.GetActiveScene().path;
            try {
                var gradient=GetGradient();
                for(int i=0;i<Names.Length;i++) {
                    var scene=EditorSceneManager.OpenScene(PathFor(Names[i]));
                    var canvas=scene.GetRootGameObjects().Select(g=>g.GetComponent<Canvas>()).FirstOrDefault(c=>c!=null);
                    if(!canvas) throw new InvalidOperationException("Canvas missing in "+Names[i]);
                    var root=(RectTransform)canvas.transform;
                    if(root.Find(RootName)) continue;
                    var old=Enumerable.Range(0,root.childCount).Select(j=>root.GetChild(j).gameObject).ToArray();
                    Build(root,i,font,gradient);
                    foreach(var child in old) child.SetActive(false);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Save failed: "+Names[i]);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("VN: upgraded five locations. Existing UI kept disabled. MainMenu unchanged.");
            } catch(Exception e) { Debug.LogException(e); }
            finally { if(!string.IsNullOrEmpty(previous) && !SceneManager.GetActiveScene().isDirty) EditorSceneManager.OpenScene(previous); }
        }
        private static string PathFor(string n)=>"Assets/Scenes/"+n+".unity";
        private static void Build(RectTransform canvas,int i,TMP_FontAsset font,Texture2D gradient)
        {
            var root=Rect(canvas,RootName,0,0,1,1);
            var bg=Rect(root,"BackgroundImage",0,0,1,1).gameObject.AddComponent<Image>();
            bg.color=Hex(new[]{"26362D","352820","283138","393027","30302A"}[i]); bg.raycastTarget=false;
            // Assign a Sprite in the Inspector later. EnvelopeParent fills the screen without distortion.
            var fit=bg.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio=16f/9f;
            Rect(root,"CharacterLayer",0,0,1,1);
            var top=Rect(root,"Top shade",0,.865f,1,1).gameObject.AddComponent<RawImage>(); top.texture=gradient; top.uvRect=new Rect(0,1,1,-1); top.raycastTarget=false;
            Text(root,"Location",.035f,.90f,.65f,.975f,Titles[i],42,Gold,font,TextAlignmentOptions.Left);
            Nav(root,"Menu","Меню","MainMenu",.84f,.907f,.965f,.965f,font);
            var shade=Rect(root,"Dialogue gradient",0,0,1,.47f).gameObject.AddComponent<RawImage>(); shade.texture=gradient; shade.raycastTarget=false;
            Block(root,"Bottom shade",0,0,1,.09f,new Color(0,0,0,.75f));
            Block(root,"Gold rule",.035f,.326f,.965f,.328f,Gold);
            Block(root,"Nameplate",.035f,.33f,.32f,.39f,new Color(.06f,.08f,.07f,.93f));
            Block(root,"Nameplate accent",.035f,.33f,.037f,.39f,Gold);
            var speaker=Text(root,"Speaker",.05f,.334f,.31f,.386f,Speakers[i],30,Gold,font,TextAlignmentOptions.Left);
            speaker.text="Рассказчик";
            var body=Text(root,"Dialogue text",.05f,.17f,.945f,.31f,First[i],36,Paper,font,TextAlignmentOptions.TopLeft);
            var next=MakeButton(root,"Next","Далее >",.79f,.095f,.965f,.16f,font,out var nextText);
            var controller=root.gameObject.AddComponent<VNDialogue>();
            controller.Configure(speaker,body,nextText,next,new[]{new VNDialogue.Line{speaker="Рассказчик",text=First[i]},new VNDialogue.Line{speaker=Speakers[i],text=Second[i]}});
            UnityEventTools.AddPersistentListener(next.onClick,controller.Advance);
            if(i==0) for(int j=1;j<Names.Length;j++) { float x=.035f+(j-1)*.235f; Nav(root,Names[j],Titles[j],Names[j],x,.021f,x+.225f,.09f,font); }
            else Nav(root,"Return","Вернуться на площадь","TownSquare",.035f,.021f,.39f,.09f,font);
            // Placeholder is deliberately absent; the tinted background remains until the art is assigned.
        }
        private static Button MakeButton(RectTransform parent,string name,string label,float x0,float y0,float x1,float y1,TMP_FontAsset font,out TMP_Text text)
        {
            var r=Rect(parent,name,x0,y0,x1,y1); var image=r.gameObject.AddComponent<Image>(); image.color=Color.white;
            var b=r.gameObject.AddComponent<Button>(); b.targetGraphic=image;
            var c=b.colors; c.normalColor=new Color(.14f,.15f,.12f,.93f); c.highlightedColor=Hex("665537"); c.pressedColor=Hex("38301F"); c.selectedColor=Hex("51472F"); c.disabledColor=new Color(.14f,.15f,.12f,.55f); b.colors=c;
            Block(r,"Border top",0,.975f,1,1,Gold); Block(r,"Border bottom",0,0,1,.025f,Gold);
            text=Text(r,"Label",.04f,.04f,.96f,.96f,label,29,Paper,font,TextAlignmentOptions.Center); return b;
        }
        private static void Nav(RectTransform p,string name,string label,string dest,float x0,float y0,float x1,float y1,TMP_FontAsset font)
        { var b=MakeButton(p,name,label,x0,y0,x1,y1,font,out _); var nav=b.gameObject.AddComponent<SceneNavigation>(); nav.SetDestination(dest); UnityEventTools.AddPersistentListener(b.onClick,nav.Navigate); }
        private static RectTransform Rect(RectTransform p,string n,float x0,float y0,float x1,float y1)
        { var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p,false); r.anchorMin=new Vector2(x0,y0); r.anchorMax=new Vector2(x1,y1); r.offsetMin=r.offsetMax=Vector2.zero; return r; }
        private static void Block(RectTransform p,string n,float x0,float y0,float x1,float y1,Color c)
        { var a=Rect(p,n,x0,y0,x1,y1).gameObject.AddComponent<Image>(); a.color=c; a.raycastTarget=false; }
        private static TMP_Text Text(RectTransform p,string n,float x0,float y0,float x1,float y1,string value,float size,Color color,TMP_FontAsset font,TextAlignmentOptions align)
        { var t=Rect(p,n,x0,y0,x1,y1).gameObject.AddComponent<TextMeshProUGUI>(); t.font=font; t.text=value; t.fontSize=size; t.enableAutoSizing=true; t.fontSizeMin=size*.65f; t.fontSizeMax=size; t.color=color; t.alignment=align; t.raycastTarget=false; return t; }
        private static Color Hex(string v) { ColorUtility.TryParseHtmlString("#"+v,out var c); return c; }
        private static Texture2D GetGradient()
        {
            var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(GradientPath); if(existing) return existing;
            Directory.CreateDirectory("Assets/UI/VN");
            var tex=new Texture2D(2,256,TextureFormat.RGBA32,false);
            for(int y=0;y<256;y++) for(int x=0;x<2;x++) tex.SetPixel(x,y,new Color(0,0,0,.94f*Mathf.Pow(1-y/255f,.65f)));
            tex.Apply(); File.WriteAllBytes(GradientPath,tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(GradientPath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(GradientPath); importer.wrapMode=TextureWrapMode.Clamp; importer.mipmapEnabled=false; importer.textureCompression=TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(GradientPath);
        }
    }
}
