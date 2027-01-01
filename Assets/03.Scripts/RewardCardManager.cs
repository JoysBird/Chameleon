using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class RewardCardManager : MonoBehaviour
{
    public static RewardCardManager Instance { get; private set; }

    [Header("보상 패널")]
    [SerializeField] private GameObject rewardPanel;

    [Header("현재 손패를 왼쪽부터 연결")]
    [SerializeField] private CardUI[] handCards = new CardUI[4];

    public System.Collections.Generic.IReadOnlyList<CardUI> HandCards => handCards;

    [Header("기존 적 카드 표시 컴포넌트")]
    [SerializeField] private EnemyCardUI enemyCardUI;

    [Header("교체 안내 텍스트")]
    [SerializeField] private TMP_Text selectionText;

    [Header("카드 비교 화면")]
    [SerializeField] private GameObject comparePanel;
    [SerializeField] private RectTransform currentPreview;
    [SerializeField] private RectTransform rewardPreview;
    [SerializeField] private Button confirmButton;

    private int selectedSlot = -1;
    private GameObject currentPreviewCard;

    private static CardData[] savedCards = new CardData[4];
    private static GameObject[] savedPrefabs = new GameObject[4];

    private CardData rewardCard;
    private GameObject rewardPrefab;
    private bool rewardStarted;

    public bool IsSelecting { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetSavedCards()
    {
        savedCards = new CardData[4];
        savedPrefabs = new GameObject[4];
    }

    private void Awake()
    {
        Instance = this;

        if (selectionText != null)
            selectionText.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (!ValidateHand())
            return;

        for (int i = 0; i < handCards.Length; i++)
        {
            if (savedCards[i] != null && savedPrefabs[i] != null)
                ReplaceCard(i, savedPrefabs[i], savedCards[i]);
        }
    }

    private bool ValidateHand()
    {
        if (handCards == null || handCards.Length != 4)
        {
            Debug.LogWarning("손패 4장을 연결해줘.", this);
            return false;
        }

        foreach (CardUI card in handCards)
        {
            if (card == null)
            {
                Debug.LogWarning("손패에 비어 있는 칸이 있어.", this);
                return false;
            }
        }

        return true;
    }

    public void BeginCardReward()
    {
        if (rewardStarted || !ValidateHand())
            return;

        BattleResultManager result = BattleResultManager.Instance;

        if (result == null || !result.IsBattleEnded)
            return;

        EnemyHealth enemy = FindFirstObjectByType<EnemyHealth>();

        if (enemy == null || enemy.CurrentHP > 0)
            return;

        EnemyCard enemyCards = enemy.GetComponent<EnemyCard>();

        if (enemyCards == null || enemyCardUI == null || rewardPanel == null)
        {
            Debug.LogWarning("적 카드와 보상 UI 연결을 확인해줘.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded("03MapScene"))
        {
            Debug.LogWarning("03MapScene을 빌드 씬 목록에 등록해줘.", this);
            return;
        }

        rewardCard = enemyCards.ChooseCard();

        if (rewardCard == null)
        {
            Debug.LogWarning("적의 카드 풀이 비어 있어.", this);
            return;
        }

        rewardPrefab = FindPrefab(rewardCard);

        if (rewardPrefab == null ||
            rewardPrefab.GetComponent<CardUI>() == null ||
            rewardPrefab.GetComponent<RectTransform>() == null ||
            rewardPrefab.GetComponent<Button>() == null)
        {
            Debug.LogWarning("보상 카드에 연결된 프리팹을 확인해줘.", this);
            return;
        }

        if (comparePanel == null || currentPreview == null || rewardPreview == null || confirmButton == null)
        {
            Debug.LogWarning("카드 비교 패널의 연결을 확인해줘.", this);
            return;
        }

        CardUI.CancelSelection();

        rewardStarted = true;
        IsSelecting = true;

        rewardPanel.SetActive(false);
        comparePanel.SetActive(true);
        comparePanel.transform.SetAsLastSibling();
        confirmButton.interactable = false;
        CreatePreview(rewardPrefab, rewardPreview);
    }

    // 실제 카드의 그림과 문구를 복제해 표시하고 손패 입력은 통과시킨다.
    private GameObject CreatePreview(GameObject source, RectTransform slot)
    {
        GameObject preview = Instantiate(source, slot, false);
        RectTransform rect = preview.GetComponent<RectTransform>();
        Vector2 size = source.GetComponent<RectTransform>().rect.size;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition3D = Vector3.zero;
        rect.localRotation = Quaternion.identity;
        float scale = Mathf.Min(slot.rect.width / Mathf.Max(1f, size.x),
                                slot.rect.height / Mathf.Max(1f, size.y));
        rect.localScale = Vector3.one * scale;

        foreach (CardUI card in preview.GetComponentsInChildren<CardUI>(true))
            card.enabled = false;

        foreach (Button button in preview.GetComponentsInChildren<Button>(true))
            button.enabled = false;

        foreach (Graphic graphic in preview.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        preview.SetActive(true);
        return preview;
    }

    private GameObject FindPrefab(CardData data)
    {
        return data ? data.ResolvePrefab(enemyCardUI.cardPreviews) : null;
    }

    // 클릭한 손패의 미리보기만 갱신하고 확정 전까지 실제 카드를 유지한다.
    public void SelectReplacement(CardUI selectedCard)
    {
        if (!IsSelecting)
            return;

        // 클릭한 카드가 실제 손패 네 칸 중 어디에 있는지 확인한다.
        int index = System.Array.IndexOf(handCards, selectedCard);

        if (index < 0 || index == selectedSlot)
            return;

        if (currentPreviewCard != null)
        {
            currentPreviewCard.SetActive(false);
            Destroy(currentPreviewCard);
        }

        selectedSlot = index;
        currentPreviewCard = CreatePreview(selectedCard.gameObject, currentPreview);
        confirmButton.interactable = true;
    }

    // 확정 버튼을 눌렀을 때만 손패를 교체하고 원정 기록을 저장한다.
    public void ConfirmReplacement()
    {
        if (!IsSelecting || selectedSlot < 0)
            return;

        int index = selectedSlot;
        confirmButton.interactable = false;
        IsSelecting = false;

        ReplaceCard(index, rewardPrefab, rewardCard);

        SaveReplacement(index, rewardCard, rewardPrefab);

        // 교체가 확정된 뒤 한 번만 기록하고 지도로 돌아간다.
        CircleTransition.LoadScene("03MapScene");
    }

    public static void SaveReplacement(int index, CardData card, GameObject prefab)
    {
        savedCards[index] = card;
        savedPrefabs[index] = prefab;
        RunStats.RecordCardSwap();
    }

    private void ReplaceCard(int index, GameObject prefab, CardData data)
    {
        CardUI oldCard = handCards[index];
        RectTransform oldRect = oldCard.GetComponent<RectTransform>();

        GameObject newObject = Instantiate(prefab, oldRect.parent, false);
        RectTransform newRect = newObject.GetComponent<RectTransform>();
        CardUI newCard = newObject.GetComponent<CardUI>();

        newCard.cardData = data;
        newCard.zoomScale = oldCard.zoomScale;
        newCard.enabled = true;

        newRect.anchorMin = oldRect.anchorMin;
        newRect.anchorMax = oldRect.anchorMax;
        newRect.pivot = oldRect.pivot;
        newRect.sizeDelta = oldRect.sizeDelta;
        newRect.anchoredPosition3D = oldRect.anchoredPosition3D;
        newRect.localScale = oldRect.localScale;
        newRect.localRotation = oldRect.localRotation;
        newRect.SetSiblingIndex(oldRect.GetSiblingIndex());

        newObject.GetComponent<Button>().interactable = true;
        newObject.SetActive(true);

        handCards[index] = newCard;

        oldCard.gameObject.SetActive(false);
        Destroy(oldCard.gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // 기본 카드는 빈칸으로 기록하고 교체한 카드만 덮어쓴다.
    public static CardData[] Snapshot() => (CardData[])savedCards.Clone();
    public static void Restore(CardData[] cards, GameObject[] prefabs)
    {
        savedCards = cards;
        savedPrefabs = prefabs;
    }
}
