using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace BabelBlockout
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PaintingScenePortal))]
    public sealed class PaintingPortalEffects : MonoBehaviour
    {
        public Shader glowShader;
        public Shader fadeShader;
        public Vector3 paintingCenter = new Vector3(0f, .25f, .36f);
        public Vector2 paintingSize = new Vector2(4.18f, 2.9f);
        public Color cyan = new Color(.18f, .8f, 1f, .65f);
        public Color gold = new Color(1f, .67f, .24f, .65f);
        [Range(.2f, 1.5f)] public float fadeOutDuration = .5f;
        [Range(.2f, 2f)] public float fadeInDuration = .85f;
        public float approachDistance = 4f;
        [Range(1f, 16f)] public float idleIntensity = 4.5f;
        [Range(1f, 16f)] public float approachIntensity = 9f;
        [Range(.8f, 2.5f)] public float suctionDuration = 1.3f;
        public bool pullPlayerIntoPainting = true;

        PaintingScenePortal portal;
        BoxCollider trigger;
        GameObject visuals;
        ParticleSystem motes;
        LineRenderer rim, halo;
        Material sparkMaterial, ribbonMaterial;
        float proximity;
        bool charging;

        void Awake()
        {
            portal = GetComponent<PaintingScenePortal>();
            trigger = GetComponent<BoxCollider>();
            if (glowShader == null) return;
            sparkMaterial = new Material(glowShader) { name = "Portal motes (runtime)" };
            ribbonMaterial = new Material(glowShader) { name = "Portal rim (runtime)" };
            ribbonMaterial.SetFloat("_Ribbon", 1f);
            visuals = new GameObject("Painting portal | luminous threshold");
            visuals.transform.SetParent(transform, false);
            visuals.transform.localPosition = paintingCenter;

            rim = visuals.AddComponent<LineRenderer>();
            rim.sharedMaterial = ribbonMaterial;
            rim.useWorldSpace = false;
            rim.loop = true;
            rim.positionCount = 4;
            rim.numCornerVertices = 8;
            rim.widthMultiplier = .045f;
            float x = paintingSize.x * .5f, y = paintingSize.y * .5f;
            rim.SetPositions(new[] { new Vector3(-x,-y,0), new Vector3(-x,y,0),
                new Vector3(x,y,0), new Vector3(x,-y,0) });
            rim.shadowCastingMode = ShadowCastingMode.Off;
            rim.receiveShadows = false;

            var glow = new GameObject("Wide cyan and gold frame halo");
            glow.transform.SetParent(visuals.transform, false);
            halo = glow.AddComponent<LineRenderer>();
            halo.sharedMaterial = ribbonMaterial;
            halo.useWorldSpace = false;
            halo.loop = true;
            halo.positionCount = 4;
            halo.numCornerVertices = 8;
            halo.SetPositions(new[] { new Vector3(-x,-y,-.01f), new Vector3(-x,y,-.01f),
                new Vector3(x,y,-.01f), new Vector3(x,-y,-.01f) });
            halo.shadowCastingMode = ShadowCastingMode.Off;
            halo.receiveShadows = false;

            var sparks = new GameObject("Drifting cyan and gold motes");
            sparks.transform.SetParent(visuals.transform, false);
            motes = sparks.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = true;
            main.maxParticles = 224;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.055f, .12f);
            main.startSpeed = 0f;
            main.startColor = new ParticleSystem.MinMaxGradient(cyan, gold);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.useUnscaledTime = true;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(paintingSize.x, paintingSize.y, .35f);
            var velocity = motes.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(.1f, .24f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.08f, -.08f);
            var color = motes.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f),
                    new GradientAlphaKey(.7f, .65f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = motes.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sparkMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            motes.Play();
        }

        void Update()
        {
            if (rim == null) return;
            float distance = portal.player != null ? Vector3.Distance(
                trigger.ClosestPoint(portal.player.position), portal.player.position) : approachDistance;
            float target = 1f - Mathf.Clamp01(distance / Mathf.Max(.1f, approachDistance));
            proximity = Mathf.MoveTowards(proximity, target, Time.unscaledDeltaTime * 2f);
            float breathe = .9f + .1f * Mathf.Sin(Time.unscaledTime * 2.2f);
            float intensity = charging ? 13f : Mathf.Lerp(idleIntensity, approachIntensity, proximity) * breathe;
            sparkMaterial.SetFloat("_Intensity", intensity);
            ribbonMaterial.SetFloat("_Intensity", intensity);
            var cyanEdge = cyan;
            var goldEdge = gold;
            float opacity = charging ? 1.4f : Mathf.Lerp(.5f, 1f, proximity) * breathe;
            cyanEdge.a *= opacity;
            goldEdge.a *= opacity;
            rim.startColor = cyanEdge;
            rim.endColor = goldEdge;
            rim.widthMultiplier = charging ? .21f : Mathf.Lerp(.07f, .16f, proximity);
            cyanEdge.a *= .3f;
            goldEdge.a *= .3f;
            halo.startColor = cyanEdge;
            halo.endColor = goldEdge;
            halo.widthMultiplier = rim.widthMultiplier * 3.5f;
            var emission = motes.emission;
            emission.rateOverTime = charging ? 0f : Mathf.Lerp(14f, 44f, proximity);
            var main = motes.main;
            main.startSize = new ParticleSystem.MinMaxCurve(Mathf.Lerp(.055f, .085f, proximity),
                Mathf.Lerp(.12f, .17f, proximity));
        }

        public void Travel(string scene, Transform viewer, Action onFailure)
        {
            if (PortalSceneTransition.IsActive) { onFailure?.Invoke(); return; }
            if (charging) return;
            StartCoroutine(ChargeAndTravel(scene, viewer, onFailure));
        }

        IEnumerator ChargeAndTravel(string scene, Transform viewer, Action onFailure)
        {
            charging = true;
            if (visuals != null && viewer != null)
            {
                var suction = visuals.AddComponent<PaintingPortalSuction>();
                yield return suction.Run(this, viewer, motes, () =>
                    PortalSceneTransition.Begin(scene, viewer, fadeShader, fadeOutDuration, fadeInDuration,
                        () => { suction.Cancel(); charging = false; onFailure?.Invoke(); }));
            }
            else PortalSceneTransition.Begin(scene, viewer, fadeShader, fadeOutDuration, fadeInDuration,
                () => { charging = false; onFailure?.Invoke(); });
        }

        void OnDestroy()
        {
            if (visuals != null) Destroy(visuals);
            if (sparkMaterial != null) Destroy(sparkMaterial);
            if (ribbonMaterial != null) Destroy(ribbonMaterial);
        }
    }
}
