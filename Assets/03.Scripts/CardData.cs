using UnityEngine;

[CreateAssetMenu(fileName = "CardData", menuName = "Game/Card Data")]
public class CardData : ScriptableObject
{
    // 카드를 사용했을 때 상대에게 주는 피해와 자신이 얻는 방어다.
    [Header("카드 효과")]
    [Min(0)] public int damage;
    [Min(0)] public int block;

    // 내 행동과 적 행동이 모두 끝날 때마다 쿨타임이 1씩 줄어든다.
    [Header("카드 쿨타임")]
    [Min(0)] public int cooldownTurns;

    // 카드에 표시할 효과 설명이다.
    [Header("카드 설명")]
    [TextArea(2, 5)]
    public string description;
}