using UnityEngine;
using UnityEngine.UI;

// 한 구간을 하나의 UI 메시로 그린다. ScrollRect의 마스크를 따르고 입력은 통과시킨다.
[AddComponentMenu("")]
public sealed class MapTrail : RawImage
{
    private const int Segments = 36;
    private readonly Vector2[] points = new Vector2[Segments + 1];
    private readonly float[] lengths = new float[Segments + 1];
    private float uStart, uEnd, width, widthScale;
    private bool flip;

    // 방의 중심을 양 끝점으로 사용한다. 점은 이 오브젝트의 중심 기준으로 보관한다.
    public void Build(Vector2 from, Vector2 to, Texture2D art, int seed,
        float rowHeight, float bend, float baseWidth)
    {
        raycastTarget = false;
        texture = art;
        Vector2 delta = to - from;
        Vector2 center = (from + to) * 0.5f;
        rectTransform.anchorMin = rectTransform.anchorMax = rectTransform.pivot = Vector2.one * 0.5f;
        rectTransform.anchoredPosition = center;

        // 중앙선의 x는 항상 전진한다. 갈림길이 교차하지 않도록 행 간격으로 굽이를 제한한다.
        var random = new System.Random(seed);
        float scale = Mathf.Min(Mathf.Abs(delta.x) * 0.13f, rowHeight * 0.115f);
        float amplitude = scale * Mathf.Clamp01(bend) * Mathf.Lerp(0.69f, 1f, (float)random.NextDouble());
        if (random.Next(2) == 0) amplitude = -amplitude;
        float waves = Mathf.Lerp(1.55f, 2.65f, (float)random.NextDouble());
        float phase = Mathf.Lerp(-0.95f, 0.95f, (float)random.NextDouble());
        float skew = Mathf.Lerp(-0.23f, 0.23f, (float)random.NextDouble());

        // 가장 긴 굽이와 강조 폭까지 포함해서 뷰포트 가장자리에서 길이 먼저 사라지지 않게 한다.
        rectTransform.sizeDelta = new Vector2(Mathf.Abs(delta.x), Mathf.Abs(delta.y) + 2f * scale)
            + Vector2.one * (baseWidth * 1.3f);
        points[0] = -delta * 0.5f;
        lengths[0] = 0f;
        for (int i = 1; i <= Segments; i++)
        {
            float t = i / (float)Segments;
            float envelope = Mathf.Sin(t * Mathf.PI);
            float wave = Mathf.Sin(waves * Mathf.PI * t + phase);
            float offset = amplitude * envelope * (0.8f * wave + skew);
            points[i] = i == Segments ? delta * 0.5f : delta * (t - 0.5f) + Vector2.up * offset;
            lengths[i] = lengths[i - 1] + Vector2.Distance(points[i - 1], points[i]);
        }

        // 구간 길이에 맞게 그림의 일부를 골라 사용하고, 상하와 진행 방향도 구간마다 바꾼다.
        float span = Mathf.Clamp(lengths[Segments] / (16f * baseWidth), 0.35f, 1f);
        float start = (1f - span) * (float)random.NextDouble();
        bool reverse = random.Next(2) == 0;
        uStart = reverse ? start + span : start;
        uEnd = reverse ? start : start + span;
        flip = random.Next(2) == 0;
        widthScale = Mathf.Lerp(0.94f, 1.06f, (float)random.NextDouble());
        width = baseWidth * widthScale;
        SetVerticesDirty();
    }

    // 상태가 바뀌어도 중앙선과 돌, 풀의 배치는 그대로 둔다.
    public void SetStyle(Color tint, float newWidth)
    {
        color = tint;
        newWidth *= widthScale;
        if (Mathf.Approximately(width, newWidth)) return;
        width = newWidth;
        SetVerticesDirty();
    }

    // 실제 그린 선분의 누적 거리를 사용해서 급한 굽이에서도 걸음이 빨라지지 않게 한다.
    public Vector2 PointAt(float progress)
    {
        float distance = lengths[Segments] * Mathf.Clamp01(progress);
        int i = 1;
        while (i < Segments && lengths[i] < distance) i++;
        float t = Mathf.InverseLerp(lengths[i - 1], lengths[i], distance);
        return rectTransform.anchoredPosition + Vector2.Lerp(points[i - 1], points[i], t);
    }

    // 진행 방향과 직각으로 양쪽 가장자리를 만들고 흙길 텍스처를 연속해서 입힌다.
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float total = lengths[Segments];
        if (total <= 0f) return;
        Color32 tint = color;
        for (int i = 0; i <= Segments; i++)
        {
            Vector2 tangent = points[Mathf.Min(i + 1, Segments)] - points[Mathf.Max(0, i - 1)];
            Vector2 side = Vector2.Perpendicular(tangent.normalized) * (width * 0.5f);
            float u = Mathf.Lerp(uStart, uEnd, lengths[i] / total);
            vh.AddVert(points[i] - side, tint, new Vector2(u, flip ? 1f : 0f));
            vh.AddVert(points[i] + side, tint, new Vector2(u, flip ? 0f : 1f));
            if (i == 0) continue;
            int k = 2 * (i - 1);
            vh.AddTriangle(k, k + 1, k + 3);
            vh.AddTriangle(k, k + 3, k + 2);
        }
    }
}
