using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "CardData", menuName = "Game/Card Data")]
public class CardData : ScriptableObject
{
    // 상대에게 주는 기본 피해와 사용자가 얻는 방어다.
    [Header("기본 효과")]
    [Min(0)] public int damage;
    [Min(0)] public int block;

    // 카드 사용 후 다시 사용할 수 있을 때까지의 턴 수다.
    [Header("카드 쿨타임")]
    [Min(0)] public int cooldownTurns;

    // 상대가 실제로 잃은 HP의 일정 비율만큼 사용자가 회복한다.
    [Header("흡혈")]
    [Range(0, 100)] public int lifeStealPercent;

    // 사용한 카드를 제외한 플레이어 카드들의 남은 쿨타임을 줄인다.
    [Header("다른 카드 쿨타임 감소")]
    [Min(0)] public int otherCooldownReduction;

    // 상대가 앞으로 몇 번의 행동을 쉬는지 설정한다.
    [Header("상대 기절")]
    [Tooltip("1이면 상대의 다음 행동을 한 번 막는다.")]
    [FormerlySerializedAs("selfStunTurns")]
    [Min(0)] public int targetStunTurns;

    // 사용자의 다음 공격 카드에 추가할 피해다.
    [Header("다음 공격 강화")]
    [Min(0)] public int nextAttackBonus;

    // 카드에 표시할 설명이다.
    [Header("카드 설명")]
    [TextArea(2, 5)]
    public string description;

    // 제작 도구로 저장한 카드만 이 표시 정보를 사용한다.
    [Header("카드 제작 도구")]
    public GameObject displayPrefab;
    public Sprite artwork;
    public string titleKo;
    public string titleEn;
    [TextArea(2, 5)] public string descriptionEn;

    // 씬의 기존 연결을 우선하고 새 카드는 제작할 때 만든 프리팹을 사용한다.
    public GameObject ResolvePrefab(EnemyCardUI.CardPreview[] previews)
    {
        if (previews != null)
            foreach (var entry in previews)
                if (entry != null && entry.cardData == this && entry.cardPrefab)
                    return entry.cardPrefab;
        return displayPrefab;
    }
}
