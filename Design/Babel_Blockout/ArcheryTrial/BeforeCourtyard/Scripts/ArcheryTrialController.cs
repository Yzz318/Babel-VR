using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    public sealed class ArcheryTrialController : MonoBehaviour
    {
        private const int MaxArrows = 24;

        [Header("Trial")]
        public ArcheryTarget[] targets = Array.Empty<ArcheryTarget>();
        public Transform shootingOrigin;
        public Renderer[] lampRenderers = Array.Empty<Renderer>();
        public Material lampOffMaterial;
        public Material lampOnMaterial;
        public TMP_Text statusText;

        [Header("Door and reward")]
        public Transform door;
        public Vector3 doorOpenOffset = Vector3.up * 2.6f;
        [Min(0.01f)] public float doorOpenSpeed = 3f;
        public GameObject reward;

        [Header("Arrows")]
        public Material arrowMaterial;
        public LayerMask collisionMask = Physics.DefaultRaycastLayers;
        public AudioClip hitClip;
        public AudioSource hitAudioSource;

        private readonly List<ArcheryArrow> arrows = new List<ArcheryArrow>(MaxArrows);
        private Vector3 closedDoorPosition;
        private int runGeneration;
        private bool initialized;

        public int ShotsFired { get; private set; }
        public int TargetHits { get; private set; }
        public int Bullseyes { get; private set; }
        public int CompletedTargets { get; private set; }
        public float Accuracy => ShotsFired > 0 ? (float)TargetHits / ShotsFired : 0f;
        public bool IsComplete => targets.Length > 0 && CompletedTargets >= targets.Length;

        private void Start()
        {
            Initialize();
        }

        private void Update()
        {
            if (door && IsComplete)
            {
                Vector3 openPosition = closedDoorPosition + doorOpenOffset;
                door.localPosition = Vector3.MoveTowards(door.localPosition, openPosition,
                    doorOpenSpeed * Time.deltaTime);
            }
        }

        private void OnDisable()
        {
            CancelArrowsInFlight();
        }

        private void OnDestroy()
        {
            ClearArrows();
        }

        public ArcheryArrow LaunchArrow(Vector3 origin, Vector3 direction, float speed)
        {
            float directionLengthSquared = direction.sqrMagnitude;
            if (!isActiveAndEnabled || IsComplete || targets.Length == 0 ||
                !(speed > 0f && speed < float.PositiveInfinity) ||
                !(directionLengthSquared > 0.000001f && directionLengthSquared < float.PositiveInfinity) ||
                !(origin.sqrMagnitude < float.PositiveInfinity))
                return null;

            Initialize();
            arrows.RemoveAll(arrow => !arrow);
            if (arrows.Count >= MaxArrows)
            {
                arrows[0].Remove();
                arrows.RemoveAt(0);
            }

            GameObject arrowObject = new GameObject("Trial Arrow");
            arrowObject.transform.SetParent(transform, false);
            arrowObject.transform.position = origin;
            ArcheryArrow arrow = arrowObject.AddComponent<ArcheryArrow>();
            arrow.Launch(this, runGeneration, direction.normalized * speed, collisionMask, arrowMaterial);
            arrows.Add(arrow);
            ShotsFired++;
            RefreshStatus();
            return arrow;
        }

        public void RestartTrial()
        {
            Initialize();
            runGeneration++;
            ClearArrows();
            ShotsFired = 0;
            TargetHits = 0;
            Bullseyes = 0;
            CompletedTargets = 0;

            if (door)
                door.localPosition = closedDoorPosition;
            RefreshProgress();
            RefreshStatus();
        }

        public void CancelArrowsInFlight()
        {
            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                ArcheryArrow arrow = arrows[i];
                if (arrow && !arrow.IsInFlight)
                    continue;

                if (arrow)
                    arrow.Remove();
                arrows.RemoveAt(i);
            }
        }

        internal void RegisterImpact(int generation, ArcheryTarget target, Vector3 hitPoint, Vector3 direction)
        {
            if (!isActiveAndEnabled || generation != runGeneration || !target ||
                Array.IndexOf(targets, target) < 0 || !target.TryScore(hitPoint, direction, out bool bullseye))
                return;

            TargetHits++;
            if (bullseye)
                Bullseyes++;

            if (!IsComplete && target == targets[CompletedTargets])
            {
                CompletedTargets++;
                RefreshProgress();
            }

            target.FlashHit();

            if (hitClip)
            {
                if (hitAudioSource)
                    hitAudioSource.PlayOneShot(hitClip);
                else
                    AudioSource.PlayClipAtPoint(hitClip, hitPoint);
            }

            RefreshStatus();
        }

        private void Initialize()
        {
            if (initialized)
                return;

            initialized = true;
            if (door)
                closedDoorPosition = door.localPosition;
            RefreshProgress();
            RefreshStatus();
        }

        private void ClearArrows()
        {
            foreach (ArcheryArrow arrow in arrows)
            {
                if (arrow)
                    arrow.Remove();
            }

            arrows.Clear();
        }

        private void RefreshProgress()
        {
            for (int i = 0; i < targets.Length; i++)
            {
                ArcheryTarget target = targets[i];
                if (target)
                    target.SetProgress(i == CompletedTargets, i < CompletedTargets);
            }

            for (int i = 0; i < lampRenderers.Length; i++)
            {
                Renderer lamp = lampRenderers[i];
                Material material = i < CompletedTargets ? lampOnMaterial : lampOffMaterial;
                if (lamp && material)
                    lamp.sharedMaterial = material;
            }

            if (reward)
                reward.SetActive(IsComplete);
        }

        private void RefreshStatus()
        {
            if (!statusText)
                return;

            string goal = IsComplete ? "TRIAL COMPLETE" : $"TARGET  {CompletedTargets + 1} / {targets.Length}";
            statusText.text = $"{goal}\nSHOTS  {ShotsFired}     ACCURACY  {Mathf.RoundToInt(Accuracy * 100f)}%     BULLSEYES  {Bullseyes}";
        }
    }
}
