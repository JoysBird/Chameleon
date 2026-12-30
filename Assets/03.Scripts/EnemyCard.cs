using UnityEngine;

public class EnemyCard : MonoBehaviour
{
    // Inspector에 등록한 이 적의 기술 목록이다. ChooseCard가 빈 칸을 제외하고 한 장을 뽑는다.
    public CardData[] cards;

    // 턴 관리자는 미리 뽑힌 카드를 읽고, 다음 카드 지정은 이 컴포넌트 안에서 처리한다.
    public CardData NextCard { get; private set; }
    private EnemyCardUI cardUI;

    private void Start()  // 적이 생성된 뒤 미리보기 UI를 찾아 첫 행동을 예고한다.
    {
        cardUI = FindFirstObjectByType<EnemyCardUI>();
        PrepareNextCard();
    }

    public void PrepareNextCard(CardData played = null)  // 다음 적 턴의 카드를 정하고 미리보기에 같은 카드를 표시한다.
    {
        // 직전에 기절 기술을 썼다면 다른 기술을 우선한다.
        NextCard = Draw(played && played.targetStunTurns > 0);
        if (!NextCard) NextCard = ChooseCard();

        if (cardUI != null)
            cardUI.ShowCard(NextCard);
    }

    public CardData ChooseCard() => Draw(false);

    private CardData Draw(bool excludeStun)
    {
        if (cards == null) return null;
        int count = 0;
        foreach (var card in cards)
            if (card && (!excludeStun || card.targetStunTurns <= 0)) count++;
        if (count == 0) return null;
        int index = Random.Range(0, count);
        foreach (var card in cards)
            if (card && (!excludeStun || card.targetStunTurns <= 0) && index-- == 0)
                return card;
        return null;
    }
}
