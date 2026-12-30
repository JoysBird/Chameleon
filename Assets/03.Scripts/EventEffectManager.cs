using System.Collections.Generic;
using UnityEngine;

public class EventEffectManager : MonoBehaviour
{
    [Header("획득 가능한 아이템")]
    public GameObject[] itemPrefabs;

    [Header("일반 적 기술과 전투 시작 손패 순서")]
    public CardData[] cardPool;
    public CardData[] startingHand;

    public CardData CurrentCard(int slot)
    {
        var saved = RewardCardManager.Snapshot()[slot];
        return saved ? saved : startingHand[slot];
    }

    private List<CardData> AvailableCards()
    {
        var pool = new List<CardData>();
        if (cardPool == null || startingHand == null || startingHand.Length != 4 ||
            System.Array.Exists(startingHand, c => !c)) return pool;
        var held = RewardCardManager.Snapshot();
        foreach (var card in cardPool)
        {
            if (!card || !card.displayPrefab || pool.Contains(card) ||
                !card.displayPrefab.GetComponent<CardUI>() ||
                !card.displayPrefab.GetComponent<UnityEngine.UI.Button>() ||
                !card.displayPrefab.GetComponent<RectTransform>()) continue;
            bool owned = false;
            for (int i = 0; i < held.Length; i++)
                if ((held[i] ? held[i] : startingHand[i]) == card) owned = true;
            if (!owned) pool.Add(card);
        }
        return pool;
    }

    // 버튼 상태를 계산할 때는 아이템을 추첨하거나 플레이어 데이터를 바꾸지 않는다.
    public bool CanApply(EventEffect[] effects, out string reason)
    {
        return TryPreview(effects, out _, out _, out _, out _, out reason);
    }

    // 효과 목록 순서대로 HP를 계산하고, 아이템 지급까지 가능할 때만 반영한다.
    private bool TryPreview(EventEffect[] effects, out int hp, out int maxHP,
        out int itemCount, out int cardCount, out string reason)
    {
        PlayerDataManager player = PlayerDataManager.GetOrCreate();
        hp = player.CurrentHP;
        maxHP = player.MaxHP;
        itemCount = 0;
        cardCount = 0;
        reason = "";

        if (player.IsDead)
        {
            reason = "체력이 없습니다";
            return false;
        }

        if (effects == null)
            return true;

        foreach (EventEffect effect in effects)
        {
            if (effect == null || effect.value < 0)
            {
                reason = "효과 설정을 확인해 주세요";
                return false;
            }

            int amount = effect.value;
            switch (effect.effectType)
            {
                case EventEffectType.None:
                    break;
                case EventEffectType.LoseHP:
                    if (amount >= hp)
                    {
                        reason = "지불 후 HP가 1 이상이어야 합니다";
                        return false;
                    }
                    hp -= amount;
                    break;
                case EventEffectType.HealHP:
                    hp += Mathf.Min(amount, maxHP - hp);
                    break;
                case EventEffectType.LoseMaxHP:
                    if (amount >= maxHP)
                    {
                        reason = "최대 HP가 1 이상 남아야 합니다";
                        return false;
                    }
                    maxHP -= amount;
                    hp = Mathf.Min(hp, maxHP);
                    break;
                case EventEffectType.GetRandomItem:
                    if (amount > InventoryManager.FreeSlotCount - itemCount)
                    {
                        reason = "인벤토리 공간 부족";
                        return false;
                    }
                    itemCount += amount;
                    break;
                case EventEffectType.GetRandomCard:
                    if (amount > 4 - cardCount)
                    {
                        reason = "효과 설정을 확인해 주세요";
                        return false;
                    }
                    cardCount += amount;
                    break;
                default:
                    reason = "알 수 없는 효과";
                    return false;
            }
        }

        if (cardCount > 0 && AvailableCards().Count < cardCount)
        {
            reason = "교체할 카드가 없습니다";
            return false;
        }

        // 빈 아이템 풀 때문에 실패할 선택지도 미리 표시한다.
        if (itemCount > 0 && (itemPrefabs == null || !System.Array.Exists(itemPrefabs, IsItemPrefab)))
        {
            reason = "아이템 목록이 비어 있습니다";
            return false;
        }
        return true;
    }

    // 전체 선택지를 다시 검증한 뒤 인벤토리와 체력을 한 번만 변경한다.
    public bool ApplyEffects(EventEffect[] effects, out CardData[] offers)
    {
        offers = System.Array.Empty<CardData>();
        if (!TryPreview(effects, out int hp, out int maxHP, out int itemCount, out int cardCount, out _))
            return false;

        if (itemCount > 0)
        {
            var pool = new List<GameObject>();
            foreach (GameObject item in itemPrefabs)
            {
                if (IsItemPrefab(item))
                    pool.Add(item);
            }

            var rewards = new GameObject[itemCount];
            for (int i = 0; i < rewards.Length; i++)
                rewards[i] = pool[Random.Range(0, pool.Count)];

            if (!InventoryManager.TryStoreItems(rewards))
                return false;
        }

        if (cardCount > 0)
        {
            var pool = AvailableCards();
            offers = new CardData[cardCount];
            for (int i = 0; i < offers.Length; i++)
            {
                int pick = Random.Range(0, pool.Count);
                offers[i] = pool[pick];
                pool.RemoveAt(pick);
            }
        }
        PlayerDataManager player = PlayerDataManager.GetOrCreate();
        if (hp != player.CurrentHP || maxHP != player.MaxHP)
            player.SetEventHealth(hp, maxHP);
        return true;
    }

    // 인벤토리가 표시할 수 있는 UI 프리팹만 추첨한다.
    private static bool IsItemPrefab(GameObject item)
    {
        return item != null && item.GetComponent<RectTransform>() != null;
    }
}
