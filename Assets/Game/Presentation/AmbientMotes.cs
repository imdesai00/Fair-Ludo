using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>A few slow floating specks above the board. ~48 tiny meshes: negligible cost, switched off by Reduce motion.</summary>
    public sealed class AmbientMotes : MonoBehaviour
    {
        ParticleSystem system;

        /// <summary>False on Low graphics.</summary>
        public bool QualityEnabled = true;
        Material material;

        public void Build()
        {
            transform.position = new Vector3(7f, 2.5f, 7f);
            system = gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = system.emission;
            emission.rateOverTime = 5f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 4f, 18f);

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);

            material = ToonMaterials.Create("Motes", Color.white, 1f, 0f);
            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = MeshConvert.ToUnity(SolidMeshes.BuildMote(), "Mote");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            system.Play();
        }

        public void ApplyTheme(BoardTheme theme)
        {
            ToonMaterials.SetTint(material, MeshConvert.ToColor(theme.Light.Lighter(0.2f)));
        }

        void Update()
        {
            if (system == null) return;
            bool want = !MotionSettings.Reduce && QualityEnabled;
            if (!want && system.isPlaying) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (want && !system.isPlaying) system.Play();
        }
    }
}
