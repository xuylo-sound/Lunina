using Lunina.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Lunina.Missions
{
    // Keep the original resolution of the illustrations over both low-resolution worlds.
    internal static class FinalArt
    {
        public static Sprite Load(string name) => Resources.Load<Sprite>("FinalArt/"+name);

        public static Image Layer(Transform parent,string name)
        {
            Image image=UiFactory.CreateImage(name,parent,Color.white,Vector2.zero,Vector2.one);
            image.sprite=Load(name);
            image.raycastTarget=false;
            image.enabled=false;
            return image;
        }

        // Top-left origin, positions and heights in the logical pixels of the arena.
        public static void Place(Image image,int width,int height,Vector2 center,float size)
        {
            var rt=image.rectTransform;
            var bounds=((RectTransform)rt.parent).rect;
            var art=image.sprite.rect;
            float h=size/height;
            float w=h*art.width/art.height*bounds.height/Mathf.Max(1,bounds.width);
            var anchor=new Vector2(center.x/width,1-center.y/height);
            var half=new Vector2(w,h)*.5f;
            rt.anchorMin=anchor-half;
            rt.anchorMax=anchor+half;
            image.enabled=true;
        }
    }
}
