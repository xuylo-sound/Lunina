using System.Collections.Generic;
using Lunina.AI;
using Lunina.Audio;
using Lunina.Core;
using Lunina.Player;
using UnityEngine;

namespace Lunina.Missions
{
    internal sealed class CrossingPatrol
    {
        private readonly WatchGuard[] _guards;
        private readonly Vector2[] _posts;
        public float Alert { get; private set; }
        public bool Chasing => System.Array.Exists(_guards,g=>g.Chasing);

        public CrossingPatrol(Transform[] guards)
        {
            _guards=System.Array.ConvertAll(guards,t=>new WatchGuard(t));
            _posts=System.Array.ConvertAll(guards,t=>(Vector2)t.position);
        }

        public void Hear(NoiseEvent noise)
        {
            foreach(var guard in _guards) guard.Listen(noise);
        }

        public WatchGuard Nearest(Vector2 p,WatchGuard best)
        {
            foreach(var guard in _guards)
                if((guard.Position-p).sqrMagnitude<(best.Position-p).sqrMagnitude) best=guard;
            return best;
        }

        public bool Caught(PlayerTopDownController hero,WatchGuard responder=null)
        {
            Alert=0;
            for(int i=0;i<_guards.Length;i++)
            {
                if(_guards[i]==responder) continue;
                var from=_posts[i];
                var to=new Vector2(from.x,-11-from.y);
                if(_guards[i].Patrol(hero,to,from,2.15f+i*.25f,1.25f)) return true;
                Alert=Mathf.Max(Alert,_guards[i].Alert);
            }
            return false;
        }
    }

    internal sealed class WatchGuard
    {
        private enum Mode { Route, Investigate, Chase, Search }
        private readonly Transform _actor;
        private readonly EnemyPerception _eyes;
        private readonly SpriteRenderer _sprite;
        private readonly GameObject _cone;
        private readonly List<Vector2> _path = new List<Vector2>();
        private readonly Vector2 _home;
        private Mode _mode;
        private Vector2 _sound;
        private float _until, _restUntil, _turnUntil;
        private bool _returning;
        private int _office;
        private bool _atEntrance, _leavingOffice;
        public Vector2 Position => _actor.position;
        public float Alert => _eyes.AlertLevel;
        public bool Chasing => _mode==Mode.Chase;
        public bool Listening => _mode==Mode.Investigate && Time.time<_until;
        public bool Passed { get; private set; }

        public WatchGuard(Transform actor)
        {
            _actor=actor;
            _home=Position;
            _sprite=actor.GetComponent<SpriteRenderer>();
            _eyes=actor.GetComponent<EnemyPerception>();
            _cone=actor.GetComponentInChildren<VisionConeRenderer>(true).gameObject;
            _eyes.Facing=Vector2.left;
        }

        public void Reset(bool returnHome=false)
        {
            _mode=Mode.Route;
            _until=_restUntil=_turnUntil=0;
            _eyes.CapAlert(0);
            if (!returnHome) return;
            _actor.position=_home;
            Passed=_returning=_atEntrance=_leavingOffice=false;
            _office=0;
            _eyes.Facing=Vector2.left;
            _sprite.flipX=false;
        }

        public bool Listen(NoiseEvent e,float duration=3)
        {
            if (Chasing || !_actor.gameObject.activeInHierarchy ||
                Vector2.Distance(Position,e.Position)>e.Radius) return false;
            _sound=e.Position;
            _mode=Mode.Investigate;
            _until=Time.time+duration;
            _turnUntil=Time.time+.22f;
            _restUntil=0;
            return true;
        }

        private void Face(Vector2 heading)
        {
            if (heading.sqrMagnitude<.00001f) return;
            float angle=Vector2.SignedAngle(_eyes.Facing,heading);
            float step=(Listening ? 780f : 360f)*Time.deltaTime;
            _eyes.Facing=((Vector2)(Quaternion.Euler(0,0,Mathf.Clamp(angle,-step,step))*_eyes.Facing)).normalized;
            if (Mathf.Abs(_eyes.Facing.x)>.05f) _sprite.flipX=_eyes.Facing.x>0;
        }

        public void Walk(Vector2 target,float speed,Vector2 focus=default)
        {
            var from=Position;
            if (Physics2D.Linecast(from,target,1<<8))
            {
                if (NavGrid2D.Active==null || !NavGrid2D.Active.FindPath(from,target,_path) || _path.Count<2) return;
                target=_path[1];
            }
            Face(focus==Vector2.zero ? target-from : focus);
            _actor.position=Vector2.MoveTowards(from,target,speed*Time.deltaTime);
        }

        private void Search()
        {
            _mode=Mode.Search;
            _until=Time.time+7;
            _restUntil=0;
            _eyes.CapAlert(.55f);
        }

        // A beam at a checkpoint changes the visible area, never the capture rule.
        private bool Track(PlayerTopDownController hero,bool post=false,bool inBeam=false)
        {
            if (_cone.activeSelf==post) _cone.SetActive(!post);
            Vector2 player=hero.transform.position;
            bool visible=!hero.Hidden && (post ? inBeam && !Physics2D.Linecast(Position,player,1<<8)
                : _eyes.CheckSight(player,out _));
            _eyes.UpdateSight(player,visible);
            if (visible && Alert>=.8f && !Chasing)
            {
                _mode=Mode.Chase;
                _cone.SetActive(true);
                AudioService.PlayCue(Sfx.Spotted);
            }
            if (Chasing)
            {
                if (_eyes.TimeSinceSeen>1.5f) Search();
                else
                {
                    Walk(_eyes.LastKnownPosition,SprintStamina.Speed);
                    return !hero.Hidden && (player-Position).sqrMagnitude<=.72f*.72f &&
                        !Physics2D.Linecast(Position,player,1<<8);
                }
            }
            if (_mode==Mode.Investigate && !Listening)
            {
                _mode=Mode.Route;
                _eyes.CapAlert(.25f);
            }
            if (_mode==Mode.Route && visible && Alert>=.3f && !post) Search();
            if (_mode==Mode.Search)
            {
                Vector2 delta=_eyes.LastKnownPosition-Position;
                if (Time.time>=_until && !visible)
                {
                    _mode=Mode.Route;
                    _eyes.CapAlert(.15f);
                }
                else if (visible) Face(delta);
                else if (delta.sqrMagnitude>.12f) Walk(_eyes.LastKnownPosition,2.6f);
                else Face(Quaternion.Euler(0,0,90*Time.deltaTime)*_eyes.Facing);
            }
            return false;
        }

        private bool FollowingNoise()
        {
            if (Listening)
            {
                if (Time.time<_turnUntil) Face(_sound-Position);
                else Walk(_sound,3);
            }
            return _mode!=Mode.Route;
        }

        public bool InspectOffices(PlayerTopDownController hero,int[] doors,bool north,float speed)
        {
            if (Track(hero)) return true;
            if (FollowingNoise()) return false;
            Vector2 look=north ? Vector2.up : Vector2.down;
            Vector2 entrance=new Vector2(doors[_office]+1,_home.y);
            if (Time.time<_restUntil)
            {
                Face(look);
                return false;
            }
            if (_leavingOffice)
            {
                Walk(entrance,speed);
                if ((Position-entrance).sqrMagnitude<.001f)
                {
                    _leavingOffice=false;
                    _office=(_office+1)%doors.Length;
                }
                return false;
            }
            Vector2 target=_atEntrance ? entrance+look*1.75f : entrance;
            Walk(target,speed);
            if ((Position-target).sqrMagnitude<.001f)
            {
                if (_atEntrance)
                {
                    _restUntil=Time.time+1.25f;
                    _leavingOffice=true;
                }
                _atEntrance=!_atEntrance;
            }
            return false;
        }

        public bool Patrol(PlayerTopDownController hero,Vector2 a,Vector2 b,float speed,float pause)
        {
            if (Track(hero)) return true;
            if (!FollowingNoise() && Time.time>=_restUntil)
            {
                Vector2 next=_returning ? b : a;
                Walk(next,speed);
                if ((Position-next).sqrMagnitude<.001f)
                {
                    Passed=true;
                    _returning=!_returning;
                    _restUntil=Time.time+pause;
                }
            }
            return false;
        }

        public bool Post(PlayerTopDownController hero,Transform beam,bool inside,Vector2 target,Vector2 focus)
        {
            bool parked=_mode==Mode.Route && (Position-_home).sqrMagnitude<.0025f;
            bool caught=Track(hero,parked,inside);
            beam.gameObject.SetActive(parked && !Chasing);
            if (Listening)
            {
                if (Time.time<_turnUntil) Face(_sound-Position);
                else Walk(target,4,focus);
            }
            else if (_mode==Mode.Route)
            {
                if (parked) Face(Vector2.left);
                else Walk(_home,4);
            }
            return caught;
        }

        public void FollowBark(PlayerTopDownController hero)
        {
            _cone.SetActive(true);
            Walk(hero.transform.position,3.1f);
            _eyes.UpdateSight(hero.transform.position,!hero.Hidden && _eyes.CheckSight(hero.transform.position,out _));
        }
    }
}
