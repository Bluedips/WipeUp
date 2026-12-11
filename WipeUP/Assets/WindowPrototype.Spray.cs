using UnityEngine;
using UnityEngine.Rendering;

namespace WipeUp
{
    public sealed partial class WindowPrototype
    {
        [SerializeField] private Shader sprayShader = null;

        private readonly System.Random sprayRandom = new();
        private ParticleSystem sprayParticles;
        private float sprayEmissionRemainder;
        private bool sprayActive;

        private void BuildSprayEffect()
        {
            Shader shader = sprayShader != null ? sprayShader : Shader.Find("Wipe Up/Spray Particles");
            if (shader == null || !shader.isSupported)
                return;

            GameObject effect = new GameObject("Nozzle spray");
            effect.SetActive(false);
            effect.transform.SetParent(transform, false);
            sprayParticles = effect.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = sprayParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 350;

            ParticleSystem.EmissionModule emission = sprayParticles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = sprayParticles.shape;
            shape.enabled = false;

            Gradient opacity = new Gradient();
            opacity.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.3f, 0), new GradientAlphaKey(1f, .16f),
                    new GradientAlphaKey(.85f, .68f), new GradientAlphaKey(0, 1) });
            ParticleSystem.ColorOverLifetimeModule color = sprayParticles.colorOverLifetime;
            color.enabled = true;
            color.color = opacity;

            Material material = new Material(shader) { name = "Foam and polish mist" };
            sceneryMaterials.Add(material);
            ParticleSystemRenderer sprayRenderer = effect.GetComponent<ParticleSystemRenderer>();
            sprayRenderer.sharedMaterial = material;
            sprayRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            sprayRenderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
            });
            sprayRenderer.sortMode = ParticleSystemSortMode.Distance;
            sprayRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sprayRenderer.receiveShadows = false;
            effect.SetActive(true);
            sprayParticles.Play();
        }

        private void FitSprayer(float obstacleDistance)
        {
            // Scale about the eye so the held tool keeps its on-screen size without poking through nearby glass.
            float scale = obstacleDistance > 0f ? Mathf.Clamp((obstacleDistance - .045f) / .82f, .19f, 1f) : 1f;
            Transform model = tools[(int)selectedTool];
            model.localPosition = SprayerRestPosition * scale;
            model.localScale = Vector3.one * scale;
        }

        private void StopSpray(bool clearParticles = false)
        {
            sprayActive = false;
            sprayEmissionRemainder = 0;
            if (clearParticles && sprayParticles != null)
                sprayParticles.Clear();
        }

        private void EmitSpray(Ray ray, float hitDistance, RaycastHit? paneHit)
        {
            if (sprayParticles == null)
                return;

            bool foam = selectedTool == CleaningTool.Foam;
            int tool = (int)selectedTool;
            int tier = EquippedTier(tool);
            Transform pane = paneHit.HasValue ? paneHit.Value.collider.transform : null;
            Vector3 center = paneHit.HasValue
                ? paneHit.Value.point + paneHit.Value.normal * .015f
                : ray.GetPoint(hitDistance > 0 ? Mathf.Min(hitDistance, cleaningReach) : cleaningReach);
            Quaternion frame = (pane != null ? pane.rotation : eyes.transform.rotation)
                * Quaternion.AngleAxis(ToolAngle, Vector3.forward);

            Vector2 radius = Vector2.Scale(EquippedGear(tool).Radius, WindowGlass.TexelSpan);
            Vector3 right = frame * Vector3.right * (radius.x * (pane != null ? pane.lossyScale.x : PaneWidth));
            Vector3 up = frame * Vector3.up * (radius.y * (pane != null ? pane.lossyScale.y : PaneHeight));

            Transform model = tools[tool];
            var outlets = sprayMuzzles[tool, tier];
            Vector3 leftNozzle = model.TransformPoint(outlets.left);
            Vector3 rightNozzle = model.TransformPoint(outlets.right);

            float perSecond = (foam ? 132f : 168f) + tier * 16f;
            if (!sprayActive)
            {
                sprayActive = true;
                sprayEmissionRemainder = 9f;
            }

            sprayEmissionRemainder += perSecond * Mathf.Min(Time.deltaTime, .06f);
            int count = Mathf.FloorToInt(sprayEmissionRemainder);
            sprayEmissionRemainder -= count;

            for (int index = 0; index < count; index++)
            {
                float phase = NextSpraySample() * Mathf.PI * 2f;
                float spread = Mathf.Sqrt(NextSpraySample());
                Vector3 end = center + right * (Mathf.Cos(phase) * spread) + up * (Mathf.Sin(phase) * spread);
                Vector3 nozzle = NextSpraySample() < .5f ? leftNozzle : rightNozzle;
                Vector3 travel = end - nozzle;
                float distance = travel.magnitude;
                if (distance <= .014f || Vector3.Dot(travel, ray.direction) <= 0)
                    continue;

                Vector3 direction = travel / distance;
                if (Physics.Raycast(nozzle, direction, out RaycastHit obstacle, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    distance = obstacle.distance - .012f;
                if (distance <= .014f)
                    continue;

                float lifetime = Mathf.Max(.025f, distance / Mathf.Lerp(3.5f, 5.8f, NextSpraySample()));
                ParticleSystem.EmitParams particle = new ParticleSystem.EmitParams
                {
                    position = nozzle,
                    velocity = direction * (distance / lifetime),
                    startLifetime = lifetime,
                    startSize = foam ? Mathf.Lerp(.026f, .063f, NextSpraySample()) : Mathf.Lerp(.016f, .041f, NextSpraySample()),
                    startColor = foam ? new Color32(237, 250, 246, 220) : new Color32(218, 197, 250, 179)
                };
                sprayParticles.Emit(particle, 1);
            }
        }

        private float NextSpraySample() => (float)sprayRandom.NextDouble();
    }
}
