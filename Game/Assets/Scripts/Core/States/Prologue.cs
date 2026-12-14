using System.Collections;
using Lunina.Audio;
using Lunina.UI;
using Lunina.Vfx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lunina.Core.States
{
    internal static class Prologue
    {
        private static readonly string[] Places = {
            "01   /   ЛУНИНА     •     БАШНЯ БАНКА МИНУТ",
            "02   /   КВАРТИРА ЛУ     •     ТРИ НОЧИ НАЗАД",
            "03   /   КВАРТИРА ЛУ     •     СЕГОДНЯ"
        };

        // This runs over the black menu fade. The mission and its AI have not loaded yet.
        public static IEnumerator Play(GameManager manager)
        {
            var script = manager.GetNarrative("seq_prologue");
            if (script.Count == 0) yield break;
            var canvas = UiFactory.CreateCanvas("Prologue", manager.transform, ScreenFader.SortingOrder + 10);
            var view = canvas.transform;
            var dialogue = manager.Dialogue;
            try
            {
                var amber = new Color(1f,.72f,.42f);
                var header = UiFactory.CreateText("Place", view, 28, TextAnchor.MiddleLeft, amber,
                    new Vector2(.045f,.91f), new Vector2(.63f,.99f));
                var skip = UiFactory.CreateText("Skip", view, 24, TextAnchor.MiddleRight, Color.white,
                    new Vector2(.64f,.91f), new Vector2(.955f,.99f));
                skip.text = "Пропустить   [Пробел / A]";
                foreach (var t in new[] {header,skip})
                {
                    t.resizeTextMaxSize=t.fontSize;
                    t.resizeTextMinSize=15;
                    t.resizeTextForBestFit=true;
                    t.verticalOverflow=VerticalWrapMode.Truncate;
                }

                var frame = UiFactory.CreateRect("Frame", view, new Vector2(0,.224f),new Vector2(1,.9f));
                frame.gameObject.AddComponent<RectMask2D>();
                var art = UiFactory.CreateImage("City",frame,Color.white,Vector2.zero,Vector2.one);
                var fit = art.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = 2.5f;
                var lamp = UiFactory.CreateImage("Signal",art.transform,amber,Vector2.zero,Vector2.one);
                var fade = UiFactory.CreateImage("Cut",frame,Color.black,Vector2.zero,Vector2.one);
                var track = UiFactory.CreateImage("Track",view,new Color(.2f,.15f,.2f),
                    new Vector2(.045f,.218f),new Vector2(.955f,.221f));
                var fill = UiFactory.CreateImage("Progress",track.transform,amber,Vector2.zero,Vector2.up);
                dialogue.Clear();
                dialogue.PlaySequence(script);
                int last=-1, plate=-1;
                float age=0f, lineAge=0f;
                while (dialogue.SequenceIndex >= 0)
                {
                    if (Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                        Gamepad.current?.buttonSouth.wasPressedThisFrame == true) break;
                    int i=dialogue.SequenceIndex;
                    if (last!=i)
                    {
                        last=i;
                        lineAge=0;
                        if(i==0) manager.Audio.Play(Sfx.LevelTitle);
                        if(i==3) manager.Audio.PlayLineSignal(false);
                        if(i==4) manager.Audio.Play(Sfx.UiOpen);
                    }
                    int next=i<2?0:i<4?1:2;
                    if(plate!=next)
                    {
                        plate=next;
                        age=0;
                        header.text=Places[plate];
                        art.sprite=PixelArt.OpeningPlate(plate);
                        var p=plate==0?new Vector2(250,156):plate==1?new Vector2(305,51):new Vector2(220,51);
                        lamp.rectTransform.anchorMin=new Vector2((p.x-2)/400,(p.y-2)/160);
                        lamp.rectTransform.anchorMax=new Vector2((p.x+2)/400,(p.y+2)/160);
                    }
                    age+=Time.unscaledDeltaTime;
                    lineAge+=Time.unscaledDeltaTime;
                    float travel=Mathf.SmoothStep(0,1,age/(plate==2?15:10));
                    var focus=plate==0?new Vector2(.62f,.60f):plate==1?new Vector2(.66f,.32f):new Vector2(.49f,.36f);
                    art.rectTransform.pivot=focus;
                    float zoom=plate==1?1.18f-.16f*travel:1f+.15f*travel;
                    art.rectTransform.localScale=Vector3.one*zoom;
                    lamp.color=new Color(1f,.25f,.12f,.55f+.45f*Mathf.Cos(age*(plate==2?15:5)));
                    fade.color=new Color(0,0,0,1-Mathf.Clamp01(age/.45f));
                    fill.rectTransform.anchorMax=new Vector2((i+Mathf.Clamp01(lineAge/Mathf.Max(.1f,script[i].Duration)))/script.Count,1);
                    yield return null;
                }
            }
            finally
            {
                dialogue.Clear();
                Object.Destroy(canvas.gameObject);
            }
        }
    }
}
