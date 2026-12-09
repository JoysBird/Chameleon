using UnityEngine;

[CreateAssetMenu(fileName = "CardData", menuName = "Game/Card Data")]
public class CardData : ScriptableObject
{
    // 카드를 사용하면 상대에게 피해를 주고 자신에게 방어를 부여한다.
    [Header("카드 효과")]
    [Min(0)] public int damage;
    [Min(0)] public int block;

    // Inspector에서 카드 효과 설명을 작성한다.
    [Header("카드 설명")]
    [TextArea(2, 5)]
    public string description;
}