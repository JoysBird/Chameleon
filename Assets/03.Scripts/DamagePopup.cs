using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class DamagePopup : MonoBehaviour
{
    // 숫자가 보이는 시간과 위로 떠오르는 거리를 조절한다.
    [Header("피해 숫자 연출")]
    [SerializeField, Min(0.1f)] private float duration = 0.65f;
    [SerializeField, Min(0f)] private float riseDistance = 45f;

    private TextMeshProUGUI label;
    private RectTransform rect;
    private Vector2 startPosition;
    private Coroutine animationRoutine;
    private Vector3 baseScale;
    private Color baseColor;

    private void Awake()
    {
        // Inspector에서 배치한 위치를 숫자의 출발점으로 기억한다.
        label = GetComponent<TextMeshProUGUI>();
        rect = label.rectTransform;
        startPosition = rect.anchoredPosition;
        baseScale = rect.localScale;
        baseColor = label.color;

        // 피해를 받기 전에는 글자를 숨기고 마우스 클릭을 통과시킨다.
        label.raycastTarget = false;
        label.enabled = false;
    }

    public void ShowDamage(int amount) => ShowDamage(amount, false);

    public void ShowDamage(int amount, bool critical)
    {
        if (amount <= 0)
            return;

        // 숫자가 떠 있는 도중 다시 맞으면 새 피해를 시작 위치에서 표시한다.
        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        rect.anchoredPosition = startPosition;
        label.text = critical ? $"-{amount}!" : $"-{amount}";
        // 강한 피해에는 따뜻한 금색과 더 큰 숫자를 사용한다.
        var battle = BattleTurnManager.Instance;
        bool heavy = critical || amount >= (battle ? battle.heavyDamage : 10);
        label.color = heavy ? new Color32(255, 195, 69, 255) : new Color32(255, 245, 231, 255);
        label.alpha = 1f;
        label.enabled = true;

        animationRoutine = StartCoroutine(Animate(heavy));
    }

    private IEnumerator Animate(bool heavy)
    {
        float elapsed = 0f;

        // 숫자를 위로 이동시키고 후반부에 서서히 투명하게 만든다.
        while (elapsed < duration)
        {
            float progress = elapsed / duration;

            // 처음에 크게 튀어 오른 뒤 크기를 줄이고 위쪽으로 감속 이동한다.
            float pulse = 1f - Mathf.SmoothStep(0f, 1f, progress / 0.29f);
            rect.localScale = baseScale * ((heavy ? 1.25f : 1.04f) + (heavy ? 0.72f : 0.49f) * pulse);
            float travel = 1f - (1f - progress) * (1f - progress);
            rect.anchoredPosition = startPosition + Vector2.up * (riseDistance * travel);

            label.alpha = 1f - Mathf.InverseLerp(0.5f, 1f, progress);

            yield return null;
            elapsed += Time.deltaTime;
        }

        // 다음 피해를 표시할 수 있도록 처음 상태로 돌린다.
        ResetLabel();
    }

    // 전투가 중간에 닫혀도 숫자와 확대 상태가 남지 않게 한다.
    private void OnDisable()
    {
        if (animationRoutine != null) StopCoroutine(animationRoutine);
        if (label) ResetLabel();
    }

    private void ResetLabel()
    {
        label.enabled = false;
        label.color = baseColor;
        rect.localScale = baseScale;
        rect.anchoredPosition = startPosition;
        animationRoutine = null;
    }
}
