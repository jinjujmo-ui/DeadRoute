using UnityEngine;
using UnityEngine.UI;

namespace DeadRoute
{
    // A small flat-shaded avatar for dialogue entries without a supplied sprite.
    public class PortraitGraphic : MaskableGraphic
    {
        DayManager.Emotion mood;
        bool mechanic;
        float scale;
        static readonly Color Ink = new Color32(30,35,51,255);
        static readonly Color Skin = new Color32(255,200,150,255);
        static readonly Color Yellow = new Color32(255,183,52,255);

        public void Set(bool wrench,DayManager.Emotion emotion)
        {
            mechanic=wrench;
            mood=emotion;
            SetVerticesDirty();
        }

        void Shape(VertexHelper vh,Color color,params Vector2[] points)
        {
            int start=vh.currentVertCount;
            foreach(var p in points) vh.AddVert(p*scale,color,Vector2.zero);
            for(int i=2;i<points.Length;i++) vh.AddTriangle(start,start+i-1,start+i);
        }

        void Bar(VertexHelper vh,Color color,float x,float y,float w,float h,float slope=0)
        {
            Shape(vh,color,new Vector2(x-w,y+h-slope),new Vector2(x+w,y+h+slope),
                new Vector2(x+w,y-h+slope),new Vector2(x-w,y-h-slope));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            scale=Mathf.Min(r.width,r.height)/104;
            Shape(vh,Ink,new Vector2(-43,-50),new Vector2(-32,-34),new Vector2(0,-24),new Vector2(32,-34),new Vector2(43,-50));
            Bar(vh,Skin,0,-32,9,6);
            Bar(vh,Ink,0,6,32,26);
            if(mechanic) Bar(vh,Ink,0,-15,32,17);
            Bar(vh,Skin,0,-6,32,6);
            Shape(vh,Skin,new Vector2(-26,20),new Vector2(26,20),new Vector2(24,-18),new Vector2(11,-29),new Vector2(-11,-29),new Vector2(-24,-18));
            if(mechanic)
            {
                Shape(vh,Yellow,new Vector2(-32,17),new Vector2(-25,36),new Vector2(-12,43),new Vector2(13,43),new Vector2(26,36),new Vector2(32,17));
                Bar(vh,Yellow,0,16,36,3);
                Bar(vh,Ink,0,29,9,7);
                Bar(vh,Color.white,0,29,5,2);
            }
            else
            {
                Shape(vh,Ink,new Vector2(-33,19),new Vector2(-22,39),new Vector2(13,42),new Vector2(33,25),new Vector2(26,17),new Vector2(-21,8));
                Bar(vh,Ink,-14,14,6,6,5);
            }
            bool amazed=mood==DayManager.Emotion.Surprised;
            bool tired=mood==DayManager.Emotion.Tired;
            bool happy=mood==DayManager.Emotion.Happy;
            for(int side=-1;side<=1;side+=2)
            {
                float slant=mood==DayManager.Emotion.Serious ? 3 : mood==DayManager.Emotion.Worried ? -3 : 0;
                float lift=mood==DayManager.Emotion.Confused && side==1 ? 5 : 0;
                Bar(vh,Ink,side*12,(amazed?10:6)+lift,6,1.4f,slant*side);
                if(amazed) Bar(vh,Color.white,side*12,-2,7,7);
                Bar(vh,Ink,side*12,-2,happy||tired?5:2.6f,happy||tired?1.4f:4,happy?-2*side:0);
                if(tired) Bar(vh,new Color(.8f,.44f,.35f),side*12,-7,5,1);
            }
            if(happy) Shape(vh,Ink,new Vector2(-10,-13),new Vector2(10,-13),new Vector2(4,-21),new Vector2(-4,-21));
            else Bar(vh,Ink,0,-16,amazed?5:7,amazed?6:1.5f,mood==DayManager.Emotion.Confused?2:0);
        }
    }
}
