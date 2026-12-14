using UnityEngine;

namespace Lunina.Vfx
{
    public enum VfxKind
    {
        PunchImpact,   // fist connects
        LootSparkle,   // pick-up
        Spotted,       // enemy notices the player
        StompDust,     // boss foot slams the ground
        BossExplosion, // boss death bursts
        PlayerHurt,    // player takes damage
        StepDust,      // footstep puff
        VaultBurst,    // vault door cracks open
        Splash,        // step in a puddle
        JumpDust,      // take-off puff
        LandDust,      // landing puff (scaled by how hard)
        CoinBurst,     // coin / key pick-up: gold shards and glints
        BrickShatter,  // falling brick hits the floor
        Alarm,         // searchlight raises the alarm
        Confetti,      // objective complete, victory
        Unlock,        // an exit opens: rising pale motes
    }

    /// <summary>
    /// Code-defined particle looks (no prefab assets): flat-coloured soft dots and low-poly shards,
    /// in keeping with the art style. Each effect is one or more "layers", each a ParticleSystem that is
    /// emitted into on demand by <see cref="VfxService"/>.
    /// </summary>
    public static class ParticlePresets
    {
        public enum Texture { Soft, Shard }

        public readonly struct Layer
        {
            public readonly Texture Texture;
            public readonly int Count;
            public readonly Vector2 Speed;
            public readonly Vector2 Lifetime;
            public readonly Vector2 Size;
            public readonly Color ColorA;
            public readonly Color ColorB;
            public readonly float Gravity;
            public readonly float Radius;
            public readonly float Arc;   // degrees of the emission circle, starting at +X (180 = upwards half)
            public readonly bool Spin;

            public Layer(Texture texture, int count, Vector2 speed, Vector2 lifetime, Vector2 size, Color a, Color b,
                float gravity = 0f, float radius = 0.1f, float arc = 360f, bool spin = false)
            {
                Texture = texture; Count = count; Speed = speed; Lifetime = lifetime; Size = size;
                ColorA = a; ColorB = b; Gravity = gravity; Radius = radius; Arc = arc; Spin = spin;
            }
        }

        private static readonly Color Spark = new Color(1f, 0.95f, 0.7f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color Red = new Color(1f, 0.12f, 0.08f);
        private static readonly Color Dust = new Color(0.85f, 0.82f, 0.78f, 0.7f);

        public static Layer[] For(VfxKind kind)
        {
            switch (kind)
            {
                case VfxKind.PunchImpact:
                    return new[]
                    {
                        new Layer(Texture.Soft, 14, new Vector2(4f, 9f), new Vector2(0.12f, 0.25f), new Vector2(0.08f, 0.18f), Spark, Color.white),
                        new Layer(Texture.Shard, 6, new Vector2(2f, 5f), new Vector2(0.25f, 0.45f), new Vector2(0.15f, 0.3f), Spark, Gold, gravity: 1.5f, spin: true),
                    };
                case VfxKind.LootSparkle:
                    return new[]
                    {
                        new Layer(Texture.Soft, 16, new Vector2(0.5f, 2f), new Vector2(0.4f, 0.8f), new Vector2(0.06f, 0.16f), Gold, Spark, gravity: -0.6f, radius: 0.3f),
                    };
                case VfxKind.Spotted:
                    return new[]
                    {
                        new Layer(Texture.Shard, 12, new Vector2(3f, 5f), new Vector2(0.3f, 0.5f), new Vector2(0.18f, 0.32f), Red, new Color(0.6f, 0f, 0f), spin: true),
                        new Layer(Texture.Soft, 20, new Vector2(1f, 3f), new Vector2(0.4f, 0.7f), new Vector2(0.1f, 0.25f), Red, new Color(1f, 0.4f, 0.2f)),
                    };
                case VfxKind.StompDust:
                    return new[]
                    {
                        new Layer(Texture.Soft, 40, new Vector2(2f, 7f), new Vector2(0.4f, 0.9f), new Vector2(0.3f, 0.8f), Dust, new Color(0.7f, 0.68f, 0.72f, 0.6f), gravity: 0.4f, radius: 1.8f, arc: 180f),
                        new Layer(Texture.Shard, 12, new Vector2(4f, 9f), new Vector2(0.5f, 0.9f), new Vector2(0.15f, 0.35f), new Color(0.55f, 0.5f, 0.55f), Dust, gravity: 2.5f, radius: 1.5f, arc: 180f, spin: true),
                    };
                case VfxKind.BossExplosion:
                    return new[]
                    {
                        new Layer(Texture.Soft, 30, new Vector2(3f, 10f), new Vector2(0.3f, 0.8f), new Vector2(0.3f, 0.9f), new Color(1f, 0.6f, 0.2f), Red, radius: 0.5f),
                        new Layer(Texture.Shard, 16, new Vector2(5f, 12f), new Vector2(0.6f, 1.2f), new Vector2(0.3f, 0.7f), new Color(0.4f, 0.35f, 0.3f), new Color(0.9f, 0.85f, 0.8f), gravity: 3f, radius: 0.5f, spin: true),
                    };
                case VfxKind.PlayerHurt:
                    return new[]
                    {
                        new Layer(Texture.Shard, 10, new Vector2(2f, 5f), new Vector2(0.25f, 0.5f), new Vector2(0.1f, 0.22f), Red, new Color(0.5f, 0f, 0.05f), gravity: 2f, spin: true),
                    };
                case VfxKind.StepDust:
                    return new[]
                    {
                        new Layer(Texture.Soft, 3, new Vector2(0.3f, 0.8f), new Vector2(0.25f, 0.4f), new Vector2(0.08f, 0.16f), new Color(0.8f, 0.78f, 0.75f, 0.45f), new Color(0.6f, 0.58f, 0.6f, 0.35f), radius: 0.15f, arc: 180f),
                    };
                case VfxKind.VaultBurst:
                    return new[]
                    {
                        new Layer(Texture.Shard, 18, new Vector2(2f, 6f), new Vector2(0.4f, 0.8f), new Vector2(0.15f, 0.35f), new Color(0.6f, 0.63f, 0.68f), new Color(0.35f, 0.37f, 0.4f), spin: true, radius: 0.4f),
                        new Layer(Texture.Soft, 24, new Vector2(1f, 4f), new Vector2(0.5f, 1f), new Vector2(0.08f, 0.2f), Gold, Spark, gravity: -0.3f, radius: 0.4f),
                    };
                case VfxKind.Splash:
                    return new[]
                    {
                        new Layer(Texture.Soft, 8, new Vector2(1f, 2.5f), new Vector2(0.2f, 0.4f), new Vector2(0.06f, 0.14f), new Color(0.6f, 0.75f, 0.9f, 0.8f), new Color(0.85f, 0.92f, 1f, 0.6f), gravity: 1.2f, radius: 0.2f),
                    };
                case VfxKind.JumpDust:
                    return new[]
                    {
                        new Layer(Texture.Soft, 6, new Vector2(0.8f, 2f), new Vector2(0.2f, 0.35f), new Vector2(0.1f, 0.22f), Dust, new Color(0.7f, 0.68f, 0.72f, 0.5f), radius: 0.25f, arc: 180f),
                    };
                case VfxKind.LandDust:
                    return new[]
                    {
                        new Layer(Texture.Soft, 10, new Vector2(1.5f, 3.5f), new Vector2(0.25f, 0.45f), new Vector2(0.12f, 0.28f), Dust, new Color(0.7f, 0.68f, 0.72f, 0.5f), gravity: 0.3f, radius: 0.35f, arc: 180f),
                    };
                case VfxKind.CoinBurst:
                    return new[]
                    {
                        new Layer(Texture.Shard, 10, new Vector2(2f, 5f), new Vector2(0.35f, 0.6f), new Vector2(0.1f, 0.22f), Gold, Spark, gravity: 1.8f, spin: true, radius: 0.15f),
                        new Layer(Texture.Soft, 12, new Vector2(0.3f, 1.5f), new Vector2(0.5f, 0.9f), new Vector2(0.05f, 0.14f), Spark, Gold, gravity: -0.5f, radius: 0.35f),
                    };
                case VfxKind.BrickShatter:
                    return new[]
                    {
                        new Layer(Texture.Shard, 14, new Vector2(3f, 7f), new Vector2(0.4f, 0.8f), new Vector2(0.12f, 0.3f), new Color(0.55f, 0.3f, 0.25f), new Color(0.35f, 0.2f, 0.18f), gravity: 3f, radius: 0.4f, arc: 180f, spin: true),
                        new Layer(Texture.Soft, 16, new Vector2(1f, 3f), new Vector2(0.5f, 0.9f), new Vector2(0.2f, 0.5f), Dust, new Color(0.6f, 0.5f, 0.45f, 0.5f), radius: 0.5f, arc: 180f),
                    };
                case VfxKind.Alarm:
                    return new[]
                    {
                        new Layer(Texture.Soft, 26, new Vector2(2f, 6f), new Vector2(0.3f, 0.6f), new Vector2(0.1f, 0.25f), Red, new Color(0.3f, 0.5f, 1f), radius: 0.3f),
                    };
                case VfxKind.Confetti:
                    return new[]
                    {
                        new Layer(Texture.Shard, 26, new Vector2(3f, 7f), new Vector2(0.8f, 1.4f), new Vector2(0.1f, 0.22f), Gold, new Color(0.95f, 0.3f, 0.35f), gravity: 1.2f, radius: 0.3f, arc: 180f, spin: true),
                        new Layer(Texture.Shard, 18, new Vector2(3f, 6f), new Vector2(0.8f, 1.4f), new Vector2(0.1f, 0.2f), new Color(0.4f, 0.8f, 0.9f), Spark, gravity: 1.2f, radius: 0.3f, arc: 180f, spin: true),
                    };
                case VfxKind.Unlock:
                    return new[]
                    {
                        new Layer(Texture.Soft, 30, new Vector2(0.3f, 1.2f), new Vector2(0.8f, 1.6f), new Vector2(0.06f, 0.16f), new Color(0.75f, 1f, 0.95f), Spark, gravity: -0.4f, radius: 1f),
                    };
                default:
                    return new Layer[0];
            }
        }

        /// <summary>Configures a burst system (emitted manually via ParticleSystem.Emit).</summary>
        public static void ConfigureBurst(ParticleSystem ps, Layer layer, Material material)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.startSpeed = new ParticleSystem.MinMaxCurve(layer.Speed.x, layer.Speed.y);
            main.startLifetime = new ParticleSystem.MinMaxCurve(layer.Lifetime.x, layer.Lifetime.y);
            main.startSize = new ParticleSystem.MinMaxCurve(layer.Size.x, layer.Size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(layer.ColorA, layer.ColorB);
            main.gravityModifier = layer.Gravity;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var emission = ps.emission;
            emission.enabled = false;

            // Circle lies in the local XY plane; the system object is unrotated, so this is the 2D screen plane.
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = layer.Radius;
            shape.arc = layer.Arc;

            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = fade;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = layer.Spin;
            rotation.z = new ParticleSystem.MinMaxCurve(-8f, 8f);

            ConfigureRenderer(ps, material, 50);
        }

        /// <summary>Looping ambient embers drifting up through an area (dungeon, menu).</summary>
        public static void ConfigureEmbers(ParticleSystem ps, Vector2 areaSize, Material material, float rate = 8f)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.35f, 0.1f, 0.8f), new Color(1f, 0.1f, 0.05f, 0.6f));
            main.gravityModifier = -0.02f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Rectangle;
            shape.scale = new Vector3(areaSize.x, areaSize.y, 1f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.4f;

            var glow = new Gradient();
            glow.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = glow;

            ConfigureRenderer(ps, material, 40);
        }

        /// <summary>Looping rain streaks over an area; attach to the camera so it covers the view wherever it goes.</summary>
        public static void ConfigureRain(ParticleSystem ps, Vector2 areaSize, Material material, float rate = 140f)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local; // moves with the camera
            main.maxParticles = 800;
            main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 18f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.75f, 0.9f, 0.35f), new Color(0.8f, 0.85f, 1f, 0.2f));

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Rectangle;
            shape.scale = new Vector3(areaSize.x, 0.1f, 1f);
            shape.position = new Vector3(1.5f, areaSize.y * 0.5f, 0f);
            shape.rotation = new Vector3(90f, 0f, 0f); // emit along -Y (down the screen)

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-3f, -3f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ConfigureRenderer(ps, material, 60);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch; // streaks aligned with the fall
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.03f;
        }

        private static void ConfigureRenderer(ParticleSystem ps, Material material, int order)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }
    }
}
