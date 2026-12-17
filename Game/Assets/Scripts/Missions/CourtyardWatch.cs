using Lunina.Core;
using Lunina.Player;
using UnityEngine;

namespace Lunina.Missions
{
    // One guard sweeps the full width of the laundry passage. The sentry
    // walks into the side court to investigate a coin, then returns to duty.
    public sealed class CourtyardWatch : MonoBehaviour
    {
        public Transform[] Patrol, Crossing;
        private CrossingPatrol _crossing;
        public Transform Sentry;
        public Transform Beam;
        public PlayerTopDownController Hero;
        public const float Lane = -5.5f;
        private WatchGuard[] _guards;
        private WatchGuard _sentry;
        private Vector2 _sound;
        private bool _sweeping, _done;
        private string _goal;
        public float Danger { get; private set; }
        public bool Distracted => _sentry!=null && _sentry.Listening;
        public bool Pursued => _sentry!=null && (_sentry.Chasing || _guards[0].Chasing || _crossing.Chasing);
        public bool Clear => _guards!=null && _guards[0].Passed;

        private void OnEnable() => EventBus.Subscribe<NoiseEvent>(Hear);
        private void OnDisable() => EventBus.Unsubscribe<NoiseEvent>(Hear);

        private void Start()
        {
            _guards = System.Array.ConvertAll(Patrol, t => new WatchGuard(t));
            _sentry = new WatchGuard(Sentry);
            _crossing=new CrossingPatrol(Crossing);
            Goal("К прачечной → Найди зелёный бак");
        }

        private void Goal(string text)
        {
            if (_goal == text) return;
            _goal = text;
            EventBus.Publish(new ObjectiveProgressEvent { Label = text });
        }

        private void Hear(NoiseEvent noise)
        {
            if (_done || !noise.IsLure || _guards == null) return;
            foreach (var guard in _guards) guard.Listen(noise);
            _crossing.Hear(noise);
            if (!_sentry.Listen(noise,6)) return;
            _sound = noise.Position;
        }

        private void Fail(string cause)
        {
            _done = true;
            Hero.LockAfterCapture();
            EventBus.Publish(new PlayerDefeatedEvent { Cause = cause });
        }

        private void Update()
        {
            if (_done || Time.timeScale == 0 || Hero == null) return;
            Vector2 p = Hero.transform.position;
            Danger = 0f;
            if (p.x >= 5f) _sweeping = true;
            if (_sweeping)
            {
                if (!Clear) Goal(Hero.Hidden ? "Подожди, пока пройдёт боец" : "В бак!   E / Y");
                for (int i=0;i<Patrol.Length;i++)
                {
                    var guard = _guards[i];
                    if (guard.Patrol(Hero,new Vector2(1.35f,Lane),new Vector2(17+i*4,Lane),2.15f,4.5f))
                    {
                        Fail("ГБР догнала Лу. Пережди патруль в баке.");
                        return;
                    }
                    Danger = Mathf.Max(Danger,guard.Alert);
                }
            }

            // Follow the L-shaped path so the sentry never cuts through the wall.
            Vector2 g = Sentry.position;
            // Turn at the far jamb, leaving the marked throwing spot clear.
            const float corner = 24.55f;
            Vector2 target;
            bool niche = Distracted && _sound.y > -4f;
            if (niche)
            {
                if (g.x > corner) target = new Vector2(corner, Lane);
                else if (g.y < -3.65f) target = new Vector2(corner, _sound.y);
                else target = _sound;
            }
            else target = _sound;
            if (_sentry.Post(Hero,Beam,p.x>=25 && p.x<=30,target,niche ? Vector2.up : Vector2.zero))
            {
                Fail("Часовой догнал Лу. Брось монету в нишу и дождись, пока он свернёт.");
                return;
            }
            Danger = Mathf.Max(Danger,_sentry.Alert);
            if (_crossing.Caught(Hero)) { Fail("ГБР догнала Лу во дворе."); return; }
            Danger=Mathf.Max(Danger,_crossing.Alert);
            if (Pursued)
            {
                Goal("Оторвись от ГБР или спрячься в баке");
                return;
            }
            if (Clear || p.x > 17)
            {
                if (Hero.Hidden) Goal("Выходи из бака   E / Y");
                else if (p.x>=34) Goal("Через двор к калитке →");
                else if (p.x >= 30 || g.y > -4) Goal("Путь свободен → К калитке");
                else if (Distracted) Goal("Подожди, пока часовой свернёт");
                else Goal("У стрелки брось монету вверх   Q / RB");
            }
            if (p.x < 65.5f || Hero.Hidden) return;
            _done = true;
            EventBus.Publish(new MissionCompletedEvent { Mission = MissionId.Courtyards });
        }
    }
}
