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

    private void Awake()
    {
        // Inspector에서 배치한 위치를 숫자의 출발점으로 기억한다.
        label = GetComponent<TextMeshProUGUI>();
        rect = label.rectTransform;
        startPosition = rect.anchoredPosition;

        // 피해를 받기 전에는 글자를 숨기고 마우스 클릭을 통과시킨다.
        label.raycastTarget = false;
        label.enabled = false;
    }

    public void ShowDamage(int amount)
    {
        if (amount <= 0)
            return;

        // 숫자가 떠 있는 도중 다시 맞으면 새 피해를 시작 위치에서 표시한다.
        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        rect.anchoredPosition = startPosition;
        label.text = $"-{amount}";
        label.alpha = 1f;
        label.enabled = true;

        animationRoutine = StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        float elapsed = 0f;

        // 숫자를 위로 이동시키고 후반부에 서서히 투명하게 만든다.
        while (elapsed < duration)
        {
            float progress = elapsed / duration;

            rect.anchoredPosition =
                startPosition + Vector2.up * (riseDistance * progress);

            label.alpha = 1f - Mathf.InverseLerp(0.5f, 1f, progress);

            yield return null;
            elapsed += Time.deltaTime;
        }

        // 다음 피해를 표시할 수 있도록 처음 상태로 돌린다.
        label.enabled = false;
        rect.anchoredPosition = startPosition;
        animationRoutine = null;
    }
}