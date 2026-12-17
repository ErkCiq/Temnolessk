using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    // One UI mesh per surface. No extra raycast targets, materials or runtime textures.
    [DisallowMultipleComponent]
    public sealed class CinematicSurface : BaseMeshEffect
    {
        public enum Kind { Sheet, Header, Dialogue, Plate }
        public static readonly Color Backdrop = new Color(.034f,.018f,.015f,.64f);
        public static readonly Color Gold = new Color(.92f,.745f,.46f);
        Kind kind;
        float opaquePart;

        public static CinematicSurface Paint(Image image, Kind style=Kind.Sheet)
        {
            image.overrideSprite=null;
            image.sprite=null;
            image.type=Image.Type.Simple;
            image.color=Color.white;
            var surface=image.GetComponent<CinematicSurface>();
            if(!surface) surface=image.gameObject.AddComponent<CinematicSurface>();
            surface.kind=style;
            image.SetVerticesDirty();
            return surface;
        }

        public void SetFade(float solid)
        {
            opaquePart=Mathf.Clamp01(solid);
            graphic.SetVerticesDirty();
        }

        static void Band(VertexHelper vh,Rect r,float bottom,float top,Color a,Color b)
        {
            int i=vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin,bottom,0),a,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin,top,0),b,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,top,0),b,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,bottom,0),a,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive()) return;
            Rect r=graphic.rectTransform.rect;
            vh.Clear();
            if(kind==Kind.Header || kind==Kind.Dialogue)
            {
                bool header=kind==Kind.Header;
                var ink=new Color(.054f,.034f,.029f,header ? .78f : DialoguePreferences.Opacity);
                float from=header ? r.yMax : r.yMin;
                float to=header ? r.yMin : r.yMax;
                float start=header ? from : Mathf.Lerp(from,to,opaquePart);
                Color edge=ink;
                edge.a*=.94f;
                if(!header) Band(vh,r,from,start,ink,edge);
                for(int i=0;i<24;i++)
                {
                    float t=i/24f, u=(i+1)/24f;
                    Color a=edge,b=edge;
                    a.a*=1-Mathf.SmoothStep(0,1,t);
                    b.a*=1-Mathf.SmoothStep(0,1,u);
                    float y=Mathf.Lerp(start,to,t), z=Mathf.Lerp(start,to,u);
                    if(header) Band(vh,r,z,y,b,a);
                    else Band(vh,r,y,z,a,b);
                }
                return;
            }
            bool plate=kind==Kind.Plate;
            var bronze=new Color(.69f,.49f,.265f,plate ? .72f : .89f);
            Band(vh,r,r.yMin,r.yMax,new Color(.055f,.036f,.031f,.98f),
                 new Color(.18f,.092f,.066f,plate ? .89f : .98f));
            float h=plate ? 1.3f : 2;
            Band(vh,r,r.yMin,r.yMin+h,bronze,bronze);
            Band(vh,r,r.yMax-h,r.yMax,bronze,bronze);
        }
    }
}
