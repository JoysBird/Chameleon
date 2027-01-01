using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 캐릭터의 월드 좌표를 전투 씬의 오버레이 캔버스로 변환한다.
internal sealed class BattleStatusRow
{
    private const float Width = 112f, Step = 64f, Gap = 10f, Margin = 10f;
    private readonly RectTransform canvas;
    private readonly RectTransform root;
    private readonly RectTransform[] badges = new RectTransform[3];
    private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3];
    private SpriteRenderer body;
    private Transform owner;
    private int armor = -1, bonus = -1, stun = -1;

    public BattleStatusRow(RectTransform canvas, string name, Sprite shield, Sprite sword, Sprite stars)
    {
        this.canvas = canvas;
        root = MakeRect(name, canvas, Width, 60);
        root.SetAsFirstSibling();
        Add(0, "Armor", shield);
        Add(1, "Attack bonus", sword);
        Add(2, "Stun turns", stars);
        root.gameObject.SetActive(false);
    }

    private static RectTransform MakeRect(string name, RectTransform parent, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private void Add(int i, string name, Sprite art)
    {
        var badge = badges[i] = MakeRect(name, root, Width, 60);
        var plate = badge.gameObject.AddComponent<Image>();
        plate.sprite = art;
        plate.raycastTarget = false;
        var rect = MakeRect("Value", badge, 49, 40);
        rect.anchoredPosition = new Vector2(20, 1);
        var text = labels[i] = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(255, 250, 227, 255);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16;
        text.fontSizeMax = 34;
    }

    public void Hide()
    {
        if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
    }

    public void DrawPlayer(Transform actor, Camera camera, float offset, int block, int attack, int turns)
    {
        if (!actor || !camera || block == 0 && attack == 0 && turns == 0) { Hide(); return; }
        if (actor != owner || !body)
        {
            owner = actor;
            body = BattleImpact.FindBody(actor);
        }
        if (!body) { Hide(); return; }

        var bounds = body.bounds;
        var edge = bounds.center + Vector3.up * (bounds.size.y * offset);
        edge.x = bounds.min.x;
        Draw(camera.WorldToScreenPoint(edge), false, block, attack, turns);
    }

    public void DrawEnemy(EnemyCardUI preview, Camera camera, int block, int attack, int turns)
    {
        if (!preview || !preview.cardParent || !camera) { Hide(); return; }
        // 카드와 상태 표시를 한 묶음으로 유지하고 좁은 화면에서만 예고 위치를 보정한다.
        float rightLimit = Screen.safeArea.xMax - (Width + Gap + Margin) * canvas.lossyScale.x;
        var edge = preview.AlignStatusEdge(camera, rightLimit);
        Draw(edge, true, block, attack, turns);
    }

    private void Draw(Vector3 screen, bool right, int block, int attack, int turns)
    {
        int count = (block > 0 ? 1 : 0) + (attack > 0 ? 1 : 0) + (turns > 0 ? 1 : 0);
        if (count == 0 || screen.z <= 0) { Hide(); return; }
        var safe = Screen.safeArea;
        float scale = canvas.lossyScale.x;
        float halfHeight = (60 + (count - 1) * Step) * 0.5f;
        float padX = (Width * 0.5f + Margin) * scale;
        float padY = (halfHeight + Margin) * scale;
        screen.x += (right ? 1 : -1) * (Width * 0.5f + Gap) * scale;
        screen.x = Mathf.Clamp(screen.x, safe.xMin + padX, safe.xMax - padX);
        screen.y = Mathf.Clamp(screen.y, safe.yMin + padY, safe.yMax - padY);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var point))
        {
            Hide();
            return;
        }
        root.localPosition = point;


        if (armor != block || bonus != attack || stun != turns)
        {
            armor = block;
            bonus = attack;
            stun = turns;
            float y = (count - 1) * Step * 0.5f;
            for (int i = 0; i < badges.Length; i++)
            {
                int value = i == 0 ? armor : i == 1 ? bonus : stun;
                badges[i].gameObject.SetActive(value > 0);
                if (value <= 0) continue;
                labels[i].text = i == 1 ? "+" + value : value.ToString();
                badges[i].anchoredPosition = new Vector2(0, y);
                y -= Step;
            }
        }
        if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
    }

    public void Dispose()
    {
        if (root) Object.Destroy(root.gameObject);
    }
}
