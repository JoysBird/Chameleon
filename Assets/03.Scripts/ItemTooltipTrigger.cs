using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // 아이템 그림이 들어 있는 Image와 툴팁에 표시할 효과 설명이다.
    [Header("아이템 툴팁 정보")]
    [SerializeField] private Image itemIcon;

    [SerializeField, TextArea(2, 4)]
    private string effectDescription;

    // 이 아이템이 들어 있는 인벤토리의 툴팁을 기억한다.
    private InventoryTooltip tooltip;

    // 슬롯에 생성되거나 다시 활성화될 때 부모에서 툴팁을 찾는다.
    private void OnEnable()
    {
        tooltip = GetComponentInParent<InventoryTooltip>();

        // 아이템 그림이 버튼 자체에 있다면 같은 오브젝트의 Image를 사용한다.
        if (itemIcon == null)
            itemIcon = GetComponent<Image>();
    }

    // 아이템 위에 커서를 올리면 현재 아이콘과 효과 설명을 보여준다.
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltip == null)
            return;

        Sprite icon = itemIcon != null ? itemIcon.sprite : null;
        tooltip.Show(this, icon, effectDescription);
    }

    // 아이템에서 커서가 빠져나가면 툴팁을 내린다.
    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltip != null)
            tooltip.Hide(this);
    }

    // 커서가 올라간 상태에서 아이템을 사용해 제거해도 툴팁을 닫는다.
    private void OnDisable()
    {
        if (tooltip != null)
            tooltip.Hide(this);
    }
}