using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class CardUI : MonoBehaviour, IPointerClickHandler
{
    // 이 카드 프리팹이 사용할 CardData 에셋을 연결한다.
    [Header("카드 데이터")]
    public CardData cardData;

    // 카드를 화면 중앙에 표시할 때 적용할 확대 배율이다.
    [Header("확대 설정")]
    public float zoomScale = 1.5f;

    // 카드 왼쪽 위 숫자와 사용 가능 여부에 따른 색상을 설정한다.
    [Header("쿨타임 표시")]
    [SerializeField] private TMP_Text cooldownText;
    [SerializeField] private Color readyColor = new Color32(85, 175, 255, 255);
    [SerializeField] private Color waitingColor = new Color32(175, 175, 175, 255);

    // 카드가 중앙으로 이동하고 손패로 돌아오는 시간을 설정한다.
    [Header("카드 이동 시간 (초)")]
    [Min(0f)] public float selectDuration = 0.25f;
    [Min(0f)] public float returnDuration = 0.2f;

    // 카드가 중앙으로 이동할 때 원래 손패의 위치를 기억하는 임시 슬롯이다.
    private RectTransform handSlot;

    // 애니메이션이 시작되는 순간의 위치, 크기, 회전을 저장한다.
    private Vector3 startPosition;
    private Vector3 startScale;
    private Quaternion startRotation;

    // 애니메이션의 경과 시간과 전체 이동 시간을 관리한다.
    private float elapsed;
    private float duration;

    // 현재 카드가 이동 중인지 확인한다.
    private bool moving;

    // 현재 확대된 카드를 기억해 한 번에 한 장만 선택되도록 한다.
    private static CardUI selectedCard;
    public static bool HasSelection => selectedCard != null;
    private bool isSelected;

    // 카드와 최상위 Canvas의 위치 정보, 클릭 상태를 확인할 버튼이다.
    private RectTransform rect;
    private RectTransform rootCanvasRect;
    private Button button;

    // 확대하기 전 손패의 위치와 크기를 저장한다.
    private Transform originalParent;
    private int originalIndex;
    private Vector2 originalAnchorMin;
    private Vector2 originalAnchorMax;
    private Vector2 originalPivot;
    private Vector2 originalSize;
    private Vector3 originalPosition;
    private Vector3 originalScale;
    private Quaternion originalRotation;

    // 숫자나 대기 상태가 달라졌을 때만 표시를 갱신한다.
    private int displayedNumber = -1;
    private bool displayedWaiting;

    // 저장된 표시 정보가 있으면 손패와 적 예고, 보상에 같은 내용을 그린다.
    public bool IsEnemyPreview { get; set; }

    // 손패, 보상, 적 예고의 설명 영역을 같은 위치에 맞춘다.
    public void ApplyCardFace()
    {
        if (!cardData || string.IsNullOrEmpty(cardData.titleKo)) return;
        if (cooldownText) cooldownText.text = cardData.cooldownTurns.ToString();
        var art = transform.Find("CardIllust");
        if (art && cardData.artwork && art.TryGetComponent(out Image image))
        {
            image.sprite = cardData.artwork;
            foreach (var renderer in art.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.sprite = cardData.artwork;
        }
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("CardIllust (") || child.name.StartsWith("CardOption ("))
                child.gameObject.SetActive(false);
            if (child.name != "CardName" && child.name != "CardOption") continue;
            if (!child.TryGetComponent(out TMP_Text label)) continue;
            bool title = child.name == "CardName";
            if (!title)
            {
                var rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
                rect.anchoredPosition = new Vector2(0, -102.5f);
                rect.sizeDelta = new Vector2(204, 116);
                label.textWrappingMode = TextWrappingModes.Normal;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.raycastTarget = false;
            }
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = title ? 17 : 12;
            label.fontSizeMax = title ? 34 : 19;
            label.text = FaceText(title, Application.isPlaying && WarriorLanguage.IsEnglish);
        }
    }

    // 선택한 언어로 이름 또는 전체 효과 문장을 표시한다.
    public string FaceText(bool title, bool english)
    {
        var data = cardData;
        if (title) return english && !string.IsNullOrWhiteSpace(data.titleEn) ? data.titleEn : data.titleKo;
        return data.EffectText(english, IsEnemyPreview);
    }

    // 카드 클릭과 확대에 필요한 컴포넌트를 찾는다.
    private void Awake()
    {
        ApplyCardFace();
        rect = GetComponent<RectTransform>();
        button = GetComponent<Button>();

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError("카드는 Canvas 아래에 있어야 해.", this);
            enabled = false;
            return;
        }

        rootCanvasRect = canvas.rootCanvas.GetComponent<RectTransform>();
    }

    // 사용 가능할 때는 기본 쿨타임을, 대기 중에는 남은 쿨타임을 표시한다.
    private void LateUpdate()
    {
        // 카드가 이동 중이라면 매 프레임 위치와 크기를 변경한다.
        if (moving)
            UpdateMotion();

        // 쿨타임 텍스트 또는 카드 데이터가 없다면 표시 처리를 종료한다.
        if (cooldownText == null || cardData == null)
            return;

        BattleTurnManager manager = BattleTurnManager.Instance;
        BattleResultManager result = BattleResultManager.Instance;

        // 현재 전투가 진행 중인지 확인한다.
        bool inBattle = manager != null && (result == null || !result.IsBattleEnded);

        // 해당 카드의 남은 쿨타임을 가져온다.
        int remaining = inBattle ? manager.GetRemainingCooldown(cardData) : 0;

        bool isWaiting = remaining > 0;
        int number = isWaiting ? remaining : cardData.cooldownTurns;

        // 표시할 숫자와 상태가 동일하면 불필요한 갱신을 방지한다.
        if (number == displayedNumber && isWaiting == displayedWaiting)
            return;

        displayedNumber = number;
        displayedWaiting = isWaiting;

        // 쿨타임 숫자와 색상을 변경한다.
        cooldownText.text = number.ToString();
        cooldownText.color = isWaiting ? waitingColor : readyColor;
    }

    // 클릭한 버튼과 현재 전투 상태에 따라 카드 선택, 사용, 보상 교체를 처리한다.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!enabled || !button.IsInteractable())
            return;

        // 보상으로 카드를 교체하는 중에는 클릭한 손패를 교체 대상으로 선택한다.
        RewardCardManager rewardManager = RewardCardManager.Instance;

        if (rewardManager != null && rewardManager.IsSelecting)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                rewardManager.SelectReplacement(this);

            return;
        }

        // 우클릭하면 확대된 카드를 손패로 돌린다.
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            CancelSelection();
            return;
        }

        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (BattleResultManager.Instance != null &&
            BattleResultManager.Instance.IsBattleEnded)
            return;

        BattleTurnManager manager = BattleTurnManager.Instance;

        if (manager == null || !manager.CanPlayCard)
            return;

        // 이미 확대된 카드를 다시 클릭하면 실제 사용을 시도한다.
        if (isSelected)
        {
            UseSkill();
            return;
        }

        // 첫 클릭은 확대만 한다. 쿨타임 중에도 카드 설명을 볼 수 있다.
        CancelSelection();
        SelectCard();
    }

    // 손패에서 원래 상태를 저장한 뒤 카드를 화면 중앙으로 옮긴다.
    private void SelectCard()
    {
        // 원래 손패의 위치를 기억할 임시 슬롯을 생성한다.
        if (handSlot == null)
        {
            handSlot = new GameObject("Card Return Slot",
                typeof(RectTransform)).GetComponent<RectTransform>();

            handSlot.SetParent(rect.parent, false);
            handSlot.SetSiblingIndex(rect.GetSiblingIndex());

            // 원래 카드의 위치와 크기를 임시 슬롯에 복사한다.
            CopyPlacement(rect, handSlot);

            // 카드가 빠져나가도 다른 카드들이 밀리지 않도록 공간을 유지한다.
            LayoutElement layout = handSlot.gameObject.AddComponent<LayoutElement>();
            LayoutElement source = rect.GetComponent<LayoutElement>();

            layout.ignoreLayout = source != null && source.ignoreLayout;
            layout.minWidth = LayoutUtility.GetMinWidth(rect);
            layout.minHeight = LayoutUtility.GetMinHeight(rect);
            layout.preferredWidth = LayoutUtility.GetPreferredWidth(rect);
            layout.preferredHeight = LayoutUtility.GetPreferredHeight(rect);
            layout.flexibleWidth = LayoutUtility.GetFlexibleWidth(rect);
            layout.flexibleHeight = LayoutUtility.GetFlexibleHeight(rect);

            // 부모를 변경하기 전 현재 카드의 위치와 크기를 기억한다.
            Vector3 center = rect.TransformPoint(rect.rect.center);
            Vector2 size = rect.rect.size;

            // 최상위 Canvas로 이동시켜 다른 UI보다 앞에 표시한다.
            rect.SetParent(rootCanvasRect, true);

            // 카드의 기준점을 중앙으로 설정한다.
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

            rect.sizeDelta = size;
            rect.position = center;
        }

        // 선택한 카드를 가장 앞에 표시한다.
        rect.SetAsLastSibling();

        // 현재 선택된 카드를 기록한다.
        selectedCard = this;
        isSelected = true;

        // 화면 중앙으로 이동하는 애니메이션을 시작한다.
        BeginMotion(selectDuration);
    }

    // 확대 전의 손패 위치, 순서, 크기로 복구한다.
    private void ReturnToHand()
    {
        // 선택된 카드가 아니라면 실행하지 않는다.
        if (!isSelected)
            return;

        // 카드의 선택 상태를 해제한다.
        isSelected = false;

        // 현재 선택된 카드 정보를 초기화한다.
        if (selectedCard == this)
            selectedCard = null;

        // 원래 손패로 돌아가는 애니메이션을 시작한다.
        BeginMotion(returnDuration);
    }

    private void RestoreSlot()
    {
        // 임시 슬롯의 순서를 가져온다.
        int index = handSlot.GetSiblingIndex();

        // 카드를 원래 부모 오브젝트 아래로 이동한다.
        rect.SetParent(handSlot.parent, false);

        // 기존 손패 순서로 복구한다.
        rect.SetSiblingIndex(index);

        // 원래 위치와 크기, 회전값을 복구한다.
        CopyPlacement(handSlot, rect);

        // 임시 슬롯을 비활성화하고 제거한다.
        handSlot.gameObject.SetActive(false);
        Destroy(handSlot.gameObject);

        // 임시 슬롯 정보를 초기화한다.
        handSlot = null;
    }
    private void BeginMotion(float seconds)
    {
        // 이동을 시작하는 순간의 위치, 크기, 회전을 저장한다.
        startPosition = rect.localPosition;
        startScale = rect.localScale;
        startRotation = rect.localRotation;

        // 이동 경과 시간을 초기화한다.
        elapsed = 0f;

        // 이동에 사용할 전체 시간을 설정한다.
        duration = seconds;

        // 이동 상태를 활성화한다.
        moving = true;

        // 이동 시간이 0초라면 즉시 목적지로 이동한다.
        if (duration <= 0f)
            UpdateMotion();
    }

    // 카드의 위치, 크기, 회전을 매 프레임 부드럽게 변경한다.
    private void UpdateMotion()
    {
        // 돌아갈 슬롯이 없다면 이동을 중단한다.
        if (handSlot == null)
        {
            moving = false;
            return;
        }

        // 애니메이션의 경과 시간을 누적한다.
        elapsed += Time.unscaledDeltaTime;

        // 현재 이동 진행률을 0~1 사이로 계산한다.
        float progress = duration > 0f
            ? Mathf.Clamp01(elapsed / duration)
            : 1f;

        // 처음에는 빠르고 도착할수록 느려지는 감속 효과를 적용한다.
        float eased = 1f - Mathf.Pow(1f - progress, 3f);

        // 카드가 선택되었다면 화면 중앙을 목적지로 설정한다.
        Vector3 targetPosition = Vector3.zero;

        // 설정한 확대 배율을 적용한다.
        Vector3 targetScale = Vector3.one * zoomScale;

        // 카드의 회전을 정방향으로 설정한다.
        Quaternion targetRotation = Quaternion.identity;

        // 선택이 취소되었다면 원래 손패를 목적지로 설정한다.
        if (!isSelected)
        {
            // 원래 손패 슬롯의 중심 위치를 가져온다.
            Vector3 center = handSlot.TransformPoint(handSlot.rect.center);

            // Canvas 기준 좌표로 변환한다.
            targetPosition = rootCanvasRect.InverseTransformPoint(center);

            // 원래 손패의 크기를 계산한다.
            Matrix4x4 relative =
                rootCanvasRect.worldToLocalMatrix * handSlot.localToWorldMatrix;

            targetScale = relative.lossyScale;

            // 원래 손패의 회전값을 계산한다.
            targetRotation =
                Quaternion.Inverse(rootCanvasRect.rotation) * handSlot.rotation;
        }

        // 카드의 위치를 부드럽게 이동한다.
        rect.localPosition = Vector3.Lerp(startPosition, targetPosition, eased);

        // 카드의 크기를 부드럽게 확대 및 축소한다.
        rect.localScale = Vector3.Lerp(startScale, targetScale, eased);

        // 카드의 회전값을 부드럽게 변경한다.
        rect.localRotation = Quaternion.Slerp(startRotation, targetRotation, eased);

        // 이동이 완료되지 않았다면 다음 프레임까지 기다린다.
        if (progress < 1f)
            return;

        // 이동이 완료되면 애니메이션을 종료한다.
        moving = false;

        // 손패로 복귀하는 상황이라면 원래 위치 정보를 복구한다.
        if (!isSelected)
            RestoreSlot();
    }

    private static void CopyPlacement(RectTransform source, RectTransform target)
    {
        // UI의 최소 앵커 위치를 복사한다.
        target.anchorMin = source.anchorMin;

        // UI의 최대 앵커 위치를 복사한다.
        target.anchorMax = source.anchorMax;

        // UI의 중심 기준점을 복사한다.
        target.pivot = source.pivot;

        // UI의 크기를 복사한다.
        target.sizeDelta = source.sizeDelta;

        // UI의 위치를 복사한다.
        target.anchoredPosition3D = source.anchoredPosition3D;

        // UI의 확대 및 축소 비율을 복사한다.
        target.localScale = source.localScale;

        // UI의 회전값을 복사한다.
        target.localRotation = source.localRotation;
    }

    // 턴 관리자가 카드 사용을 승인했을 때만 손패로 복귀한다.
    private void UseSkill()
    {
        BattleTurnManager manager = BattleTurnManager.Instance;

        if (manager == null)
        {
            Debug.LogWarning("씬에 BattleTurnManager가 없어.", this);
            return;
        }

        if (manager.TryUsePlayerCard(cardData))
            ReturnToHand();
    }

    // 카드가 비활성화되면 남아 있는 선택 상태를 정리한다.
    private void OnDisable()
    {
        // 카드가 비활성화되면 선택 상태를 해제한다.
        isSelected = false;

        // 임시 슬롯이 존재하면 다시 활성화되었을 때 복귀하도록 설정한다.
        moving = handSlot != null;

        // 다시 활성화되는 첫 프레임에 즉시 복귀하도록 설정한다.
        elapsed = duration = 0f;

        // 현재 선택된 카드 정보를 초기화한다.
        if (selectedCard == this)
            selectedCard = null;
    }

    private void OnDestroy()
    {
        // 카드 교체 등으로 카드가 삭제될 경우 임시 슬롯도 함께 제거한다.
        if (handSlot != null)
            Destroy(handSlot.gameObject);
    }

    // 현재 확대된 카드를 손패로 돌려보낸다.
    public static void CancelSelection()
    {
        if (selectedCard != null)
            selectedCard.ReturnToHand();
    }
}