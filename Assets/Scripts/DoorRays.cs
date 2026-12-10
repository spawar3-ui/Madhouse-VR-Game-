using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Shafts of golden light pouring out of a doorway for a few seconds.
// Put on an empty object at the doorway, its blue Z arrow pointing OUT of the room.
// Built and placed by Tools > Madhouse > Connect Doors To Tea Party; TeaPartyQuest calls Play().
public class DoorRays : MonoBehaviour
{
    public float duration = 4f;
    public float length = 12f;          // how far the rays reach out of the room
    public float radius = 1.5f;         // about half the doorway's width
    public Mesh beamMesh;               // Assets/Magic Trail/BeamCylinder.asset
    public Material rayMaterial;        // Assets/Magic Trail/BeamRays.mat
    public Material sparkleMaterial;    // Assets/Magic Trail/MagicTrail.mat
    public Color lightColor = new Color(1f, 0.85f, 0.55f);
    public float lightCandela = 4000f;
    public float spin = 12f;

    Transform[] shafts;
    float[] shaftScale = { 1f, 0.75f, 0.5f };
    Light glow;
    ParticleSystem motes;
    GameObject root;

    void Awake() { Build(); root.SetActive(false); }

    public void Play(float delay = 0f) { StartCoroutine(Run(delay)); }

    IEnumerator Run(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        root.SetActive(true);
        if (motes != null) motes.Play();

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            // ease in over 0.6 s, hold, ease out over the last 1.2 s
            float e = Mathf.Min(Mathf.SmoothStep(0f, 1f, t / 0.6f), Mathf.SmoothStep(0f, 1f, (duration - t) / 1.2f));
            for (int i = 0; i < shafts.Length; i++)
            {
                float r = radius * shaftScale[i] * e;
                shafts[i].localScale = new Vector3(r, length * (0.6f + 0.4f * e), r);
                shafts[i].Rotate(0f, spin * (i % 2 == 0 ? 1f : -1.4f) * Time.deltaTime, 0f, Space.Self);
            }
            if (glow != null) glow.intensity = lightCandela * e;
            if (motes != null) { var em = motes.emission; em.rateOverTime = 120f * e; }
            yield return null;
        }
        if (motes != null) motes.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        yield return new WaitForSeconds(1.5f);
        root.SetActive(false);
    }

    void Build()
    {
        root = new GameObject("Rays (runtime)");
        root.transform.SetParent(transform, false);

        shafts = new Transform[shaftScale.Length];
        for (int i = 0; i < shafts.Length; i++)
        {
            var s = new GameObject("Shaft " + i, typeof(MeshFilter), typeof(MeshRenderer));
            s.transform.SetParent(root.transform, false);
            s.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, i * 47f, 0f); // cylinder's up -> forward
            s.GetComponent<MeshFilter>().sharedMesh = beamMesh;
            var mr = s.GetComponent<MeshRenderer>();
            mr.sharedMaterial = rayMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shafts[i] = s.transform;
        }

        var lightGO = new GameObject("Door Glow");
        lightGO.transform.SetParent(root.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 0f, -0.5f);
        lightGO.AddHDLight(LightType.Spot);
        glow = lightGO.GetComponent<Light>();
        glow.color = lightColor;
        glow.spotAngle = 80f;
        glow.innerSpotAngle = 40f;
        glow.range = length * 1.5f;
        glow.intensity = 0f;
        glow.shadows = LightShadows.Soft;

        if (sparkleMaterial != null)
        {
            var pgo = new GameObject("Light Motes");
            pgo.transform.SetParent(root.transform, false);
            motes = pgo.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = 600;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 1.6f, radius * 1.6f, 0.2f);
            var vel = motes.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.8f);
            vel.z = new ParticleSystem.MinMaxCurve(length / 3f, length / 1.5f);
            var r = pgo.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 2f;
            r.sharedMaterial = sparkleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.3f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * length);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
