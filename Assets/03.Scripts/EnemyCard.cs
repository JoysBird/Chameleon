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
        // 보상 추첨과 분리해 적의 행동에만 연속 사용 제한을 적용한다.
        bool recovering = IsSpecial(played);
        NextCard = Draw(recovering);
        if (!NextCard && recovering)
            NextCard = BasicAttack();

        if (cardUI != null)
            cardUI.ShowCard(NextCard);
    }

    private CardData basicAttack;

    private static bool IsSpecial(CardData card) =>
        card && (card.targetStunTurns > 0 || card.lifeStealPercent > 0);

    // 바버처럼 모든 기술에 흡혈이 있으면 가장 약한 공격의 피해만 사용한다.
    // 예고와 판정은 같은 복사본을 사용하고 보상 원본은 변경하지 않는다.
    private CardData BasicAttack()
    {
        if (basicAttack) return basicAttack;
        CardData weak = null;
        if (cards == null) return null;
        foreach (var card in cards)
            if (card && card.damage > 0 && (!weak || card.damage < weak.damage))
                weak = card;
        if (!weak) return null;
        basicAttack = ScriptableObject.CreateInstance<CardData>();
        basicAttack.damage = weak.damage;
        basicAttack.artwork = weak.artwork;
        basicAttack.displayPrefab = weak.displayPrefab;
        basicAttack.titleKo = "견제";
        basicAttack.titleEn = "Quick Strike";
        return basicAttack;
    }

    public CardData ChooseCard() => Draw(false);

    private CardData Draw(bool excludeSpecial)
    {
        if (cards == null) return null;
        int count = 0;
        foreach (var card in cards)
            if (card && (!excludeSpecial || !IsSpecial(card))) count++;
        if (count == 0) return null;
        int index = Random.Range(0, count);
        foreach (var card in cards)
            if (card && (!excludeSpecial || !IsSpecial(card)) && index-- == 0)
                return card;
        return null;
    }

    private void OnDestroy()
    {
        if (basicAttack) Destroy(basicAttack);
    }
}
