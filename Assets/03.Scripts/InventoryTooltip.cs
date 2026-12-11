using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryTooltip : MonoBehaviour
{
    // 인벤토리 위에 배치할 패널과 패널 안의 아이콘, 설명을 연결한다.
    [Header("툴팁 UI")]
    [SerializeField] private RectTransform tooltipPanel;
    [SerializeField] private Image tooltipIcon;
    [SerializeField] private TMP_Text tooltipDescription;

    // 패널이 아래에서 올라오는 거리와 움직이는 시간을 설정한다.
    [Header("등장 및 퇴장 설정")]
    [SerializeField, Min(0f)] private float slideDistance = 18f;
    [SerializeField, Min(0f)] private float animationDuration = 0.15f;

    // Inspector에서 배치한 패널 위치를 완전히 나타났을 때의 위치로 사용한다.
    private Vector2 shownPosition;
    private CanvasGroup panelGroup;

    // 현재 표시 중인 아이템과 애니메이션 진행도를 기억한다.
    private ItemTooltipTrigger currentItem;
    private float visibility;
    private bool showing;

    // 패널의 초기 상태를 설정하고 마우스 입력이 패널을 통과하게 한다.
    private void Awake()
    {
        if (tooltipPanel == null || tooltipIcon == null || tooltipDescription == null)
        {
            Debug.LogWarning("툴팁 패널, 아이콘, 설명을 모두 연결해줘.", this);
            enabled = false;
            return;
        }

        shownPosition = tooltipPanel.anchoredPosition;

        if (!tooltipPanel.TryGetComponent(out panelGroup))
            panelGroup = tooltipPanel.gameObject.AddComponent<CanvasGroup>();

        panelGroup.interactable = false;
        panelGroup.blocksRaycasts = false;
        tooltipIcon.preserveAspect = true;

        ApplyVisibility();
        tooltipPanel.gameObject.SetActive(false);
    }

    // 커서를 올린 아이템의 아이콘과 설명을 표시한다.
    public void Show(ItemTooltipTrigger item, Sprite icon, string description)
    {
        if (!isActiveAndEnabled)
            return;

        currentItem = item;
        showing = true;

        tooltipIcon.sprite = icon;
        tooltipIcon.enabled = icon != null;
        tooltipDescription.text = description;

        tooltipPanel.gameObject.SetActive(true);
    }

    // 다른 슬롯으로 빠르게 이동했을 때 이전 아이템이 새 툴팁을 닫지 않게 한다.
    public void Hide(ItemTooltipTrigger item)
    {
        if (currentItem != item)
            return;

        currentItem = null;
        showing = false;
    }

    // 나타날 때는 위로, 사라질 때는 아래로 이동하며 투명도를 바꾼다.
    private void Update()
    {
        float target = showing ? 1f : 0f;

        if (visibility != target)
        {
            visibility = animationDuration > 0f
                ? Mathf.MoveTowards(visibility, target, Time.unscaledDeltaTime / animationDuration)
                : target;

            ApplyVisibility();
        }

        if (!showing && visibility == 0f && tooltipPanel.gameObject.activeSelf)
            tooltipPanel.gameObject.SetActive(false);
    }

    // 현재 진행도에 맞춰 위치와 투명도를 함께 적용한다.
    private void ApplyVisibility()
    {
        float progress = Mathf.SmoothStep(0f, 1f, visibility);
        tooltipPanel.anchoredPosition =
            shownPosition + Vector2.down * slideDistance * (1f - progress);

        panelGroup.alpha = progress;
    }

    // 인벤토리 전체가 닫히면 다음에 열었을 때 이전 설명이 남지 않게 한다.
    private void OnDisable()
    {
        currentItem = null;
        showing = false;
        visibility = 0f;

        if (panelGroup == null)
            return;

        ApplyVisibility();
        tooltipPanel.gameObject.SetActive(false);
    }
}