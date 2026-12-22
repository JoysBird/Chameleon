using System.Collections;
using UnityEngine;

// 전투 관리자가 자동 생성한다. 공격 자세와 화면 흔들림은 전투 시간에만 적용한다.
public sealed class BattleImpact : MonoBehaviour
{
    private Transform attacker, cameraRoot;
    private Vector3 origin, forward, kick;
    private SpriteRenderer body;
    private Color original;
    private readonly SpriteRenderer[] sparks = new SpriteRenderer[13];
    private Sprite shard;
    private Texture2D texture;
    private AudioSource source;
    private AudioClip swing, hit, smash, guard;

    // 전투 시작 시 한 번만 이펙트와 소리를 만들고 매 공격에서 재사용한다.
    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        if (AudioSettings.outputSampleRate > 0)
        {
            swing = MakeSound(0);
            hit = MakeSound(1);
            smash = MakeSound(2);
            guard = MakeSound(3);
        }

        // 끝이 뾰족한 빛 조각을 만들어 외부 이미지 없이 사용한다.
        texture = new Texture2D(64, 8, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 64; x++)
        for (int y = 0; y < 8; y++)
        {
            float edge = Mathf.Abs(x - 31.5f) / 32f + Mathf.Abs(y - 3.5f) / 4f;
            texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - edge) * 5)));
        }
        texture.Apply(false, false);
        shard = Sprite.Create(texture, new Rect(0, 0, 64, 8), Vector2.one * 0.5f, 64f, 0, SpriteMeshType.FullRect);
        for (int i = 0; i < sparks.Length; i++)
        {
            var part = new GameObject("Impact " + i).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = shard;
            part.enabled = false;
            sparks[i] = part;
        }
    }

    // 짧은 바람 소리, 타격음, 강타음, 금속음을 합성한다. 전투 난수에는 영향을 주지 않는다.
    private static AudioClip MakeSound(int kind)
    {
        const int rate = 24000;
        float length = kind == 0 ? 0.13f : kind == 2 ? 0.32f : 0.21f;
        var samples = new float[(int)(length * rate)];
        var rng = new System.Random(170 + kind);
        float noise = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float p = t / length;
            float raw = (float)rng.NextDouble() * 2 - 1;
            noise += (raw - noise) * 0.29f;
            float phase = 2f * Mathf.PI * t;
            float value;
            if (kind == 0)
                value = noise * Mathf.Sin(p * Mathf.PI) * 0.6f;
            else if (kind == 3)
                value = (Mathf.Sin(phase * 880) + 0.55f * Mathf.Sin(phase * 1437)) * 0.32f * Mathf.Exp(-19 * t);
            else
            {
                float pitch = kind == 2 ? 73f : 114f;
                float thump = Mathf.Sin(phase * pitch + 8f * (1f - Mathf.Exp(-95 * t)));
                value = 0.65f * thump * Mathf.Exp(-5 * p) + raw * 0.47f * Mathf.Exp(-125 * t)
                      + noise * 0.7f * Mathf.Exp(-26 * t);
            }
            samples[i] = Mathf.Clamp(value, -1f, 1f) * Mathf.Clamp01((1f - p) * 20);
        }
        AudioClip clip = AudioClip.Create("Impact" + kind, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 공격 방향으로 짧게 도약하기 전에 살짝 몸을 뒤로 뺀다.
    public IEnumerator Approach(Transform actor, Transform target, float distance, float volume)
    {
        attacker = actor;
        origin = actor.position;
        float gap = target.position.x - origin.x;
        forward = Vector3.right * Mathf.Sign(gap) * Mathf.Min(distance, Mathf.Abs(gap) * 0.25f);
        if (swing && volume > 0) source.PlayOneShot(swing, volume);
        for (float t = 0; t < 0.14f; t += Time.deltaTime)
        {
            if (!actor) yield break;
            float u = Mathf.Clamp01((t - 0.05f) / 0.09f);
            float offset = t < 0.05f ? -0.2f * t / 0.05f : -0.2f + 1.2f * u * u;
            actor.position = origin + forward * offset;
            yield return null;
        }
        if (actor) actor.position = origin + forward;
    }

    // 몸통 중심의 주요 스프라이트를 찾아 피격 색과 불꽃 위치를 맞춘다.
    private static SpriteRenderer FindBody(Transform target)
    {
        SpriteRenderer best = null;
        foreach (var part in target.GetComponentsInChildren<SpriteRenderer>())
            if (part.enabled && part.sprite && (!best || part.bounds.size.sqrMagnitude > best.bounds.size.sqrMagnitude))
                best = part;
        return best;
    }

    // 타격 순간 공격자만 잠깐 멈추고 타격선과 파편은 계속 움직인다.
    public IEnumerator React(Transform target, bool mine, int damage, bool heavy,
        bool buff, float strength, float volume)
    {
        if (!target) { ResetPose(); yield break; }
        bool landed = damage > 0;
        Color tint = landed ? new Color(1f, 0.28f, 0.16f) :
            buff ? new Color(0.48f, 1f, 0.6f) : new Color(0.28f, 0.83f, 1f);
        var clip = !landed ? guard : heavy ? smash : hit;
        if (clip && volume > 0) source.PlayOneShot(clip, volume);
        body = FindBody(target);
        if (body) original = body.color;
        Vector3 center = body ? body.bounds.center : target.position;
        float size = body ? Mathf.Clamp(body.bounds.size.y * 0.44f, 0.7f, 2f) : 1.25f;
        if (heavy) size *= 1.28f;
        var cam = Camera.main;
        cameraRoot = cam && cam.orthographic && landed ? cam.transform : null;
        int count = heavy ? 13 : 9;
        for (int i = 0; i < count; i++)
        {
            sparks[i].gameObject.layer = body ? body.gameObject.layer : target.gameObject.layer;
            sparks[i].sortingLayerID = body ? body.sortingLayerID : 0;
            sparks[i].sortingOrder = body ? Mathf.Min(32767, body.sortingOrder + 8) : 100;
            sparks[i].enabled = true;
        }

        // 30 FPS에서도 충돌 프레임을 먼저 보여준 다음 원위치로 돌아온다.
        float hold = heavy ? 0.085f : 0.05f;
        float duration = heavy ? 0.32f : 0.25f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float u = t / duration;
            float fade = (1 - u) * (1 - u);
            if (attacker)
                attacker.position = origin + forward * (1f - Mathf.SmoothStep(0, 1, (t - hold) / 0.15f));
            if (body)
            {
                Color flash = tint;
                flash.a = original.a;
                body.color = Color.Lerp(original, flash, 0.9f * Mathf.Clamp01(1 - t / 0.15f));
            }
            if (cameraRoot)
            {
                Vector3 next = new Vector3((mine ? 1 : -1) * Mathf.Cos(32 * u), 0.5f * Mathf.Sin(24 * u), 0)
                    * (strength * (heavy ? 1.6f : 0.65f) * fade);
                cameraRoot.position += next - kick;
                kick = next;
            }
            // 중앙의 긴 참격과 바깥으로 튀는 불꽃은 피격 방향에 맞춰 반전한다.
            for (int i = 0; i < count; i++)
            {
                bool slash = i == 0;
                float angle = slash ? (landed ? (mine ? 38 : 142) : 90) : i * 360f / (count - 1) + 11;
                var rotation = Quaternion.Euler(0, 0, angle);
                var part = sparks[i];
                float radius = slash ? 0 : size * (0.13f + (1 - fade) * (0.55f + 0.16f * (i % 4)));
                part.transform.SetPositionAndRotation(center + rotation * Vector3.right * radius, rotation);
                part.transform.localScale = new Vector3(size * (slash ? 2.2f : 0.63f) * (1 - u),
                    size * (slash ? 1.45f : 0.48f) * fade, 1);
                Color light = Color.Lerp(Color.white, tint, Mathf.Clamp01(4 * u + (slash ? 0 : 0.3f)));
                light.a = 1f - u;
                part.color = light;
            }
            yield return null;
        }
        ResetPose();
    }

    // 씬 전환이나 비활성화 시에도 좌표와 색이 남지 않도록 복구한다.
    public void ResetPose()
    {
        if (attacker) attacker.position = origin;
        if (body) body.color = original;
        if (cameraRoot) cameraRoot.position -= kick;
        kick = Vector3.zero;
        cameraRoot = attacker = null;
        body = null;
        foreach (var spark in sparks) if (spark) spark.enabled = false;
    }

    private void OnDisable() => ResetPose();

    // 실행 중 만든 리소스를 전투 종료와 함께 정리한다.
    private void OnDestroy()
    {
        if (shard) Destroy(shard);
        if (texture) Destroy(texture);
        foreach (var clip in new[] { swing, hit, smash, guard }) if (clip) Destroy(clip);
    }
}
