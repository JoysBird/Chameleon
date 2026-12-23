using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// 별도 오브젝트를 등록하지 않아도 첫 씬 전에 언어 설정을 읽는다.
public sealed class WarriorLanguage : MonoBehaviour
{
    private const string Key = "Chameleon.Language";
    private static WarriorLanguage active;
    private bool english;
    public static bool IsEnglish => active && active.english;
    private TMP_FontAsset korean;
    private readonly HashSet<TMP_Text> pending = new HashSet<TMP_Text>();
    private readonly Dictionary<TMP_Text, string> original = new Dictionary<TMP_Text, string>();
    private readonly Dictionary<TMP_Text, string> shown = new Dictionary<TMP_Text, string>();
    private readonly List<Button> switches = new List<Button>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (active) return;
        var root = new GameObject("WarriorLanguage");
        DontDestroyOnLoad(root);
        active = root.AddComponent<WarriorLanguage>();
    }

    private readonly List<TMP_Text> batch = new List<TMP_Text>();

    private void Awake()
    {
        english = PlayerPrefs.GetString(Key, "ko") == "en";
        SceneManager.sceneLoaded += Loaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(Changed);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= Loaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(Changed);
        if (active == this) active = null;
    }

    // 현재 씬의 한글 폰트를 우선 사용한다. 기본 영문 폰트의 한글 깨짐을 방지한다.
    private void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            original.Clear();
            shown.Clear();
            switches.Clear();
            pending.Clear();
        }
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                if (label.font && (label.name == "VideoTitle" || (!korean && (label.font.HasCharacter('가') || label.text == "Start"))))
                    korean = label.font;

            foreach (var manager in root.GetComponentsInChildren<ResolutionManager>(true))
            {
                var panel = manager.transform.parent;
                if (panel && !panel.Find("LanguageSwitch")) AddSwitch(panel);
            }
        }
        Refresh();
    }

    // 기존 VideoPanel 오른쪽의 빈 공간에 언어 전환 버튼을 배치한다.
    private void AddSwitch(Transform parent)
    {
        var obj = new GameObject("LanguageSwitch", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = new Vector2(190f, -70f);
        rect.sizeDelta = new Vector2(350f, 88f);
        var background = obj.GetComponent<Image>();
        background.color = new Color32(52, 39, 33, 248);
        var button = obj.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(SwitchLanguage);
        switches.Add(button);

        var caption = new GameObject("LanguageLabel", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        caption.rectTransform.SetParent(rect, false);
        caption.rectTransform.anchorMin = Vector2.zero;
        caption.rectTransform.anchorMax = Vector2.one;
        caption.rectTransform.offsetMin = Vector2.one * 6;
        caption.rectTransform.offsetMax = -Vector2.one * 6;
        var title = parent.Find("VideoTitle");
        if (title && title.TryGetComponent(out TMP_Text sample) && sample.font) korean = sample.font;
        if (korean) caption.font = korean;
        caption.color = new Color32(255, 222, 155, 255);
        caption.fontSize = 32;
        caption.alignment = TextAlignmentOptions.Center;
        caption.raycastTarget = false;
    }

    // 저장 키는 원정 데이터와 독립적이다. 언어 변경 시 씬을 다시 불러오지 않는다.
    private void SwitchLanguage()
    {
        english = !english;
        PlayerPrefs.SetString(Key, english ? "en" : "ko");
        PlayerPrefs.Save();
        Refresh();
    }

    private void Refresh()
    {
        foreach (var button in switches)
            if (button) button.GetComponentInChildren<TMP_Text>(true).text =
                english ? "Language: English" : "언어: 한국어";
        // 그래픽 품질의 인덱스는 그대로 두고 보이는 이름만 바꾼다.
        if (Application.isMobilePlatform)
        {
            foreach (var manager in FindObjectsByType<ResolutionManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (manager && manager.TryGetComponent(out TMP_Dropdown dropdown) && dropdown.isActiveAndEnabled)
                {
                    var names = QualitySettings.names;
                    if (names.Length != dropdown.options.Count) continue;
                    for (int i = 0; i < names.Length; i++)
                        dropdown.options[i].text = Local(names[i]);
                    dropdown.RefreshShownValue();
                }
        }
        foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Apply(label);
        foreach (var label in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string translated = WarriorWords.Translate(label.text, english);
            if (translated != label.text) label.text = translated;
        }
    }

    // 나중에 만들어지는 손패, 적 예고, 툴팁은 텍스트가 바뀔 때만 처리한다.
    // 메시 생성 도중의 재진입을 피하기 위해 다음 LateUpdate에서 적용한다.
    private void Changed(Object obj)
    {
        if (obj is TMP_Text label && label) pending.Add(label);
    }

    private void LateUpdate()
    {
        if (pending.Count == 0) return;
        batch.Clear();
        batch.AddRange(pending);
        pending.Clear();
        foreach (var label in batch) if (label) Apply(label);
    }

    // 번역 전 원문을 기억해 동적으로 조합된 수치와 줄바꿈을 복원한다.
    private void Apply(TMP_Text label)
    {
        if (label.name == "LanguageLabel" || string.IsNullOrEmpty(label.text)) return;
        // 제작한 카드의 번역은 같은 이름의 다른 카드와 섞이지 않게 개별 데이터를 읽는다.
        if ((label.name == "CardName" || label.name == "CardOption") &&
            label.transform.parent && label.transform.parent.TryGetComponent(out CardUI owner) &&
            owner.cardData && !string.IsNullOrEmpty(owner.cardData.titleKo))
        {
            string face = owner.FaceText(label.name == "CardName", english);
            if (label.text != face) label.text = face;
            return;
        }
        // 피해량, 쿨타임 및 체력 숫자는 번역 대상에서 제외한다.
        if (char.IsDigit(label.text[0]) || label.text[0] == '-') return;
        string input = label.text;
        if (shown.TryGetValue(label, out string last) && last == input)
            input = original[label];
        string result = WarriorWords.Translate(input, english);
        // 승패 결과는 씬에 지정한 한글 폰트를 유지한다. 번역과 수치 갱신은 계속 처리한다.
        bool isRunResult = label.name == "ResultText" &&
            (label.TryGetComponent<VictoryResult>(out _) || label.TryGetComponent<DefeatResult>(out _));
        if (!isRunResult && !english && korean && label.font && label.font != korean && Regex.IsMatch(result, "[가-힣]") &&
            !label.font.HasCharacter('가'))
            label.font = korean;
        if (result == input && !original.ContainsKey(label)) return;
        original[label] = input;
        shown[label] = result;
        if (label.text == result) return;
        if (!label.enableAutoSizing && label.fontSize > 0)
        {
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.62f;
            label.enableAutoSizing = true;
        }
        label.text = result;
    }

    // 설정 패널을 다시 열 때 레거시 토글에도 현재 언어를 사용한다.
    public static string Local(string source)
    {
        return WarriorWords.Translate(source, active && active.english);
    }
}
