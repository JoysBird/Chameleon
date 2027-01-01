using System;
using UnityEngine;
using UnityEngine.UI;

public class EnemyCardUI : MonoBehaviour
{
    // 카드 데이터와 오른쪽에 표시할 프리팹을 한 쌍으로 연결한다.
    [Serializable]
    public class CardPreview
    {
        public CardData cardData;
        public GameObject cardPrefab;
    }

    // Inspector에서 적 예고 카드를 표시할 위치를 연결한다.
    [Header("카드를 표시할 위치")]
    public RectTransform cardParent;

    // 각 카드 데이터에 대응하는 프리팹을 등록한다.
    [Header("데이터와 카드 프리팹 연결")]
    public CardPreview[] cardPreviews;

    // 예고 카드의 크기를 설정한다.
    [Header("표시 크기")]
    public float cardScale = 1f;

    // 현재 표시 중인 카드 복사본과 표시 영역을 기억한다.
    private GameObject currentCard;
    private RectTransform previewRoot;

    // 기절로 카드가 잠시 사라져도 마지막 카드의 오른쪽 위치를 유지한다.
    private float previewHalfWidth;

    internal Vector3 AlignStatusEdge(Camera camera, float rightLimit)
    {
        var center = cardParent.TransformPoint(cardParent.rect.center);
        float halfWidth = previewHalfWidth > 0 ? previewHalfWidth : cardParent.rect.width * 0.5f;
        var edge = camera.WorldToScreenPoint(center + cardParent.TransformVector(Vector3.right * halfWidth));
        var adjusted = edge;
        adjusted.x = Mathf.Min(edge.x, rightLimit);
        if (previewRoot)
        {
            var shift = camera.ScreenToWorldPoint(adjusted) - camera.ScreenToWorldPoint(edge);
            previewRoot.anchoredPosition = cardParent.InverseTransformVector(shift);
        }
        return adjusted;
    }


    // 적이 다음에 사용할 카드를 오른쪽에 표시한다.
    public void ShowCard(CardData card)
    {
        ClearCard();

        if (card == null)
            return;

        if (cardParent == null)
        {
            Debug.LogWarning("Card Parent를 연결해줘.", this);
            return;
        }

        GameObject prefab = FindCardPrefab(card);

        if (prefab == null)
        {
            Debug.LogWarning($"{card.name}에 연결된 카드 프리팹이 없어.", this);
            return;
        }

        // 복사본 설정을 끝낸 뒤 화면에 표시한다.
        CreatePreviewRoot();
        previewRoot.gameObject.SetActive(false);
        currentCard = Instantiate(prefab, previewRoot, false);

        // 복사본 안에서 역삼각형을 찾아 자식인 쿨타임 숫자와 함께 숨긴다.
        // 아이콘이 카드 루트 바로 아래에 있거나 다른 UI 안에 있어도 찾을 수 있다.
        foreach (RectTransform child in currentCard.GetComponentsInChildren<RectTransform>(true))
        {
            if (child.name == "CooldownIcon" || child.name == "CooldownText")
                child.gameObject.SetActive(false);
        }

        // 적 예고 카드가 손패 카드처럼 선택되거나 사용되는 것을 막는다.
        foreach (CardUI cardUI in currentCard.GetComponentsInChildren<CardUI>(true))
        {
            // 예고는 실제 적에게 적용되는 효과만 표시한다.
            cardUI.cardData = card;
            cardUI.IsEnemyPreview = true;
            cardUI.enabled = false;
        }

        foreach (Button button in currentCard.GetComponentsInChildren<Button>(true))
        {
            button.transition = Selectable.Transition.None;
            button.interactable = false;
        }

        // 카드를 표시 영역 중앙에 놓고 설정한 크기를 적용한다.
        RectTransform rect = currentCard.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition3D = Vector3.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one * cardScale;
        previewHalfWidth = rect.rect.width * cardScale * 0.5f;

        currentCard.SetActive(true);
        previewRoot.gameObject.SetActive(true);
    }

    // 적이 선택한 카드 데이터와 일치하는 프리팹을 찾는다.
    private GameObject FindCardPrefab(CardData card)
    {
        return card ? card.ResolvePrefab(cardPreviews) : null;
    }

    // 예고 카드가 들어갈 표시 영역을 한 번만 생성한다.
    private void CreatePreviewRoot()
    {
        if (previewRoot != null)
            return;

        GameObject root = new GameObject(
            "EnemyCardPreview",
            typeof(RectTransform),
            typeof(CanvasGroup));

        previewRoot = root.GetComponent<RectTransform>();
        previewRoot.SetParent(cardParent, false);
        previewRoot.anchorMin = Vector2.zero;
        previewRoot.anchorMax = Vector2.one;
        previewRoot.offsetMin = Vector2.zero;
        previewRoot.offsetMax = Vector2.zero;

        // 예고 카드 뒤에 있는 UI도 클릭할 수 있게 한다.
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    // 이전 예고 카드의 복사본을 정리한다.
    private void ClearCard()
    {
        if (currentCard == null)
            return;

        currentCard.SetActive(false);
        Destroy(currentCard);
        currentCard = null;
    }
}