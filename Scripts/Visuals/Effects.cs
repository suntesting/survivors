using Godot;

namespace Survivors
{
    /// <summary>
    /// One-shot combat and upgrade effects, with their sounds. Each frees itself when finished.
    /// Every method takes the node to spawn under and a world position.
    /// </summary>
    public static class Effects
    {
        private static readonly Color Dust = new("a49a86"), Spark = new("ffd257");

        public static void MuzzleFlash(Node3D parent, Vector3 position)
        {
            var flash = Glow(parent, position, LowPoly.Single(new Vector2(0.34f, 0.34f), new Vector2(0.12f, 0.12f), 0.26f, Colors.White), new Color("ffe27a"));
            flash.RotateY(GD.Randf() * Mathf.Tau);
            FadeOut(flash, 0.09f, 0.5f);
        }

        public static void BulletHit(Node3D parent, Vector3 position)
        {
            Burst(parent, position, Spark, 6, 5f, 0.05f, 0.2f);
            Sfx.Play(SoundId.BulletHit, position);
        }

        public static void EnemyHit(Node3D parent, Vector3 position, Color blood)
        {
            Burst(parent, position, blood, 7, 3f, 0.08f, 0.35f);
            Sfx.Play(SoundId.EnemyHit, position);
        }

        /// <summary>A burst of blood, or whatever it has instead, and dark remains that fly up and out if it leaves any.</summary>
        public static void EnemyDeath(Node3D parent, Vector3 position, Color blood, Color? remains, SoundId cry, float pitch)
        {
            Burst(parent, position, blood, 18, 4.5f, 0.12f, 0.55f);
            if (remains is Color color) Burst(parent, position, color, 10, 7f, 0.17f, 0.8f, glow: 0f);
            Sfx.Play(cry, position, pitch);
        }

        /// <summary>A ring closing in on an enemy that is about to do something.</summary>
        public static void Warn(Node3D parent, Vector3 position, Color color, float seconds) =>
            Ring(parent, position, color, 0.35f, seconds, startRadius: 1.7f);

        /// <summary>A growing patch of light on the ground where something is about to land.</summary>
        public static void Marker(Node3D parent, Vector3 position, float diameter, Color color, float seconds)
        {
            var disc = LowPoly.SoftDisc(diameter, new Color(color, 0.8f));
            parent.AddChild(disc);
            disc.GlobalPosition = new Vector3(position.X, 0.045f, position.Z);
            disc.Scale = Vector3.One * 0.4f;
            var tween = disc.CreateTween();
            tween.TweenProperty(disc, "scale", Vector3.One, seconds);
            tween.TweenCallback(Callable.From(disc.QueueFree));
        }

        /// <summary>A new enemy being sent in.</summary>
        public static void Arrive(Node3D parent, Vector3 position, Color color) => Ring(parent, position, color, 1.5f, 0.45f);

        /// <summary>Something vanishing, or appearing out of nowhere.</summary>
        public static void Puff(Node3D parent, Vector3 position, Color color)
        {
            Ring(parent, position, color, 1.6f, 0.3f);
            Burst(parent, position + Vector3.Up, color.Darkened(0.6f), 14, 4f, 0.2f, 0.5f, glow: 0f);
        }

        public static void ShotBurst(Node3D parent, Vector3 position, Color color) => Burst(parent, position, color, 8, 4f, 0.09f, 0.3f, glow: 1f);

        public static void Dodge(Node3D parent, Vector3 position)
        {
            Burst(parent, position + Vector3.Up * 0.1f, Dust, 12, 2.5f, 0.14f, 0.45f, glow: 0f);
            Ring(parent, position, Dust, 1.1f, 0.3f);
            Sfx.Play(SoundId.Dodge, position);
        }

        /// <summary>A skill being put down or folding away.</summary>
        public static void Deploy(Node3D parent, Vector3 position)
        {
            Ring(parent, position, new Color("ff9a2e"), 1.6f, 0.35f);
            Burst(parent, position + Vector3.Up * 0.1f, Dust, 10, 3f, 0.12f, 0.4f, glow: 0f);
            Sfx.Play(SoundId.Deploy, position);
        }

        /// <summary>A brute's fists landing.</summary>
        public static void Slam(Node3D parent, Vector3 position)
        {
            Ring(parent, position, new Color("ff6a3a"), 1.7f, 0.3f);
            Burst(parent, position + Vector3.Up * 0.1f, Dust, 14, 4.5f, 0.15f, 0.45f, glow: 0f);
            Sfx.Play(SoundId.Slam, position);
        }

        /// <summary>A blast wave that reaches the edge of its area of effect.</summary>
        public static void Shockwave(Node3D parent, Vector3 position, float radius)
        {
            var color = new Color("7fd4ff");
            Ring(parent, position, color, radius, 0.35f);
            Ring(parent, position, Colors.White, radius * 0.75f, 0.35f, 0.06f);
            Ring(parent, position + Vector3.Up * 0.5f, color, radius * 0.6f, 0.3f);
            Burst(parent, position + Vector3.Up * 0.2f, Dust, 28, 9f, 0.16f, 0.55f, glow: 0f);
            Shell(parent, position + Vector3.Up * 0.5f, color, radius * 0.45f);
            Sfx.Play(SoundId.Shockwave, position);
        }

        /// <summary>A grenade going off: fire out to the edge of the blast, then smoke and a scorch.</summary>
        public static void Explosion(Node3D parent, Vector3 position, float radius)
        {
            Color fire = new("ff7a1f"), heart = new("ffe27a");
            Vector3 above = position + Vector3.Up * 0.4f;
            Shell(parent, above, fire, radius * 0.7f);
            Shell(parent, above, heart, radius * 0.4f);
            Ring(parent, position, fire, radius, 0.45f);
            Ring(parent, position, heart, radius * 0.7f, 0.35f);
            Burst(parent, above, heart, 30, 10f, 0.13f, 0.5f);
            Burst(parent, above, fire, 30, 7f, 0.24f, 0.6f);
            Burst(parent, above, new Color("4a4440"), 22, 4.5f, 0.34f, 0.9f, glow: 0f);

            var scorch = LowPoly.SoftDisc(radius * 1.3f, new Color(0f, 0f, 0f, 0.7f));
            parent.AddChild(scorch);
            scorch.GlobalPosition = position + Vector3.Up * 0.04f;
            var tween = scorch.CreateTween();
            tween.TweenInterval(2.5f);
            tween.TweenProperty(scorch, "transparency", 1f, 1.5f);
            tween.TweenCallback(Callable.From(scorch.QueueFree));

            Sfx.Play(SoundId.Shockwave, position, 0.6f);
            Sfx.Play(SoundId.Slam, position, 0.8f);
        }

        /// <summary>
        /// Draws every kind of effect once, tiny, in front of the given camera. The
        /// first use of a material can stall old graphics drivers for over a second,
        /// so do it behind the start screen and not in the middle of a fight.
        /// </summary>
        public static void WarmUp(Camera3D camera)
        {
            Vector3 ahead = camera.GlobalPosition - camera.GlobalBasis.Z * 40f;
            var stage = camera.GetParent<Node3D>();
            Ring(stage, ahead, Colors.White, 0.3f, 1f);
            Shell(stage, ahead, Colors.White, 0.1f);
            MuzzleFlash(stage, ahead);
            Burst(stage, ahead, Dust, 2, 0.1f, 0.02f, 1f);
            var shadow = LowPoly.BlobShadow(0.3f);
            stage.AddChild(shadow);
            shadow.GlobalPosition = ahead;
            Marker(stage, ahead, 0.3f, Colors.White, 1f);
            Studio.WarmUp(stage, ahead);
            var zombie = new ZombieRig();
            stage.AddChild(zombie);
            zombie.GlobalPosition = ahead;
            zombie.PlayHit(); // includes the white flash
        }

        /// <summary>A distinct effect for each stat upgrade, and one per skill for the skill upgrades.</summary>
        public static void Upgrade(Node3D parent, Vector3 position, string upgradeId)
        {
            Sfx.Play(SoundId.UpgradeTaken);
            Vector3 chest = position + Vector3.Up * 0.9f;
            switch (upgradeId)
            {
                case "move_speed": // wind: quick cyan rings racing outwards
                    for (int i = 0; i < 3; i++) Ring(parent, position, new Color("5fe3ff"), 2.6f, 0.4f, i * 0.1f);
                    Rise(parent, position, new Color("b8f4ff"), 14, 4f);
                    break;
                case "max_health": // a solid shell that expands and fades
                    Shell(parent, chest, new Color("ff5a5a"), 1.5f);
                    Ring(parent, position, new Color("ff5a5a"), 1.8f, 0.6f);
                    break;
                case "damage": // an explosive burst
                    Burst(parent, chest, new Color("ff7a1f"), 26, 6f, 0.11f, 0.5f);
                    Ring(parent, position, new Color("ff7a1f"), 2.2f, 0.35f);
                    break;
                case "fire_rate": // rapid sparks, one volley after another
                    for (int i = 0; i < 4; i++) Ring(parent, chest, Spark, 1.2f, 0.18f, i * 0.09f);
                    Burst(parent, chest, Spark, 16, 7f, 0.05f, 0.35f);
                    break;
                case "dodge_cooldown": // rings collapsing in on the player
                    for (int i = 0; i < 3; i++) Ring(parent, position, new Color("b07bff"), 0.2f, 0.45f, i * 0.12f, 2.2f);
                    break;
                case "heal": // green motes floating up
                    Rise(parent, position, new Color("63f08a"), 22, 1.8f);
                    Ring(parent, position, new Color("63f08a"), 1.5f, 0.7f);
                    break;
                default: // skills: a double ring and sparks in that skill's colour
                    Color color = upgradeId.Split('_')[0] switch
                    {
                        "turret" => new Color("ff9a2e"),
                        "trap" => new Color("c9d2da"),
                        "shockwave" => new Color("7fd4ff"),
                        _ => new Color("ffe27a")
                    };
                    Ring(parent, position, color, 2.4f, 0.45f);
                    Ring(parent, position, color, 1.5f, 0.45f, 0.12f);
                    Burst(parent, chest, color, 18, 5f, 0.08f, 0.45f);
                    break;
            }
        }

        private static void Burst(Node3D parent, Vector3 position, Color color, int count, float speed, float size, float seconds, float glow = 0.5f)
        {
            var particles = Particles(parent, color, count, size, seconds, glow);
            particles.Explosiveness = 1f;
            particles.Direction = Vector3.Up;
            particles.Spread = 85f;
            particles.InitialVelocityMin = speed * 0.4f;
            particles.InitialVelocityMax = speed;
            particles.Gravity = new Vector3(0, -12f, 0);
            Launch(particles, position);
        }

        private static void Rise(Node3D parent, Vector3 position, Color color, int count, float speed)
        {
            var particles = Particles(parent, color, count, 0.09f, 0.9f);
            particles.Explosiveness = 0.5f;
            particles.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
            particles.EmissionBoxExtents = new Vector3(0.6f, 0.1f, 0.6f);
            particles.Direction = Vector3.Up;
            particles.Spread = 5f;
            particles.InitialVelocityMin = speed * 0.6f;
            particles.InitialVelocityMax = speed;
            particles.Gravity = Vector3.Zero;
            Launch(particles, position);
        }

        private static CpuParticles3D Particles(Node3D parent, Color color, int count, float size, float seconds, float glow = 0.5f)
        {
            var shrink = new Curve();
            shrink.AddPoint(new Vector2(0, 1));
            shrink.AddPoint(new Vector2(1, 0));
            var particles = new CpuParticles3D
            {
                Emitting = false,
                OneShot = true,
                Amount = count,
                Lifetime = seconds,
                Mesh = LowPoly.Single(Vector2.One * size, Vector2.One * size * 0.6f, size, color, glow),
                MaterialOverride = LowPoly.BlockMaterial,
                ScaleAmountCurve = shrink,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            parent.AddChild(particles);
            return particles;
        }

        private static void Launch(CpuParticles3D particles, Vector3 position)
        {
            particles.GlobalPosition = position;
            particles.Finished += particles.QueueFree;
            particles.Emitting = true;
        }

        private static void Ring(Node3D parent, Vector3 position, Color color, float endRadius, float seconds, float delay = 0f, float startRadius = 0.2f)
        {
            var ring = Glow(parent, position + Vector3.Up * 0.06f, new TorusMesh { InnerRadius = 0.86f, OuterRadius = 1f, Rings = 28, RingSegments = 4 }, color);
            ring.Scale = new Vector3(startRadius, 0.3f, startRadius);
            ring.Visible = delay <= 0f;
            var tween = ring.CreateTween();
            if (delay > 0f)
            {
                tween.TweenInterval(delay);
                tween.TweenCallback(Callable.From(ring.Show));
            }
            tween.TweenProperty(ring, "scale", new Vector3(endRadius, 0.3f, endRadius), seconds).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(ring.MaterialOverride, "albedo_color:a", 0f, seconds).SetEase(Tween.EaseType.In);
            tween.TweenCallback(Callable.From(ring.QueueFree));
        }

        private static void Shell(Node3D parent, Vector3 position, Color color, float endRadius)
        {
            var shell = Glow(parent, position, new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 12, Rings = 6 }, new Color(color, 0.45f));
            shell.Scale = Vector3.One * 0.4f;
            FadeOut(shell, 0.6f, endRadius);
        }

        private static MeshInstance3D Glow(Node3D parent, Vector3 position, Mesh mesh, Color color)
        {
            var instance = new MeshInstance3D
            {
                Mesh = mesh,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    AlbedoColor = color
                }
            };
            parent.AddChild(instance);
            instance.GlobalPosition = position;
            return instance;
        }

        private static void FadeOut(MeshInstance3D instance, float seconds, float endScale)
        {
            var tween = instance.CreateTween();
            tween.TweenProperty(instance, "scale", Vector3.One * endScale, seconds);
            tween.Parallel().TweenProperty(instance.MaterialOverride, "albedo_color:a", 0f, seconds);
            tween.TweenCallback(Callable.From(instance.QueueFree));
        }
    }
}
