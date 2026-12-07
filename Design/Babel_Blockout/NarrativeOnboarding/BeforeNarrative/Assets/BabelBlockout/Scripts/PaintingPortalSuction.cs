using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace BabelBlockout
{
    // Move the rig as a whole; the tracked camera's pose and FOV remain user-controlled.
    public sealed class PaintingPortalSuction : MonoBehaviour
    {
        const int StreamCount = 18;
        const int StreamPoints = 16;
        readonly List<Behaviour> suspended = new List<Behaviour>();
        readonly ParticleSystem.Particle[] particleBuffer = new ParticleSystem.Particle[224];
        readonly LineRenderer[] streams = new LineRenderer[StreamCount];
        readonly Vector3[] lineBuffer = new Vector3[StreamPoints];
        Material streamMaterial;
        Transform rig;
        Vector3 rigStart;
        CharacterController body;
        bool bodyWasEnabled, cancelled;
        ParticleSystem particles;

        void Suspend(Behaviour behaviour)
        {
            if (behaviour == null || !behaviour.enabled) return;
            suspended.Add(behaviour);
            behaviour.enabled = false;
        }

        void PrepareRig(Transform viewer)
        {
            var origin = viewer.GetComponentInParent<XROrigin>();
            if (origin != null)
            {
                rig = origin.transform;
                foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>(true)) Suspend(provider);
                Suspend(rig.GetComponentInChildren<XRBodyTransformer>(true));
            }
            else
            {
                var fly = viewer.GetComponentInParent<MuseumFlythrough>();
                if (fly != null) { rig = fly.transform; Suspend(fly); }
            }
            if (rig == null) return;
            rigStart = rig.position;
            body = rig.GetComponent<CharacterController>();
            bodyWasEnabled = body != null && body.enabled;
            if (bodyWasEnabled) body.enabled = false;
        }

        void RestoreMovement()
        {
            if (body != null) body.enabled = bodyWasEnabled;
            foreach (var behaviour in suspended)
                if (behaviour != null) behaviour.enabled = true;
            suspended.Clear();
        }

        public void Cancel()
        {
            cancelled = true;
            if (rig != null) rig.position = rigStart;
            RestoreMovement();
            if (particles != null)
            {
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
            }
            Destroy(this);
        }

        void CreateStreams(PaintingPortalEffects settings)
        {
            streamMaterial = new Material(settings.glowShader) { name = "Inward portal light streams (runtime)" };
            streamMaterial.SetFloat("_Ribbon", 1f);
            streamMaterial.SetFloat("_Intensity", 5f);
            for (int i = 0; i < streams.Length; i++)
            {
                var go = new GameObject("Inward spiral light stream " + i);
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = streamMaterial;
                line.useWorldSpace = true;
                line.positionCount = StreamPoints;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.lightProbeUsage = LightProbeUsage.Off;
                line.reflectionProbeUsage = ReflectionProbeUsage.Off;
                line.numCapVertices = 3;
                streams[i] = line;
            }
        }

        void DrawStreams(Vector3 mouth, Vector3 focus, Vector3 right, Vector3 up, float elapsed,
            float progress, PaintingPortalEffects settings)
        {
            for (int i = 0; i < streams.Length; i++)
            {
                float head = Mathf.Repeat(elapsed * (1f + progress) + i * .618034f, 1f);
                float tail = Mathf.Max(0, head - .3f);
                for (int j = 0; j < StreamPoints; j++)
                {
                    float t = Mathf.Lerp(tail, head, j / (float)(StreamPoints - 1));
                    float angle = i * Mathf.PI * 2f / StreamCount + t * 3.5f + elapsed * 2.5f;
                    float radius = 1.65f * Mathf.Pow(1f - t, 1.25f);
                    lineBuffer[j] = Vector3.Lerp(mouth, focus, t)
                        + right * (Mathf.Cos(angle) * radius) + up * (Mathf.Sin(angle) * radius * .72f);
                }
                var color = i % 2 == 0 ? settings.cyan : settings.gold;
                color.a = Mathf.Lerp(.18f, .5f, progress);
                var tailColor = color;
                tailColor.a = 0f;
                streams[i].startColor = tailColor;
                streams[i].endColor = color;
                streams[i].startWidth = .008f;
                streams[i].endWidth = Mathf.Lerp(.035f, .075f, progress);
                streams[i].SetPositions(lineBuffer);
            }
        }

        void EmitNearViewer(Transform viewer, int count, PaintingPortalEffects settings)
        {
            if (particles == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float radius = UnityEngine.Random.Range(.55f, 1.3f);
                var world = viewer.position + viewer.right * (Mathf.Cos(angle) * radius)
                    + viewer.up * (Mathf.Sin(angle) * radius * .7f)
                    + viewer.forward * UnityEngine.Random.Range(.1f, .7f);
                var color = i % 2 == 0 ? settings.cyan : settings.gold;
                color.a = .8f;
                particles.Emit(new ParticleSystem.EmitParams {
                    position = particles.transform.InverseTransformPoint(world), velocity = Vector3.zero,
                    startSize = UnityEngine.Random.Range(.045f, .1f), startLifetime = 1.1f, startColor = color
                }, 1);
            }
        }

        void PullParticles(Vector3 focus, float progress, float delta)
        {
            if (particles == null) return;
            var localFocus = particles.transform.InverseTransformPoint(focus);
            int count = particles.GetParticles(particleBuffer);
            var spin = Quaternion.AngleAxis(delta * (90f + progress * 150f), Vector3.forward);
            float contraction = Mathf.Exp(-delta * (1.5f + progress * 4f));
            for (int i = 0; i < count; i++)
            {
                var offset = particleBuffer[i].position - localFocus;
                particleBuffer[i].position = localFocus + spin * offset * contraction;
                particleBuffer[i].velocity = Vector3.zero;
            }
            particles.SetParticles(particleBuffer, count);
        }

        public IEnumerator Run(PaintingPortalEffects settings, Transform viewer, ParticleSystem motes, Action beginFade)
        {
            particles = motes;
            if (settings.pullPlayerIntoPainting) PrepareRig(viewer);
            CreateStreams(settings);
            var localEye = transform.InverseTransformPoint(viewer.position);
            // Keep eye height while crossing the painting; do not pitch or roll the tracked camera.
            var localFocus = new Vector3(0, Mathf.Clamp(localEye.y,
                -settings.paintingSize.y * .45f, settings.paintingSize.y * .45f), .2f);
            var destination = transform.TransformPoint(localFocus);
            var focus = transform.TransformPoint(localFocus + Vector3.back * .55f);
            var mouth = viewer.position - transform.forward * .25f;
            var rigEnd = rig != null ? rigStart + destination - viewer.position : Vector3.zero;
            if (particles != null)
            {
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = false;
            }
            EmitNearViewer(viewer, 76, settings);
            float duration = Mathf.Max(.8f, settings.suctionDuration);
            float start = Time.realtimeSinceStartup;
            float nextEmission = 0f;
            bool fadeStarted = false;
            while (!cancelled && viewer != null)
            {
                float elapsed = Time.realtimeSinceStartup - start;
                float progress = Mathf.Clamp01(elapsed / duration);
                if (rig != null) rig.position = Vector3.Lerp(rigStart, rigEnd, progress * progress);
                DrawStreams(mouth, focus, transform.right, transform.up, elapsed, progress, settings);
                PullParticles(focus, progress, Mathf.Min(Time.unscaledDeltaTime, .05f));
                if (elapsed >= nextEmission)
                {
                    EmitNearViewer(viewer, 5, settings);
                    nextEmission = elapsed + .055f;
                }
                // Fade while the rig is still approaching, before it crosses the relief geometry.
                if (!fadeStarted && elapsed >= Mathf.Max(.15f, duration - settings.fadeOutDuration - .12f))
                {
                    fadeStarted = true;
                    beginFade();
                }
                if (progress >= 1f) break;
                yield return null;
            }
        }

        void OnDisable() => RestoreMovement();
        void OnDestroy()
        {
            RestoreMovement();
            foreach (var stream in streams)
                if (stream != null) Destroy(stream.gameObject);
            if (streamMaterial != null) Destroy(streamMaterial);
        }
    }
}
