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
        private const int CourtyardRoundCount = 3;
        private const int TargetsPerRound = 5;
        private const int CourtyardTargetCount = CourtyardRoundCount * TargetsPerRound;
        private const int GlyphCount = 3;
        private const float CaptionSeconds = 4f;
        private const float CuePulseSeconds = 1.15f;

        [Header("Trial")]
        public ArcheryTarget[] targets = Array.Empty<ArcheryTarget>();
        public Transform shootingOrigin;
        public Renderer[] lampRenderers = Array.Empty<Renderer>();
        public Material lampOffMaterial;
        public Material lampOnMaterial;
        public TMP_Text statusText;

        [Header("Courtyard rounds")]
        public bool useCourtyardRounds;
        public Transform cueGlyphRoot;
        public GameObject[] cueGlyphs = Array.Empty<GameObject>();
        public TMP_Text roundCaption;
        public Material litBoardMaterial;
        [Min(0.8f)] public float roundTransitionSeconds = 0.95f;

        [Header("Door and reward")]
        public Transform door;
        public Vector3 doorOpenOffset = Vector3.up * 2.6f;
        [Min(0.01f)] public float doorOpenSpeed = 3f;
        public GameObject reward;

        [Header("Arrows")]
        public Material arrowMaterial;
        [SerializeField] private Mesh arrowVisualMesh;
        [SerializeField] private Material arrowVisualMaterial;
        public LayerMask collisionMask = Physics.DefaultRaycastLayers;
        public AudioClip hitClip;
        public AudioClip wrongClip;
        public AudioSource hitAudioSource;

        private readonly List<ArcheryArrow> arrows = new List<ArcheryArrow>(MaxArrows);
        private Vector3 closedDoorPosition;
        private int runGeneration;
        private bool initialized;
        private float roundStartedAt;
        private float roundTransitionEndsAt;
        private float roundIntroStartedAt = float.NegativeInfinity;
        private Vector3 cueRestScale;

        public event Action TrialCompleted;
        public event Action Restarted;
        public int ShotsFired { get; private set; }
        public int TargetHits { get; private set; }
        public int Bullseyes { get; private set; }
        public int CompletedTargets { get; private set; }
        public int CurrentRound { get; private set; }
        public int RoundHits { get; private set; }
        public bool IsTransitioning { get; private set; }
        public ArcheryTarget LitBoard { get; private set; }
        public int RequiredGlyph => useCourtyardRounds && CurrentRound == 1 && !IsTransitioning
            ? RoundHits % GlyphCount : -1;
        public float Accuracy => ShotsFired > 0 ? (float)TargetHits / ShotsFired : 0f;
        public bool IsComplete => useCourtyardRounds
            ? CompletedTargets == CourtyardTargetCount && !IsTransitioning
            : targets.Length > 0 && CompletedTargets >= targets.Length;

        private void Start()
        {
            Initialize();
        }

        private void Update()
        {
            if (IsTransitioning && Time.time >= roundTransitionEndsAt)
                FinishRoundTransition();

            if (roundIntroStartedAt != float.NegativeInfinity)
                UpdateRoundIntro();

            if (door && IsComplete)
            {
                Vector3 openPosition = closedDoorPosition + doorOpenOffset;
                door.localPosition = Vector3.MoveTowards(door.localPosition, openPosition,
                    doorOpenSpeed * Time.deltaTime);
            }
        }

        private void FixedUpdate()
        {
            if (!useCourtyardRounds || CurrentRound != 2 || IsTransitioning || IsComplete)
                return;

            float elapsed = Time.fixedTime - roundStartedAt;
            bool moved = false;
            int end = Mathf.Min(targets.Length, CourtyardTargetCount);
            for (int i = CurrentRound * TargetsPerRound; i < end; i++)
            {
                ArcheryTarget target = targets[i];
                if (target)
                    moved |= target.MoveCourtyardTarget(elapsed);
            }

            if (moved)
                Physics.SyncTransforms();
        }

        private void OnDisable()
        {
            CancelArrowsInFlight();
        }

        private void OnDestroy()
        {
            ClearArrows();
        }

        public ArcheryArrow LaunchArrow(Vector3 origin, Vector3 direction, float speed, float gravityScale = 1f)
        {
            float directionLengthSquared = direction.sqrMagnitude;
            if (!isActiveAndEnabled || IsComplete || IsTransitioning || targets.Length == 0 ||
                !(speed > 0f && speed < float.PositiveInfinity) ||
                !(gravityScale >= 0f && gravityScale < float.PositiveInfinity) ||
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
            arrow.Launch(this, runGeneration, direction.normalized * speed, Physics.gravity * gravityScale,
                collisionMask, arrowMaterial, arrowVisualMesh, arrowVisualMaterial);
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
            CurrentRound = 0;
            RoundHits = 0;
            IsTransitioning = false;

            if (useCourtyardRounds)
            {
                HideRoundIntro();
                SetLitBoard(null);
                foreach (ArcheryTarget target in targets)
                {
                    if (target)
                        target.ResetCourtyard();
                }

                ActivateRoundTargets();
            }

            if (door)
                door.localPosition = closedDoorPosition;
            RefreshProgress();
            RefreshStatus();
            Restarted?.Invoke();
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
            if (!isActiveAndEnabled || generation != runGeneration || !target || IsTransitioning)
                return;

            int targetIndex = Array.IndexOf(targets, target);
            if (targetIndex < 0 || (useCourtyardRounds &&
                    (targetIndex / TargetsPerRound != CurrentRound || target.IsRestored)) ||
                !target.TryScore(hitPoint, direction, out bool bullseye))
                return;

            if (useCourtyardRounds && ((RequiredGlyph >= 0 && target.glyph != RequiredGlyph) ||
                (CurrentRound == 2 && target != LitBoard)))
            {
                target.FlashWrongHit();
                PlayImpact(wrongClip, hitPoint);
                return;
            }

            TargetHits++;
            if (bullseye)
                Bullseyes++;

            bool completedLegacyTrial = false;
            if (useCourtyardRounds)
            {
                target.BeginRestoration();
                CompletedTargets++;
                RoundHits++;
                if (RoundHits == TargetsPerRound)
                    BeginRoundTransition();
                else if (CurrentRound == 2)
                    SelectLitBoard();
                RefreshProgress();
            }
            else if (!IsComplete && target == targets[CompletedTargets])
            {
                CompletedTargets++;
                RefreshProgress();
                completedLegacyTrial = IsComplete;
            }

            target.FlashHit();
            PlayImpact(hitClip, hitPoint);
            RefreshStatus();

            if (completedLegacyTrial)
                TrialCompleted?.Invoke();
        }

        private void PlayImpact(AudioClip clip, Vector3 hitPoint)
        {
            if (clip)
            {
                if (hitAudioSource)
                    hitAudioSource.PlayOneShot(clip);
                else
                    AudioSource.PlayClipAtPoint(clip, hitPoint);
            }
        }

        private void BeginRoundTransition()
        {
            IsTransitioning = true;
            HideRoundIntro();
            SetLitBoard(null);
            roundTransitionEndsAt = Time.time + Mathf.Max(ArcheryTarget.RestorationSeconds, roundTransitionSeconds);
            runGeneration++;
            CancelArrowsInFlight();
        }

        private void FinishRoundTransition()
        {
            int first = CurrentRound * TargetsPerRound;
            int end = Mathf.Min(targets.Length, first + TargetsPerRound);
            for (int i = first; i < end; i++)
            {
                if (targets[i])
                    targets[i].FinishRestoration();
            }

            IsTransitioning = false;
            if (CurrentRound + 1 < CourtyardRoundCount)
            {
                CurrentRound++;
                RoundHits = 0;
                ActivateRoundTargets();
                ShowRoundIntro();
            }

            RefreshProgress();
            RefreshStatus();
            if (IsComplete)
                TrialCompleted?.Invoke();
        }

        private void ActivateRoundTargets()
        {
            roundStartedAt = Time.fixedTime;
            for (int i = 0; i < targets.Length; i++)
            {
                ArcheryTarget target = targets[i];
                if (target && !target.IsRestored)
                    target.SetCourtyardActive(i / TargetsPerRound == CurrentRound, CurrentRound == 2);
            }

            if (CurrentRound == 2)
                SelectLitBoard();

            Physics.SyncTransforms();
        }

        private void SelectLitBoard()
        {
            int first = (CourtyardRoundCount - 1) * TargetsPerRound;
            int end = Mathf.Min(targets.Length, CourtyardTargetCount);
            for (int i = first; i < end; i++)
            {
                ArcheryTarget candidate = targets[i];
                if (candidate && !candidate.IsRestored)
                {
                    SetLitBoard(candidate);
                    return;
                }
            }

            SetLitBoard(null);
        }

        private void SetLitBoard(ArcheryTarget board)
        {
            if (LitBoard == board)
                return;

            if (LitBoard)
                LitBoard.SetCourtyardLight(null);
            LitBoard = board;
            if (LitBoard)
                LitBoard.SetCourtyardLight(litBoardMaterial);
        }

        private void ShowRoundIntro()
        {
            roundIntroStartedAt = Time.time;
            if (roundCaption)
            {
                roundCaption.text = CurrentRound == 1 ? "Match the symbol on the stele"
                    : "Only the glowing tablet counts.\nAim ahead of its drift.";
                roundCaption.gameObject.SetActive(true);
            }
        }

        private void UpdateRoundIntro()
        {
            float elapsed = Time.time - roundIntroStartedAt;
            if (elapsed >= CaptionSeconds)
            {
                HideRoundIntro();
                return;
            }

            if (CurrentRound == 1 && cueGlyphRoot)
            {
                float progress = Mathf.Clamp01(elapsed / CuePulseSeconds);
                cueGlyphRoot.localScale = cueRestScale * (1f + 0.32f * Mathf.Sin(Mathf.PI * progress));
            }
        }

        private void HideRoundIntro()
        {
            roundIntroStartedAt = float.NegativeInfinity;
            if (roundCaption)
                roundCaption.gameObject.SetActive(false);
            if (cueGlyphRoot)
                cueGlyphRoot.localScale = cueRestScale;
        }

        private void Initialize()
        {
            if (initialized)
                return;

            initialized = true;
            if (door)
                closedDoorPosition = door.localPosition;

            if (useCourtyardRounds)
            {
                if (cueGlyphRoot)
                    cueRestScale = cueGlyphRoot.localScale;
                HideRoundIntro();
                ActivateRoundTargets();
            }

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
            if (useCourtyardRounds)
            {
                int glyph = RequiredGlyph;
                for (int i = 0; i < cueGlyphs.Length; i++)
                {
                    if (cueGlyphs[i])
                        cueGlyphs[i].SetActive(i == glyph);
                }

                if (cueGlyphRoot)
                    cueGlyphRoot.gameObject.SetActive(glyph >= 0);
            }
            else
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    ArcheryTarget target = targets[i];
                    if (target)
                        target.SetProgress(i == CompletedTargets, i < CompletedTargets);
                }

                if (reward)
                    reward.SetActive(IsComplete);
            }

            int completedLamps = useCourtyardRounds ? CompletedTargets / TargetsPerRound : CompletedTargets;
            for (int i = 0; i < lampRenderers.Length; i++)
            {
                Renderer lamp = lampRenderers[i];
                Material material = i < completedLamps ? lampOnMaterial : lampOffMaterial;
                if (lamp && material)
                    lamp.sharedMaterial = material;
            }
        }

        private void RefreshStatus()
        {
            if (!statusText)
                return;

            string goal;
            if (useCourtyardRounds)
            {
                goal = IsComplete ? "COURTYARD RESTORED" :
                    $"ROUND {CurrentRound + 1} / {CourtyardRoundCount}  RESTORED {CompletedTargets} / {CourtyardTargetCount}";
            }
            else
            {
                goal = IsComplete ? "TRIAL COMPLETE" : $"TARGET  {CompletedTargets + 1} / {targets.Length}";
            }

            string spacing = useCourtyardRounds ? "  " : "     ";
            statusText.text = $"{goal}\nSHOTS  {ShotsFired}{spacing}ACCURACY  {Mathf.RoundToInt(Accuracy * 100f)}%{spacing}BULLSEYES  {Bullseyes}";
        }
    }
}
