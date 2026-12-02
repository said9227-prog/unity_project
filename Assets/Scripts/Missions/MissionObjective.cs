using UnityEngine;

namespace TankCommander
{
    /// <summary>A single counted mission goal.</summary>
    [System.Serializable]
    public class MissionObjective
    {
        public string id;
        public string description;
        public int required;
        public int progress;

        public bool Complete { get { return progress >= required; } }
        public string Label { get { return description + " (" + progress + "/" + required + ")"; } }

        public MissionObjective(string objectiveId, string text, int requiredCount)
        {
            id = objectiveId;
            description = text;
            required = requiredCount;
            progress = 0;
        }

        public void Advance()
        {
            if (progress < required) progress++;
        }
    }

    /// <summary>World-space beacon marking the extraction point. Dim until the enemies are destroyed.</summary>
    public class MissionMarker : MonoBehaviour
    {
        Transform ring, beam;
        Material material;
        bool active;

        public static MissionMarker Create(Vector3 position, float radius)
        {
            var go = new GameObject("ObjectiveMarker");
            go.transform.position = position;
            var m = go.AddComponent<MissionMarker>();
            m.Build(radius);
            return m;
        }

        void Build(float radius)
        {
            material = new Material(ExplosionController.ParticleMaterial);
            material.SetTexture("_BaseMap", null);
            material.mainTexture = null;

            ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            ring.name = "Ring";
            Destroy(ring.GetComponent<Collider>());
            ring.SetParent(transform, false);
            ring.localPosition = new Vector3(0f, 0.1f, 0f);
            ring.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);
            ring.GetComponent<Renderer>().sharedMaterial = material;
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            beam.name = "Beam";
            Destroy(beam.GetComponent<Collider>());
            beam.SetParent(transform, false);
            beam.localPosition = new Vector3(0f, 20f, 0f);
            beam.localScale = new Vector3(3f, 20f, 3f);
            beam.GetComponent<Renderer>().sharedMaterial = material;
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            SetActive(false);
        }

        public void SetActive(bool isActive)
        {
            active = isActive;
            Color c = isActive ? new Color(0.2f, 1f, 0.35f, 0.35f) : new Color(0.7f, 0.7f, 0.7f, 0.12f);
            material.SetColor("_BaseColor", c);
            material.SetColor("_Color", c);
            beam.gameObject.SetActive(isActive);
        }

        void Update()
        {
            if (!active || ring == null) return;
            float pulse = 1f + 0.04f * Mathf.Sin(Time.time * 4f);
            ring.localScale = new Vector3(ring.localScale.x, 0.04f, ring.localScale.z) * 1f;
            beam.localScale = new Vector3(3f * pulse, 20f, 3f * pulse);
        }
    }
}
