using System.Collections;
using Lunina.Audio;
using Lunina.Missions;
using Lunina.UI;
using Lunina.Utils;
using Lunina.Vfx;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lunina.Core.States
{
    // One shot per dialogue line. The scene is already loaded, but the simulation stays frozen.
    internal static class StoryCamera
    {
        private readonly struct Shot
        {
            public readonly string Target;
            public readonly float Size;
            public readonly float Rise;

            public Shot(string target, float size, float rise = 0)
            {
                Target = target;
                Size = size;
                Rise = rise;
            }
        }

        private static Shot[] Shots(string sequence)
        {
            switch (sequence)
            {
                case "seq_alley": return new[] {
                    new Shot("Player", 3.8f), new Shot("Getaway Van", 4.5f) };
                case "seq_wake": return new[] {
                    new Shot("Player", 1.8f), new Shot("Player", 3f),
                    new Shot("Cell Bars", 3.4f), new Shot("The Keeper", 2.6f),
                    new Shot("key", 2.4f), new Shot("Stairwell", 3.3f) };
                case "seq_stairs": return new[] {
                    new Shot("Player", 6f, 4f), new Shot("Top Door", 5f, 1f) };
                case "seq_ascend": return new[] {
                    new Shot("Player", 4f, 2f), new Shot("Moon", 5f),
                    new Shot("Body Art", 9f), new Shot("Laser Eye", 2.8f), new Shot("Player", 3.8f) };
                case "seq_victory": return new[] {
                    new Shot("Body", 8f), new Shot("Player", 4f),
                    new Shot("Laser Eye", 5f), new Shot("Player", 3.8f),
                    new Shot("Body", 8f), new Shot("Moon", 6f) };
                default: return new[] {
                    new Shot("Summit", 7f, 4f), new Shot("Player", 3.8f, 1f), new Shot("Moon", 4f) };
            }
        }

        private static Image Art(Transform parent,string name,Sprite sprite,float x,float y,float w,float h,Color color)
        {
            var image=UiFactory.CreateImage(name,parent,color,new Vector2(x,y),new Vector2(x+w,y+h));
            image.sprite=sprite;
            return image;
        }

        private static RectTransform Insert(Transform canvas,string name)
        {
            var frame=Art(canvas,name,null,0,.22f,1,.67f,new Color32(14,12,26,255));
            frame.gameObject.AddComponent<RectMask2D>();
            var stage=UiFactory.CreateRect("Stage",frame.transform,Vector2.zero,Vector2.one);
            var fit=stage.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=2.5f;
            return stage;
        }

        private static System.Action<float> Handoff(RectTransform stage)
        {
            Art(stage,"Skyline",PixelArt.OpeningPlate(0),0,0,1,1,new Color(.37f,.33f,.48f));
            var boss=GameObject.Find("Body Art").GetComponent<SpriteRenderer>();
            Art(stage,"Colossus",boss.sprite,.19f,-.35f,.94f,1.35f,Color.white).preserveAspect=true;
            Art(stage,"Lu",FinalArt.Load("HEROperson"),.02f,-.55f,.48f,1.38f,Color.white).preserveAspect=true;
            var phone=Art(stage,"TELEPHONE",FinalArt.Load("TELEPHONE"),.41f,.29f,.18f,.45f,Color.white);
            var skin=new Color32(206,146,110,255);
            RectTransform Hand(string name,Color sleeve)
            {
                var hand=UiFactory.CreateRect(name,stage,Vector2.zero,Vector2.one);
                Art(hand,"Sleeve",null,.23f,.14f,.19f,.14f,sleeve);
                Art(hand,"Cuff",null,.405f,.14f,.025f,.14f,new Color32(244,218,177,255));
                Art(hand,"Palm",null,.43f,.16f,.045f,.1f,skin);
                for(int j=0;j<3;j++)
                    Art(hand,"Finger",null,.47f,.16f+j*.036f,.027f+j*.005f,.031f,skin);
                Art(hand,"Thumb",null,.448f,.25f,.024f,.055f,skin);
                return hand;
            }
            var lu=Hand("Lu hand",new Color32(43,58,86,255));
            var giant=Hand("Colossus hand",new Color32(104,80,66,255));
            giant.localScale=new Vector3(-1,1,1);
            return t =>
            {
                float give=Mathf.SmoothStep(0,1,t/.5f);
                float take=Mathf.SmoothStep(0,1,(t-.5f)*2);
                void Move(RectTransform item,float x,float y)
                {
                    item.anchoredPosition=new Vector2(x*stage.rect.width,y*stage.rect.height);
                }
                Move(giant,.13f*(1-give)+.2f*take,.16f-.18f*take);
                Move(lu,-.18f*(1-give)-.1f*take,.16f*give+.07f*take);
                Move(phone.rectTransform,.13f*(1-give)-.1f*take,.07f*take);
                phone.rectTransform.localRotation=Quaternion.Euler(0,0,12*(give-1)-7*take);
            };
        }

        private static void Vault(RectTransform stage)
        {
            var gold=new Color32(252,190,95,255);
            for(int x=0;x<12;x++)
            for(int y=0;y<6;y++)
                Art(stage,"Slate",null,x/12f,y/6f,.082f,.164f,new Color32(46,39,56,255));
            Art(stage,"Velvet",null,.25f,.2f,.5f,.68f,new Color32(139,34,55,255));
            Art(stage,"Case",null,.337f,.34f,.326f,.4f,new Color32(163,108,77,255));
            Art(stage,"Trim",null,.34f,.34f,.32f,.02f,gold);
            Art(stage,"Ledger",null,.1f,-.14f,.3f,.34f,new Color32(79,52,68,255));
            Art(stage,"Page",null,.2f,-.05f,.1f,.18f,new Color32(241,217,174,255));
            Art(stage,"Bucket",null,.7f,.45f,.068f,.176f,new Color32(39,156,156,255));
            Art(stage,"Water",null,.694f,.605f,.08f,.035f,Color.cyan);
            Art(stage,"Unknown weapon",FinalArt.Load("GUN"),.342f,.36f,.316f,.38f,Color.black).preserveAspect=true;
            var mark=UiFactory.CreateText("Mystery",stage,132,TextAnchor.MiddleCenter,gold,
                new Vector2(.4f,.32f),new Vector2(.6f,.8f));
            mark.text="?";
            mark.gameObject.AddComponent<Outline>().effectDistance=new Vector2(4,-4);
        }

        private static RectTransform ShowPhone(RectTransform stage, string message)
        {
            var ink = new Color(.05f, .06f, .12f);
            var teal = new Color(.42f, .92f, .82f);
            // TELEPHONE is square. The LCD covers pixels 380..687 and 295..507 from the top.
            var phone=Art(stage,"TELEPHONE",FinalArt.Load("TELEPHONE"),-.18f,-1.62f,1.36f,3.4f,Color.white);
            var panel=Art(phone.transform,"Display",null,.353f,.532f,.28f,.192f,ink).transform;
            void Label(string value, int size, float low, float high, Color color)
            {
                var label = UiFactory.CreateText("Label", panel, size, TextAnchor.MiddleLeft, color,
                    new Vector2(.07f, low), new Vector2(.93f, high));
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.resizeTextMinSize = 16;
                label.resizeTextMaxSize = size;
                label.resizeTextForBestFit = true;
                label.text = value;
            }
            Label("ПАПА     /     23:59", 44, .73f, .95f, teal);
            Label(message, 48, .29f, .73f, Color.white);
            Label("ГОЛОСОВОЕ СООБЩЕНИЕ     •     ОРИГИНАЛ", 25, .04f, .2f, teal);
            UiFactory.CreateImage("Track", panel, Color.gray, new Vector2(.07f,.23f), new Vector2(.93f,.245f));
            return UiFactory.CreateImage("Playback", panel, teal, new Vector2(.07f,.23f),
                new Vector2(.07f,.245f)).rectTransform;
        }

        public static IEnumerator Play(GameManager manager, string sequence)
        {
            var lines = manager.GetNarrative(sequence);
            if (sequence == "seq_ascend" && lines.Count > 0)
            {
                var opening = manager.GetNarrative("seq_ascend_public");
                if (opening.Count > 0) lines[0] = opening[0];
            }
            var camera = Camera.main;
            if (camera == null || lines.Count == 0)
            {
                yield return manager.Dialogue.PlaySequenceRoutine(lines);
                yield break;
            }

            var rig = camera.GetComponent<CameraRig2D>();
            bool restoreRig = rig != null && rig.enabled;
            var original = camera.transform.position;
            float size = camera.orthographicSize;
            if (restoreRig) rig.enabled = false;
            var overlay = UiFactory.CreateCanvas("Cinema", manager.transform, 850);
            var matte = new Color(.018f, .014f, .035f);
            UiFactory.CreateImage("Top", overlay.transform, matte, new Vector2(0, .89f), Vector2.one);
            UiFactory.CreateImage("Bottom", overlay.transform, matte, Vector2.zero, new Vector2(1, .22f));
            UiFactory.CreateText("Skip", overlay.transform, 25, TextAnchor.MiddleRight, Color.white,
                new Vector2(.42f, .89f), new Vector2(.96f, 1)).text = "Пропустить   [Пробел / A]";
            var counter = UiFactory.CreateText("Shot", overlay.transform, 25, TextAnchor.MiddleLeft,
                new Color(1f, .74f, .38f), new Vector2(.04f, .89f), new Vector2(.4f, 1));
            RectTransform playback = null;
            RectTransform insert = null;
            System.Action<float> animate = null;
            Image beam = null;
            Image runner = null;
            var shots = Shots(sequence);
            var dialogue = manager.Dialogue;
            try
            {
                dialogue.Clear();
                if (sequence == "seq_wake" || sequence == "seq_ascend")
                    manager.Audio.PlayLineSignal(sequence == "seq_ascend");
                dialogue.PlaySequence(lines);
                int last = -1;
                float elapsed = 0f;
                Vector3 center = original;
                var fade = manager.Fader.FadeIn(.35f);
                while (dialogue.SequenceIndex >= 0)
                {
                    if (Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                        Gamepad.current?.buttonSouth.wasPressedThisFrame == true)
                    {
                        AudioService.PlayCue(Sfx.UiClose);
                        break;
                    }
                    int i = dialogue.SequenceIndex;
                    var shot = shots[Mathf.Min(i, shots.Length - 1)];
                    if (last != i)
                    {
                        if (insert != null) Object.Destroy(insert.parent.gameObject);
                        if (beam != null) Object.Destroy(beam.gameObject);
                        animate = null;
                        playback = null;
                        if (sequence=="seq_ascend" && i==3)
                        {
                            beam=Art(overlay.transform,"Eye charge",null,0,0,.65f,.01f,Color.red);
                            beam.rectTransform.pivot=Vector2.right+Vector2.up*.5f;
                            beam.rectTransform.localRotation=Quaternion.Euler(0,0,12);
                            Art(beam.transform,"Core",null,0,.35f,1,.3f,Color.white);
                        }
                        if (sequence == "seq_victory")
                        {
                            if (i == 0)
                            {
                                insert=Insert(overlay.transform,"Phone handoff");
                                animate=Handoff(insert);
                            }
                            if (i == 1)
                            {
                                manager.Audio.PlayLineSignal(true);
                                insert=Insert(overlay.transform,"FatherMessage");
                                playback=ShowPhone(insert,lines[i].Text);
                            }
                            if (i == 4)
                            {
                                insert=Insert(overlay.transform,"Private vault");
                                Vault(insert);
                                animate=progress=>insert.localScale=Vector3.one*(1+.14f*progress);
                            }
                            if (i == 5)
                            {
                                AudioService.PlayCue(Sfx.CutToBlack);
                                var city = UiFactory.CreateImage("ReturnToBank", overlay.transform,
                                    Color.white, new Vector2(0,.22f), new Vector2(1,.89f));
                                city.sprite = PixelArt.OpeningPlate(0);
                                var fit = city.gameObject.AddComponent<AspectRatioFitter>();
                                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                                fit.aspectRatio = 2.5f;
                                runner = UiFactory.CreateImage("LuRunning", city.transform, Color.white,
                                    Vector2.zero, Vector2.one);
                                runner.sprite = FinalArt.Load("HEROperson");
                                runner.preserveAspect = true;
                            }
                        }
                        var target = GameObject.Find(shot.Target);
                        center = target != null ? target.transform.position : original;
                        center.z = original.z;
                        elapsed = 0f;
                        counter.text = $"LUNINA     /     {i + 1:00}   —   {lines.Count:00}";
                        last = i;
                    }
                    float t = Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(1f, lines[i].Duration));
                    if (runner != null)
                    {
                        // Tie the stride to distance so Lu lands when the shot ends.
                        float step = t * 11f;
                        float air = Mathf.Repeat(step, 1f);
                        float x = Mathf.Lerp(.01f, .59f, t);
                        float y = .044f + .024f * 4f * air * (1f - air);
                        runner.rectTransform.anchorMin = new Vector2(x, y);
                        runner.rectTransform.anchorMax = new Vector2(x + .08f, y + .2f);
                        runner.rectTransform.localRotation = Quaternion.Euler(0, 0,
                            -6f * Mathf.Sin(t * Mathf.PI) + 8f * Mathf.Sin(step * Mathf.PI));
                    }
                    if (playback != null)
                        playback.anchorMax = new Vector2(.07f + .86f * t, .245f);
                    camera.transform.position = center + new Vector3(
                        (i % 2 == 0 ? 1 : -1) * (t - .5f) * shot.Size * .48f,
                        shot.Rise * t - shot.Size * .12f, 0);
                    camera.orthographicSize = shot.Size * Mathf.Lerp(1.14f, .92f, t);
                    animate?.Invoke(t);
                    if (beam!=null)
                    {
                        Vector2 eye=camera.WorldToViewportPoint(center);
                        float half=.001f+t*t*(.009f+.003f*Mathf.Sin(elapsed*22));
                        beam.rectTransform.anchorMin=eye-new Vector2(.7f,half);
                        beam.rectTransform.anchorMax=eye+new Vector2(0,half);
                    }
                    if (fade != null && !fade.MoveNext()) fade = null;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return manager.Fader.FadeOut(.35f);
            }
            finally
            {
                dialogue.Clear();
                Object.Destroy(overlay.gameObject);
                if (camera != null)
                {
                    camera.transform.position = original;
                    camera.orthographicSize = size;
                }
                if (restoreRig && rig != null) rig.enabled = true;
            }
        }
    }
}
