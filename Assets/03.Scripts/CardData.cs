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

    // 기본값은 전투 수치에서 생성한다. 직접 작성한 설명은 한·영 두 칸을 사용한다.
    public bool manualDescription;

    public string EffectText(bool english, bool enemyPreview = false)
    {
        if (manualDescription)
        {
            string custom = english ? descriptionEn : description;
            if (!string.IsNullOrWhiteSpace(custom)) return custom;
        }
        return DescribeEffects(english, enemyPreview);
    }

    // 각 효과를 문장으로 나누고, 0인 효과와 적이 쓸 수 없는 쿨타임 감소는 생략한다.
    public string DescribeEffects(bool english, bool enemyPreview = false)
    {
        var lines = new System.Collections.Generic.List<string>();
        if (damage > 0)
            lines.Add(english ? $"Deal {damage} damage." : $"피해를 {damage} 준다.");
        if (block > 0)
            lines.Add(english ? $"Gain {block} Block." : $"방어도를 {block} 얻는다.");
        if (lifeStealPercent == 100)
            lines.Add(english ? "Heal for damage dealt." : "준 피해만큼 회복한다.");
        else if (lifeStealPercent > 0)
            lines.Add(english ? $"Heal for {lifeStealPercent}% of damage dealt." : $"준 피해의 {lifeStealPercent}%를 회복한다.");
        if (targetStunTurns > 0)
        {
            string turns = targetStunTurns == 1 ? "turn" : "turns";
            string target = enemyPreview ? "플레이어를" : "적을";
            lines.Add(english ? $"Stun for {targetStunTurns} {turns}." : $"{target} {targetStunTurns}턴 기절시킨다.");
        }
        if (nextAttackBonus > 0)
            lines.Add(english ? $"Next attack deals\n{nextAttackBonus} extra damage." : $"다음 공격의 피해가\n{nextAttackBonus} 증가한다.");
        if (!enemyPreview && otherCooldownReduction > 0)
        {
            string turns = otherCooldownReduction == 1 ? "turn" : "turns";
            lines.Add(english ? $"Reduce other cooldowns\nby {otherCooldownReduction} {turns}." :
                $"다른 카드의 쿨타임을\n{otherCooldownReduction}턴 줄인다.");
        }
        if (lines.Count == 0) return english ? "No effect." : "효과가 없다.";
        return string.Join("\n", lines);
    }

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
