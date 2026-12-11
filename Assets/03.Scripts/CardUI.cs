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

    // 현재 확대된 카드를 기억해 한 번에 한 장만 선택되도록 한다.
    private static CardUI selectedCard;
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

    // 카드 클릭과 확대에 필요한 컴포넌트를 찾는다.
    private void Awake()
    {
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
        if (cooldownText == null || cardData == null)
            return;

        BattleTurnManager manager = BattleTurnManager.Instance;
        BattleResultManager result = BattleResultManager.Instance;

        // 전투가 끝난 뒤 보상 화면에서는 카드의 기본 쿨타임을 보여준다.
        bool inBattle = manager != null && (result == null || !result.IsBattleEnded);
        int remaining = inBattle ? manager.GetRemainingCooldown(cardData) : 0;

        bool isWaiting = remaining > 0;
        int number = isWaiting ? remaining : cardData.cooldownTurns;

        // 사용 직후에는 숫자가 같아도 파란색에서 회색으로 바뀌어야 한다.
        if (number == displayedNumber && isWaiting == displayedWaiting)
            return;

        displayedNumber = number;
        displayedWaiting = isWaiting;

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
        originalParent = rect.parent;
        originalIndex = rect.GetSiblingIndex();

        originalAnchorMin = rect.anchorMin;
        originalAnchorMax = rect.anchorMax;
        originalPivot = rect.pivot;
        originalSize = rect.sizeDelta;
        originalPosition = rect.anchoredPosition3D;
        originalScale = rect.localScale;
        originalRotation = rect.localRotation;

        // 최상위 Canvas 아래로 옮겨 다른 카드보다 앞에 표시한다.
        rect.SetParent(rootCanvasRect, false);
        rect.SetAsLastSibling();

        // 화면 중앙에 놓고 설정한 배율만큼 확대한다.
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = originalSize;
        rect.anchoredPosition3D = Vector3.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one * zoomScale;

        selectedCard = this;
        isSelected = true;
    }

    // 확대 전의 손패 위치, 순서, 크기로 복구한다.
    private void ReturnToHand()
    {
        rect.SetParent(originalParent, false);
        rect.SetSiblingIndex(originalIndex);

        rect.anchorMin = originalAnchorMin;
        rect.anchorMax = originalAnchorMax;
        rect.pivot = originalPivot;
        rect.sizeDelta = originalSize;
        rect.anchoredPosition3D = originalPosition;
        rect.localScale = originalScale;
        rect.localRotation = originalRotation;

        isSelected = false;

        if (selectedCard == this)
            selectedCard = null;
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
        if (isSelected && originalParent != null)
            ReturnToHand();

        if (selectedCard == this)
            selectedCard = null;
    }

    // 현재 확대된 카드를 손패로 돌려보낸다.
    public static void CancelSelection()
    {
        if (selectedCard != null)
            selectedCard.ReturnToHand();
    }
}