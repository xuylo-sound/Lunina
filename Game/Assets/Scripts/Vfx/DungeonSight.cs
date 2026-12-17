using System.Collections.Generic;
using Lunina.AI;
using Lunina.Audio;
using Lunina.Core;
using Lunina.Missions;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Lunina.Vfx
{
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class DungeonSight : MonoBehaviour
    {
        private const float Radius = 4.2f;
        private const int Rays = 384, Rings = 5, Walls = 1 << 8;
        private readonly Vector2[] _directions = new Vector2[Rays];
        private readonly float[] _ranges = new float[Rays];
        private readonly Vector3[] _vertices = new Vector3[Rays * Rings];
        private readonly List<Light2D> _lights = new List<Light2D>();
        private Vector2 _lastOrigin, _lastKeeper;
        private bool _drawn;
        private Mesh _mesh;
        private MeshRenderer _mask;
        private EnemyAI _keeper;
        private Renderer[] _keeperParts;
        private SpriteRenderer _key, _mist, _echo;
        private RandomSoundEmitter _voice;
        private AudioSource _steps;
        private float _travel, _nextStep, _echoStart = -1;

        public static void Install(Tilemap map)
        {
            var sight = new GameObject("Dungeon sight").AddComponent<DungeonSight>();
            sight.transform.SetParent(map.transform, true);
        }

        private SpriteRenderer Overlay(Sprite sprite, int order)
        {
            var layer = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(transform, false);
            layer.sprite = sprite;
            layer.sortingOrder = order;
            return layer;
        }

        private void Start()
        {
            _keeper = FindObjectOfType<EnemyAI>();
            _keeperParts = _keeper.GetComponentsInChildren<Renderer>(true);
            _key = FindObjectOfType<Collectible>().GetComponent<SpriteRenderer>();
            foreach (var light in FindObjectsOfType<Light2D>())
                if (light.lightType == Light2D.LightType.Point && !light.transform.IsChildOf(PlayerLocator.Current))
                    _lights.Add(light);

            _mask = GetComponent<MeshRenderer>();
            _mask.sharedMaterial = _keeper.GetComponentInChildren<VisionConeRenderer>(true)
                .GetComponent<MeshRenderer>().sharedMaterial;
            _mask.sortingOrder = 1000;
            _mist = Overlay(PixelArt.DungeonFog(), 1001);
            _echo = Overlay(PixelArt.KeeperEcho(), 1002);
            _echo.enabled = false;
            if (Camera.main != null) Camera.main.backgroundColor = Color.black;
            BuildMask();

            _voice = _keeper.GetComponent<RandomSoundEmitter>();
            if (_voice != null) _voice.Played += MarkSound;
            _lastKeeper = _keeper.transform.position;
            _steps = _keeper.gameObject.AddComponent<AudioSource>();
            _steps.playOnAwake = false;
            _steps.spatialBlend = 0;
            _steps.pitch = .63f;
        }

        // One continuous radial mesh. Shared vertices prevent seams between adjacent walls.
        private void BuildMask()
        {
            var colors = new Color32[_vertices.Length];
            var alpha = new byte[] { 0, 64, 185, 255, 255 };
            var triangles = new int[Rays * (Rings - 1) * 6];
            int t = 0;
            for (int i = 0; i < Rays; i++)
            {
                float angle = 2 * Mathf.PI * i / Rays;
                _directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (int j = 0; j < Rings; j++)
                {
                    int a = i * Rings + j, b = ((i + 1) % Rays) * Rings + j;
                    colors[a] = new Color32(0, 0, 0, alpha[j]);
                    if (j == Rings - 1) continue;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = b + 1;
                    triangles[t++] = a; triangles[t++] = b + 1; triangles[t++] = a + 1;
                }
            }
            _mesh = new Mesh { name = "Dungeon darkness" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.colors32 = colors;
            _mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Project(Vector2 origin)
        {
            for (int i = 0; i < Rays; i++)
            {
                var hit = Physics2D.Raycast(origin, _directions[i], Radius, Walls);
                _ranges[i] = hit.collider == null ? Radius : hit.distance;
            }
            for (int i = 0; i < Rays; i++)
            {
                // Pull the silhouette inward by one sample at corners. Even a thin
                // occluder must not leave a wedge of the next passage exposed.
                float limit = Mathf.Min(_ranges[i], Mathf.Min(_ranges[(i + Rays - 1) % Rays], _ranges[(i + 1) % Rays]));
                float fade = Mathf.Min(limit * .24f, .23f);
                float inner = Mathf.Min(limit - fade, Radius * .58f);
                int first = i * Rings;
                for (int j = 0; j <= 3; j++)
                    _vertices[first+j] = origin + _directions[i] * Mathf.Lerp(inner, limit, j / 3f);
                _vertices[first+4] = origin + _directions[i] * 80;
            }
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }

        private static bool Visible(Vector2 origin, Vector2 point) =>
            (point - origin).sqrMagnitude < Radius * Radius && !Physics2D.Linecast(origin, point, Walls);

        private void MarkSound()
        {
            var player = PlayerLocator.Current;
            if (player == null || !_mask.enabled) return;
            Vector2 location = _keeper.transform.position;
            if (Vector2.Distance(location, player.position) > 10) return;
            // Leave a fading trace where the sound happened. Never track the enemy through the wall.
            _echo.transform.position = new Vector2(Mathf.Round(location.x), Mathf.Round(location.y));
            _echoStart = Time.time;
        }

        private void KeeperSounds(Vector2 origin)
        {
            Vector2 pos = _keeper.transform.position;
            _travel += Vector2.Distance(pos, _lastKeeper);
            _lastKeeper = pos;
            float distance = Vector2.Distance(pos, origin);
            if (_travel >= 2.7f && Time.time >= _nextStep && Time.timeScale > 0)
            {
                _travel = 0;
                _nextStep = Time.time + .55f;
                var clip = AudioService.Instance?.Library?.Step.Pick();
                if (distance < 10 && clip != null)
                {
                    _steps.panStereo = Mathf.Clamp((pos.x - origin.x) / 7, -.85f, .85f);
                    _steps.PlayOneShot(clip, .52f * GameSettings.SfxVolume * Mathf.InverseLerp(10, 1, distance));
                    MarkSound();
                }
            }
            float age = (Time.time - _echoStart) / .7f;
            _echo.enabled = age < 1;
            if (!_echo.enabled) return;
            _echo.transform.localScale = Vector3.one * Mathf.Lerp(.32f, .9f, age);
            _echo.color = new Color(1, 1, 1, .62f * (1 - age));
        }

        private void LateUpdate()
        {
            var player = PlayerLocator.Current;
            if (player == null) return;
            bool intro = GameManager.Instance.Current?.Id == GameStateId.HeistToDungeon;
            _mask.enabled = _mist.enabled = !intro;
            if (intro) return;
            Vector2 origin = player.position;
            if (!_drawn || origin != _lastOrigin)
            {
                Project(origin);
                _lastOrigin = origin;
                _drawn = true;
            }
            _mist.transform.position = new Vector3(17 + Mathf.Sin(Time.time * .16f) * 3,
                -5.5f + Mathf.Sin(Time.time * .31f) * .6f, 0);
            bool hidden = !Visible(origin, _keeper.transform.position);
            foreach (var part in _keeperParts) part.forceRenderingOff = hidden;
            bool keyVisible = _key != null && _key.gameObject.activeInHierarchy && Visible(origin, _key.transform.position);
            if (_key != null) _key.forceRenderingOff = !keyVisible;
            foreach (var light in _lights)
            {
                if (light == null) continue;
                bool visible = light.name == "Key Glint" ? keyVisible : Visible(origin, light.transform.position);
                if (light.enabled != visible) light.enabled = visible;
            }
            KeeperSounds(origin);
        }

        private void OnDestroy()
        {
            if (_voice != null) _voice.Played -= MarkSound;
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
