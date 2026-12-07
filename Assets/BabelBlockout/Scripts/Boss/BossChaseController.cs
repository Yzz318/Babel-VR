using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace BabelBlockout.Boss
{
    public enum BossPhase { Waiting, Countdown, Chase, Windup, Dash, Recovery, Defeated }

    // All movement is on the paper actor. The tracked camera/origin is never repositioned.
    public sealed class BossChaseController : MonoBehaviour
    {
        public XROrigin origin;
        public Transform head, entry, actor;
        public BossPaperVisual paper;
        public LineRenderer boundary, startRing, dashLine;
        public TMP_Text prompt;
        public AudioSource audioSource;
        public Behaviour[] translationControls;
        public Vector2 arenaSize = new Vector2(2.5f, 2.5f);
        public float entryRadius = .5f, countdownSeconds = 3, chaseSpeed = .65f;
        public float chaseSeconds = 1.2f, windupSeconds = 1, dashSpeed = 2.6f, dashDistance = 2;
        public float recoverySeconds = 1.2f, catchRadius = .45f, invincibleSeconds = 2;
        public float minimumSpawnDistance = 1.5f, survivalSeconds = 90;
        public int chances = 3, dodgesToWin = 6;
        public UnityEvent onBossDefeated = new UnityEvent();
        public BossPhase Phase { get; private set; }
        public int RemainingChances { get; private set; }
        public int Dodges { get; private set; }
        public int Catches { get; private set; }
        public Vector3 Center { get; private set; }
        public Vector2 EffectiveSize { get; private set; }
        public Vector3 LockedTarget { get; private set; }
        public bool UsingGuardian { get; private set; }
        public bool BattleActive => Phase >= BossPhase.Chase && Phase <= BossPhase.Recovery;
        public bool Outside { get; private set; }
        public bool manualSimulation { get; set; }
        readonly Dictionary<Behaviour, bool> savedControls = new Dictionary<Behaviour, bool>();
        readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        readonly List<Vector3> boundaryPoints = new List<Vector3>();
        readonly List<Vector2> polygon = new List<Vector2>();
        float timer, elapsed, immunity, dashTravel, flash;
        Vector3 dashDirection;
        bool dashHit, dashThreat;
        AudioClip tone;
        Quaternion arenaRotation;

        void Start()
        {
            RemainingChances = chances;
            Center = Floor(entry.position); arenaRotation = Quaternion.Euler(0, entry.eulerAngles.y, 0);
            EffectiveSize = arenaSize;
            DrawBoundary(); DrawRing();
            // A small generated cue avoids an external audio dependency and is spatialized at the Boss.
            tone = AudioClip.Create("Boss paper warning", 11025, 1, 22050, false);
            var samples = new float[11025];
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Sin(i * 2 * Mathf.PI * 440 / 22050) * .18f * (1 - i / 11025f);
            tone.SetData(samples, 0);
            SetPhase(BossPhase.Waiting);
        }
        void Update() { if (!manualSimulation) Tick(Time.deltaTime); }
        public Vector3 Floor(Vector3 p) => new Vector3(p.x, entry.position.y, p.z);
        Vector3 Local(Vector3 p) => Quaternion.Inverse(arenaRotation) * (p - Center);
        public Vector3 ClampToArena(Vector3 p)
        {
            var q = Local(p); q.x = Mathf.Clamp(q.x, -EffectiveSize.x / 2, EffectiveSize.x / 2);
            q.z = Mathf.Clamp(q.z, -EffectiveSize.y / 2, EffectiveSize.y / 2); q.y = 0;
            return Center + arenaRotation * q;
        }
        public bool Contains(Vector3 p, float tolerance = .002f) => (ClampToArena(Floor(p)) - Floor(p)).sqrMagnitude <= tolerance * tolerance;

        public void Tick(float dt)
        {
            if (SceneManager.GetActiveScene().path != "Assets/Scenes/Boss.unity" || head == null) return;
            dt = Mathf.Clamp(dt, 0, .05f);
            flash = Mathf.Max(0, flash - dt); immunity = Mathf.Max(0, immunity - dt);
            if (Phase == BossPhase.Waiting || Phase == BossPhase.Countdown)
            {
                if (Vector3.Distance(Floor(head.position), Floor(entry.position)) > entryRadius)
                { timer = 0; SetPhase(BossPhase.Waiting); Say("STEP INTO THE RING\nRoom-scale dodge / Stand here 3 seconds"); return; }
                Phase = BossPhase.Countdown; timer += dt;
                Say("ROOM-SCALE BOSS\nSide-step in your clear space / " + Mathf.CeilToInt(countdownSeconds - timer));
                if (timer >= countdownSeconds && !BeginBattle()) { timer = 0; Say("MORE CLEAR SPACE NEEDED\nNeed a safe 1.5m Boss spawn"); }
                return;
            }
            if (Phase == BossPhase.Defeated)
            {
                timer += dt; paper.retreat = Mathf.Clamp01(timer / 1.5f);
                Say("BOSS DEFEATED\nThe path is clear"); return;
            }
            Outside = !Contains(head.position, .04f);
            if (Outside) { Say("OUTSIDE THE BATTLE AREA\nPause / Return gently to the outlined area"); dashLine.enabled = false; return; }
            elapsed += dt; timer += dt;
            if (survivalSeconds > 0 && elapsed >= survivalSeconds) { Defeat(); return; }
            var previous = actor.position;
            bool advancedDash = false;
            switch (Phase)
            {
                case BossPhase.Chase:
                    actor.position = ClampToArena(Vector3.MoveTowards(actor.position, Floor(head.position), chaseSpeed * dt));
                    if (timer >= chaseSeconds) { LockedTarget = Floor(head.position); SetPhase(BossPhase.Windup); Cue(.8f); }
                    break;
                case BossPhase.Windup:
                    dashLine.enabled = true; dashLine.SetPosition(0, actor.position + Vector3.up * .025f);
                    dashLine.SetPosition(1, ClampToArena(LockedTarget) + Vector3.up * .025f);
                    if (timer >= windupSeconds)
                    {
                        dashDirection = (LockedTarget - actor.position).normalized; dashTravel = 0; dashHit = false;
                        dashThreat = Vector3.Distance(actor.position, LockedTarget) <= dashDistance + catchRadius;
                        SetPhase(BossPhase.Dash); Cue(1.4f);
                    }
                    break;
                case BossPhase.Dash:
                    advancedDash = true;
                    float step = Mathf.Min(dashSpeed * dt, dashDistance - dashTravel);
                    actor.position = ClampToArena(actor.position + dashDirection * step); dashTravel += step;
                    break;
                case BossPhase.Recovery:
                    if (timer >= recoverySeconds) SetPhase(BossPhase.Chase);
                    break;
            }
            // Sweep the horizontal head test so low frame rates cannot tunnel through a catch.
            float proximity = SegmentDistance(Floor(head.position), previous, actor.position);
            if (Phase == BossPhase.Dash && proximity < catchRadius) dashHit = true;
            if (immunity <= 0 && proximity < catchRadius)
            { Catch(); return; }
            if (advancedDash && Phase == BossPhase.Dash && (dashTravel >= dashDistance - .001f || (actor.position - previous).sqrMagnitude < .000001f))
            {
                if (!dashHit && dashThreat) Dodges++;
                if (dodgesToWin > 0 && Dodges >= dodgesToWin) { Defeat(); return; }
                SetPhase(BossPhase.Recovery);
            }
            Say((Phase == BossPhase.Windup ? "CHARGE! SIDE-STEP" : Phase.ToString().ToUpperInvariant()) +
                "\nChances " + RemainingChances + " / Dodges " + Dodges + "/" + dodgesToWin);
            paper.alert = Phase == BossPhase.Windup || Phase == BossPhase.Dash;
            paper.chasing = Phase == BossPhase.Chase; paper.flash = flash > 0;
        }
        public bool BeginBattle()
        {
            Center = Floor(head.position); arenaRotation = Quaternion.Euler(0, entry.eulerAngles.y, 0);
            EffectiveSize = new Vector2(Mathf.Max(.1f, arenaSize.x), Mathf.Max(.1f, arenaSize.y));
            FitGuardian(); DrawBoundary();
            if (!FindSpawn(out var spawn)) return false;
            actor.position = spawn; elapsed = 0; immunity = .5f; Dodges = 0; RemainingChances = chances;
            paper.retreat = 0; Outside = false;
            LockTranslation(); startRing.enabled = false; SetPhase(BossPhase.Chase); return true;
        }
        bool FindSpawn(out Vector3 spawn)
        {
            spawn = Center; float best = 0;
            // Corners permit >=1.5m separation in a 2.5m room. Prefer the viewer's forward half.
            for (int i = 0; i < 4; i++)
            {
                var p = Center + arenaRotation * new Vector3((i % 2 == 0 ? -1 : 1) * EffectiveSize.x * .49f, 0, (i < 2 ? 1 : -1) * EffectiveSize.y * .49f);
                float distance = Vector3.Distance(p, Floor(head.position));
                float score = distance + Vector3.Dot((p - Center).normalized, Vector3.ProjectOnPlane(head.forward, Vector3.up)) * .02f;
                if (distance >= minimumSpawnDistance && score > best) { spawn = p; best = score; }
            }
            return best > 0;
        }
        void Catch()
        {
            Catches++; RemainingChances--; dashHit = true; immunity = invincibleSeconds; flash = .35f;
            paper.flash = true; Cue(.5f);
            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            { var d = InputDevices.GetDeviceAtXRNode(node); if (d.TryGetHapticCapabilities(out var c) && c.supportsImpulse) d.SendHapticImpulse(0, .55f, .18f); }
            if (RemainingChances <= 0)
            {
                EndBattle(); SetPhase(BossPhase.Waiting); timer = -1; startRing.enabled = true;
                Say("TRY AGAIN\nStand in the start ring / Player stays in place"); return;
            }
            FindSpawn(out var spawn); actor.position = spawn; SetPhase(BossPhase.Recovery);
        }
        public void EndBattle() { RestoreTranslation(); dashLine.enabled = false; paper.alert = false; paper.chasing = false; SetPhase(BossPhase.Waiting); startRing.enabled = true; }
        // The corridor owns movement. Keep the serialized victory event and narrative phase together.
        public void CompleteCorridor()
        {
            if (enabled || Phase == BossPhase.Defeated) return;
            Phase = BossPhase.Defeated;
            onBossDefeated.Invoke();
        }

        void Defeat() { EndBattle(); SetPhase(BossPhase.Defeated); onBossDefeated.Invoke(); }
        void SetPhase(BossPhase phase) { Phase = phase; timer = 0; dashLine.enabled = phase == BossPhase.Windup; }
        void Say(string s) { if (prompt) prompt.text = s; }
        void Cue(float pitch) { if (audioSource && tone) { audioSource.pitch = pitch; audioSource.PlayOneShot(tone); } }
        void LockTranslation()
        {
            if (savedControls.Count != 0) return;
            foreach (var control in translationControls) if (control) { savedControls[control] = control.enabled; control.enabled = false; }
        }
        void RestoreTranslation() { foreach (var p in savedControls) if (p.Key) p.Key.enabled = p.Value; savedControls.Clear(); }
        void OnDisable() { RestoreTranslation(); }
        void OnDestroy() { if (tone) Destroy(tone); }
        static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        { var d = b - a; return Vector3.Distance(p, a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(.000001f, d.sqrMagnitude))); }
        void DrawBoundary()
        {
            boundary.positionCount = 4; boundary.loop = true;
            for (int i = 0; i < 4; i++) boundary.SetPosition(i, Center + arenaRotation * new Vector3((i == 0 || i == 3 ? -1 : 1) * EffectiveSize.x / 2, .018f, (i < 2 ? -1 : 1) * EffectiveSize.y / 2));
        }
        void DrawRing()
        { startRing.positionCount = 64; startRing.loop = true; for (int i = 0; i < 64; i++) { float a = i * Mathf.PI / 32; startRing.SetPosition(i, Floor(entry.position) + new Vector3(Mathf.Cos(a) * entryRadius, .02f, Mathf.Sin(a) * entryRadius)); } }
        void FitGuardian()
        {
            UsingGuardian = false; SubsystemManager.GetSubsystems(subsystems);
            foreach (var system in subsystems)
            {
                boundaryPoints.Clear(); if (!system.running || !system.TryGetBoundaryPoints(boundaryPoints) || boundaryPoints.Count < 3) continue;
                polygon.Clear();
                foreach (var p in boundaryPoints) { var w = origin.CameraFloorOffsetObject.transform.TransformPoint(p); var q = Local(w); polygon.Add(new Vector2(q.x, q.z)); }
                UsingGuardian = true;
                // Uniformly shrink a centered rectangle; edge intersections also reject concave notches.
                var size = EffectiveSize;
                for (float scale = 1; scale >= .01f; scale -= .01f)
                {
                    var half = size * (scale * .5f) + Vector2.one * .1f;
                    var corners = new[] { new Vector2(-half.x,-half.y), new Vector2(half.x,-half.y),new Vector2(half.x,half.y),new Vector2(-half.x,half.y) };
                    bool inside = true;
                    for (int i = 0; i < 4; i++)
                    {
                        if (!InPolygon(corners[i])) { inside = false; break; }
                        for (int j = 0; j < polygon.Count; j++) if (Intersects(corners[i], corners[(i+1)%4], polygon[j], polygon[(j+1)%polygon.Count])) inside = false;
                    }
                    if (inside) { EffectiveSize = size * scale; return; }
                }
                EffectiveSize = Vector2.zero; return;
            }
        }
        bool InPolygon(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            { var a = polygon[i]; var b = polygon[j]; if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x) inside = !inside; }
            return inside;
        }
        static float Cross(Vector2 a, Vector2 b) => a.x*b.y-a.y*b.x;
        static bool Intersects(Vector2 a, Vector2 b, Vector2 c, Vector2 d) => Cross(b-a,c-a)*Cross(b-a,d-a) <= 0 && Cross(d-c,a-c)*Cross(d-c,b-c) <= 0;
    }
}
