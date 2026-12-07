using System.Collections.Generic;
using UnityEngine;

namespace LightGarden
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LightZone : MonoBehaviour
    {
        public Transform trackedHead;
        public Light[] zoneLights;
        public Renderer[] lampDiffusers;
        public Material litMaterial;
        public Material unlitMaterial;
        public TextMesh statusLabel;
        public float fadeSeconds = 0.45f;
        public bool IsOccupied { get; private set; }
        public int EntryCount { get; private set; }
        public int ExitCount { get; private set; }
        public readonly List<string> transitions = new List<string>();
        readonly HashSet<Collider> occupants = new HashSet<Collider>();
        BoxCollider volume;
        float[] intensities;
        float blend;

        void Awake()
        {
            volume = GetComponent<BoxCollider>();
            volume.isTrigger = true;
            intensities = new float[zoneLights.Length];
            for (int i = 0; i < zoneLights.Length; i++)
            {
                intensities[i] = zoneLights[i].intensity;
                zoneLights[i].intensity = 0;
                zoneLights[i].enabled = false;
            }
            UpdateSign();
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<ZoneVisitor>() != null) occupants.Add(other);
        }

        void OnTriggerExit(Collider other) { occupants.Remove(other); }

        void Update()
        {
            occupants.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
            // Tracking the XR head also handles teleportation and room-scale movement,
            // without depending on hand colliders or a particular XR rig configuration.
            bool headInside = false;
            if (trackedHead != null && trackedHead.gameObject.activeInHierarchy)
            {
                Vector3 point = transform.InverseTransformPoint(trackedHead.position) - volume.center;
                Vector3 half = volume.size * 0.5f;
                headInside = Mathf.Abs(point.x) <= half.x && Mathf.Abs(point.y) <= half.y && Mathf.Abs(point.z) <= half.z;
            }
            bool occupied = headInside || occupants.Count > 0;
            if (occupied != IsOccupied)
            {
                IsOccupied = occupied;
                if (occupied) EntryCount++; else ExitCount++;
                string message = $"{Time.time:F2}s: {(occupied ? "ENTER / LIGHTS ON" : "EXIT / LIGHTS OFF")}";
                transitions.Add(message);
                Debug.Log("[LightGarden] " + message);
                UpdateSign();
            }
            blend = Mathf.MoveTowards(blend, occupied ? 1 : 0, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
            for (int i = 0; i < zoneLights.Length; i++)
            {
                if (zoneLights[i] == null) continue;
                zoneLights[i].enabled = blend > 0;
                zoneLights[i].intensity = intensities[i] * blend;
            }
        }

        void UpdateSign()
        {
            if (statusLabel != null)
            {
                statusLabel.text = IsOccupied ? "OCCUPIED  /  LIGHTS ON" : "VACANT  /  LIGHTS OFF";
                statusLabel.color = IsOccupied ? new Color(1, 0.74f, 0.32f) : new Color(0.42f, 0.76f, 0.78f);
            }
            foreach (var diffuser in lampDiffusers)
                if (diffuser != null) diffuser.sharedMaterial = IsOccupied ? litMaterial : unlitMaterial;
        }

        void OnDisable()
        {
            occupants.Clear();
            if (zoneLights != null) foreach (var light in zoneLights) if (light != null) light.enabled = false;
        }

        void OnDrawGizmosSelected()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(1, 0.7f, 0.2f, 0.7f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
