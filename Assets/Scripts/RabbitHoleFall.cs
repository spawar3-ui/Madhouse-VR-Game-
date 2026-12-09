using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Put this on a trigger collider at the rabbit hole.
// When Alice walks in (after the rabbit), she tips over the edge and takes a
// long, dramatic tumble: spinning, wind rushing, streaks flying past, clocks and
// teacups floating by, then a hard landing at Landing Point.
[RequireComponent(typeof(Collider))]
public class RabbitHoleFall : MonoBehaviour
{
    [Header("Where Alice lands")]
    [Tooltip("Empty object on the floor at the bottom of the hole.")]
    public Transform landingPoint;
    [Tooltip("While Alice is standing at the edge, she only tips in once this rabbit has jumped in. If she's already falling she always gets the dramatic fall.")]
    public RabbitGuide rabbit;
    public bool waitForRabbit = true;

    [Header("Fall")]
    public float tipOverTime = 0.9f;
    public float fallDuration = 7f;
    [Tooltip("How far down she is (0-1) over the fall time (0-1). Default: slow start, floaty middle, fast end.")]
    public AnimationCurve fallCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.2f, 0.1f), new Keyframe(0.8f, 0.62f), new Keyframe(1f, 1f));
    public float spiralRadius = 1.5f;
    [Tooltip("How many full turns Alice spins while falling.")]
    public float spinTurns = 1.5f;
    public float maxRoll = 25f;

    [Header("Camera")]
    public float fovBoost = 30f;
    public float shakeDegrees = 2.5f;

    [Header("Floating objects")]
    public GameObject[] floatingProps;
    public int propCount = 18;
    public Vector2 propSize = new Vector2(0.5f, 1.8f);
    public Vector2 propDistance = new Vector2(2f, 5f);

    [Header("Speed streaks")]
    public Material streakMaterial;
    public float streakRate = 220f;

    [Header("Sounds")]
    public AudioClip windLoop;
    [Range(0f, 1f)] public float windVolume = 0.8f;
    [Tooltip("Optional gasp/scream when she tips over the edge.")]
    public AudioClip tipOverClip;
    public AudioClip thudClip;
    public AudioClip landingClip;
    [Range(0f, 1f)] public float landingVolume = 1f;

    [Header("Landing")]
    public float landingDip = 0.5f;
    public float landingPitch = 14f;
    public float landingTime = 0.8f;

    bool used;

    // True once Alice has started falling (TunnelBeam uses this to fade out).
    public bool HasStarted => used;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used) return;
        var pc = other.GetComponent<PlayerController>();
        if (pc == null) pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;
        // Standing at the edge before the rabbit has gone in: wait.
        // But if she's already dropping into the hole, always take over so the fall is dramatic.
        var cc = pc.GetComponent<CharacterController>();
        bool alreadyFalling = cc != null && !cc.isGrounded && cc.velocity.y < -1f;
        if (waitForRabbit && rabbit != null && !rabbit.HasEnteredTunnel && !alreadyFalling) return;
        Debug.Log("[RabbitHoleFall] Alice falls down the rabbit hole!", this);

        used = true;
        StartCoroutine(Fall(pc));
    }

    // Also catches the player if they're already standing in the trigger when the rabbit jumps in
    void OnTriggerStay(Collider other)
    {
        OnTriggerEnter(other);
    }

    IEnumerator Fall(PlayerController pc)
    {
        Transform player = pc.transform;
        var cc = player.GetComponent<CharacterController>();
        Transform cam = pc.cameraTransform;
        if (cam == null) { var c = player.GetComponentInChildren<Camera>(); if (c != null) cam = c.transform; }
        Camera camera = cam != null ? cam.GetComponent<Camera>() : null;

        pc.enabled = false;
        if (cc != null) cc.enabled = false;

        float baseFov = camera != null ? camera.fieldOfView : 60f;
        Vector3 camBasePos = cam != null ? cam.localPosition : Vector3.zero;
        Quaternion camStartRot = cam != null ? cam.localRotation : Quaternion.identity;
        float feetOffset = cc != null ? -(cc.center.y - cc.height * 0.5f) * player.lossyScale.y : 0f;

        Vector3 start = player.position;
        Vector3 holeTop = new Vector3(transform.position.x, start.y + 0.4f, transform.position.z);
        Vector3 end = landingPoint != null
            ? landingPoint.position + Vector3.up * feetOffset
            : start + Vector3.down * 70f;

        float startYaw = player.eulerAngles.y;
        float endYaw = landingPoint != null ? landingPoint.eulerAngles.y : startYaw;
        float totalSpin = spinTurns * 360f + Mathf.DeltaAngle(startYaw + spinTurns * 360f, endYaw);

        AudioSource wind = player.gameObject.AddComponent<AudioSource>();
        wind.clip = windLoop; wind.loop = true; wind.spatialBlend = 0f; wind.volume = 0f;
        if (windLoop != null) wind.Play();

        var props = SpawnProps(holeTop, end);
        ParticleSystem streaks = CreateStreaks(player);
        var streakEmission = streaks != null ? streaks.emission : default;

        // 1. Tip over the edge, looking down into the dark
        if (tipOverClip != null) PlayOneShot2D(tipOverClip, 1f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, tipOverTime))
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            player.position = Vector3.Lerp(start, holeTop, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.3f;
            if (cam != null) cam.localRotation = Quaternion.Slerp(camStartRot, Quaternion.Euler(75f, 0f, 0f), e);
            if (camera != null) camera.fieldOfView = baseFov - 6f * e;
            wind.volume = windVolume * 0.25f * e;
            SpinProps(props);
            yield return null;
        }

        // 2. The fall
        float prevP = 0f;
        float avgRate = 1f;   // the curve rises 1 over the fall; its slope is ~2 at the fastest
        for (float t = 0f; t < 1f;)
        {
            float dt = Time.deltaTime;
            t = Mathf.Min(1f, t + dt / fallDuration);
            float p = fallCurve.Evaluate(t);
            float slope = dt > 0f ? (p - prevP) / (dt / fallDuration) : 0f;
            prevP = p;
            float speed01 = Mathf.Clamp01(slope / (2f * avgRate));

            float h = Mathf.SmoothStep(0f, 1f, p);
            Vector3 pos = new Vector3(Mathf.Lerp(holeTop.x, end.x, h), Mathf.Lerp(holeTop.y, end.y, p), Mathf.Lerp(holeTop.z, end.z, h));
            float ang = t * spinTurns * Mathf.PI * 2f;
            pos += new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (spiralRadius * Mathf.Sin(Mathf.PI * t));
            player.position = pos;
            player.rotation = Quaternion.Euler(0f, startYaw + totalSpin * Mathf.SmoothStep(0f, 1f, t), 0f);

            if (cam != null)
            {
                float pitch = Mathf.Lerp(75f, 15f, Mathf.SmoothStep(0f, 1f, t / 0.35f));
                if (t > 0.85f) pitch = Mathf.Lerp(15f, 65f, Mathf.SmoothStep(0f, 1f, (t - 0.85f) / 0.15f));
                float roll = Mathf.Sin(t * Mathf.PI * 3f) * maxRoll * (0.3f + 0.7f * speed01);
                float n = Time.time * 25f;
                Vector3 shake = new Vector3(Mathf.PerlinNoise(n, 0f) - 0.5f, Mathf.PerlinNoise(0f, n) - 0.5f, Mathf.PerlinNoise(n, n) - 0.5f)
                                * (2f * shakeDegrees * speed01);
                cam.localRotation = Quaternion.Euler(pitch + shake.x, shake.y, roll + shake.z);
                cam.localPosition = camBasePos;
            }
            if (camera != null) camera.fieldOfView = baseFov + fovBoost * speed01;
            wind.volume = windVolume * Mathf.Lerp(0.3f, 1f, speed01);
            wind.pitch = Mathf.Lerp(0.8f, 1.35f, speed01);
            if (streaks != null) streakEmission.rateOverTime = streakRate * Mathf.Lerp(0.15f, 1f, speed01);
            SpinProps(props);
            yield return null;
        }

        // 3. Landing
        player.position = end;
        player.rotation = Quaternion.Euler(0f, endYaw, 0f);
        if (streaks != null) Destroy(streaks.gameObject);
        Destroy(wind);
        foreach (var pr in props) if (pr.go != null) Destroy(pr.go);
        if (thudClip != null) PlayOneShot2D(thudClip, landingVolume);
        if (landingClip != null) PlayOneShot2D(landingClip, landingVolume);
        if (cc != null) cc.enabled = true;

        float scaleY = Mathf.Max(0.0001f, player.lossyScale.y);
        float roll0 = Random.Range(-6f, 6f);
        for (float d = 0f; d < landingTime; d += Time.deltaTime)
        {
            float k = d / landingTime;
            float hit = d < 0.06f ? 1f : Mathf.Exp(-7f * (d - 0.06f));
            float n = Time.time * 60f;
            float rattle = (Mathf.PerlinNoise(n, 3f) - 0.5f) * 2f * hit;
            if (cam != null)
            {
                cam.localPosition = camBasePos + Vector3.down * (landingDip * hit / scaleY) + Vector3.right * (0.03f * rattle);
                cam.localRotation = Quaternion.Euler(Mathf.Lerp(65f, 0f, Mathf.SmoothStep(0f, 1f, k)) + landingPitch * hit,
                                                     0f, roll0 * hit + rattle);
            }
            if (camera != null) camera.fieldOfView = baseFov - 8f * hit;
            yield return null;
        }

        if (cam != null) { cam.localPosition = camBasePos; cam.localRotation = Quaternion.identity; }
        if (camera != null) camera.fieldOfView = baseFov;
        pc.SetLookPitch(0f);
        pc.ResetVerticalVelocity();
        pc.enabled = true;
    }

    // ---------- floating props ----------

    struct Prop { public GameObject go; public Vector3 axis; public float speed; }

    List<Prop> SpawnProps(Vector3 top, Vector3 bottom)
    {
        var list = new List<Prop>();
        if (floatingProps == null || floatingProps.Length == 0) return list;

        for (int i = 0; i < propCount; i++)
        {
            var prefab = floatingProps[Random.Range(0, floatingProps.Length)];
            if (prefab == null) continue;

            float f = Mathf.Lerp(0.08f, 0.92f, (i + Random.value) / propCount);
            float h = Mathf.SmoothStep(0f, 1f, f);
            Vector3 centre = new Vector3(Mathf.Lerp(top.x, bottom.x, h), Mathf.Lerp(top.y, bottom.y, f), Mathf.Lerp(top.z, bottom.z, h));
            Vector2 off = Random.insideUnitCircle.normalized * Random.Range(propDistance.x, propDistance.y);

            var go = Instantiate(prefab, centre + new Vector3(off.x, 0f, off.y), Random.rotation);
            foreach (var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>()) Destroy(mb);

            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                float biggest = Mathf.Max(b.size.x, b.size.y, b.size.z);
                if (biggest > 0.0001f) go.transform.localScale *= Random.Range(propSize.x, propSize.y) / biggest;
            }

            list.Add(new Prop { go = go, axis = Random.onUnitSphere, speed = Random.Range(15f, 60f) });
        }
        return list;
    }

    void SpinProps(List<Prop> props)
    {
        foreach (var p in props)
            if (p.go != null) p.go.transform.Rotate(p.axis, p.speed * Time.deltaTime, Space.World);
    }

    // ---------- speed streaks ----------

    ParticleSystem CreateStreaks(Transform player)
    {
        if (streakMaterial == null) return null;

        var go = new GameObject("Fall Streaks");
        go.transform.SetParent(player, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = 0.6f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 600;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.radius = 4f;
        shape.radiusThickness = 1f;
        shape.position = new Vector3(0f, -12f, 0f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(25f, 38f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.08f;
        r.lengthScale = 2f;
        r.sharedMaterial = streakMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        ps.Play();
        return ps;
    }

    static void PlayOneShot2D(AudioClip clip, float volume)
    {
        var temp = new GameObject("FallSound");
        var s = temp.AddComponent<AudioSource>();
        s.spatialBlend = 0f;
        s.PlayOneShot(clip, volume);
        Destroy(temp, clip.length + 0.1f);
    }

    void OnDrawGizmos()
    {
        if (landingPoint == null) return;
        Gizmos.color = new Color(1f, 0.6f, 0.1f);
        Gizmos.DrawLine(transform.position, landingPoint.position);
        Gizmos.DrawWireSphere(landingPoint.position, 0.6f);
    }
}
