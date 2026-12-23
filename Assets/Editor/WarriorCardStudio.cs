using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 작업 중에는 복사본만 수정한다. 저장을 누르기 전까지 원본에 기록하지 않는다.
public sealed class WarriorCardStudio : EditorWindow
{
    const string DataDir = "Assets/04.Data/CardData";
    const string PrefabDir = "Assets/Prefabs/Card";
    const string Template = PrefabDir + "/Card_01.prefab";
    CardData source, draft;
    GameObject prefab;
    string search = "", fileName = "NewCard";
    Vector2 listScroll, formScroll;
    bool dirty, english;
    readonly List<CardData> cards = new List<CardData>();

    [MenuItem("Chameleon/카드 제작 도구")]
    static void Open()
    {
        var window = GetWindow<WarriorCardStudio>("카드 제작 도구");
        window.minSize = new Vector2(730, 530);
    }

    void OnEnable()
    {
        dirty = false;
        Scan();
        Load(null);
    }

    void OnDisable()
    {
        if (draft) DestroyImmediate(draft);
    }

    // 에셋 이름과 제작 도구에서 저장한 카드 이름으로 검색할 수 있게 목록을 갱신한다.
    void Scan()
    {
        cards.Clear();
        foreach (string id in AssetDatabase.FindAssets("t:CardData", new[] { DataDir }))
        {
            var card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(id));
            if (card) cards.Add(card);
        }
        cards.Sort((a,b) => string.CompareOrdinal(a.name, b.name));
    }

    static GameObject FindPrefab(CardData card)
    {
        if (card.displayPrefab) return card.displayPrefab;
        foreach (string id in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }))
        {
            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
            if (obj && obj.TryGetComponent(out CardUI ui) && ui.cardData == card) return obj;
        }
        return null;
    }

    // 기존 카드의 실제 표시 문구를 가져온다. 숫자만 있는 칸은 설명에서 제외한다.
    void Load(CardData card)
    {
        if (dirty && !EditorUtility.DisplayDialog("카드 변경", "저장하지 않은 내용을 버릴까요?", "버리기", "취소")) return;
        if (draft) DestroyImmediate(draft);
        source = card;
        draft = card ? Instantiate(card) : CreateInstance<CardData>();
        draft.hideFlags = HideFlags.HideAndDontSave;
        fileName = card ? card.name + "_Copy" : "NewCard";
        prefab = card ? FindPrefab(card) : null;
        if (prefab && string.IsNullOrEmpty(draft.titleKo))
        {
            var labels = prefab.GetComponentsInChildren<TMP_Text>(true);
            draft.titleKo = labels.FirstOrDefault(t => t.name == "CardName")?.text?.Trim() ?? card.name;
            draft.description = labels.FirstOrDefault(t => t.name.StartsWith("CardOption") &&
                !int.TryParse(t.text, out _))?.text?.Trim() ?? "";
            draft.artwork = prefab.transform.Find("CardIllust")?.GetComponent<Image>()?.sprite;
            draft.titleEn = Translate(draft.titleKo);
            draft.descriptionEn = Translate(draft.description);
        }
        dirty = false;
    }

    static string Translate(string ko)
    {
        string en = WarriorWords.Translate(ko, true);
        return en == ko ? "" : en;
    }

    static int Number(string label, int value) => Mathf.Max(0, EditorGUILayout.IntField(label, value));

    void OnGUI()
    {
        if (!draft) return;
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(175)))
            {
                if (GUILayout.Button("＋ 새 카드", GUILayout.Height(30))) Load(null);
                search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
                listScroll = EditorGUILayout.BeginScrollView(listScroll);
                foreach (var card in cards)
                {
                    if (!card) continue;
                    string label = string.IsNullOrEmpty(card.titleKo) ? card.name : card.titleKo;
                    if ((label + " " + card.name + " " + card.titleEn).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (GUILayout.Button((source == card ? "● " : "") + label, GUILayout.Height(25))) Load(card);
                }
                EditorGUILayout.EndScrollView();
                if (GUILayout.Button("목록 새로고침")) Scan();
            }
            formScroll = EditorGUILayout.BeginScrollView(formScroll);
            DrawForm();
            EditorGUILayout.EndScrollView();
            DrawPreview();
        }
    }

    // 효과 입력 범위는 전투 스크립트와 CardData의 제한을 따른다.
    void DrawForm()
    {
        EditorGUILayout.LabelField((source ? source.name : "새 카드") + (dirty ? "  *" : ""), EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        draft.artwork = (Sprite)EditorGUILayout.ObjectField("일러스트", draft.artwork, typeof(Sprite), false);
        draft.titleKo = EditorGUILayout.TextField("이름", draft.titleKo ?? "");
        draft.titleEn = EditorGUILayout.TextField("English", draft.titleEn ?? "");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("전투 효과", EditorStyles.boldLabel);
        draft.damage = Number("공격력", draft.damage);
        draft.block = Number("방어도", draft.block);
        draft.cooldownTurns = Number("쿨타임 (턴)", draft.cooldownTurns);
        draft.lifeStealPercent = EditorGUILayout.IntSlider("흡혈 (%)", draft.lifeStealPercent, 0, 100);
        draft.otherCooldownReduction = Number("다른 카드 쿨타임 감소", draft.otherCooldownReduction);
        draft.targetStunTurns = Number("상대 기절 (턴)", draft.targetStunTurns);
        draft.nextAttackBonus = Number("다음 공격 추가 피해", draft.nextAttackBonus);
        if (draft.lifeStealPercent > 0 && draft.damage == 0)
            EditorGUILayout.HelpBox("기본 공격력이 0이면 흡혈이 발동하지 않아.", MessageType.Warning);
        EditorGUILayout.Space();
        if (GUILayout.Button("효과 수치로 한·영 설명 다시 쓰기"))
        {
            draft.description = Describe(false);
            draft.descriptionEn = Describe(true);
            dirty = true;
        }
        EditorGUILayout.LabelField("한국어 설명");
        draft.description = EditorGUILayout.TextArea(draft.description ?? "", GUILayout.MinHeight(42));
        EditorGUILayout.LabelField("English description");
        draft.descriptionEn = EditorGUILayout.TextArea(draft.descriptionEn ?? "", GUILayout.MinHeight(42));
        if (EditorGUI.EndChangeCheck()) dirty = true;
    }

    string Describe(bool en)
    {
        var lines = new List<string>();
        int heal = draft.lifeStealPercent, cd = draft.otherCooldownReduction;
        int stun = draft.targetStunTurns, bonus = draft.nextAttackBonus;
        if (heal > 0) lines.Add(en ? $"Lifesteal {heal}%" : $"흡혈 {heal}%");
        if (cd > 0) lines.Add(en ? $"Other cooldowns -{cd}" : $"다른 카드 쿨타임 -{cd}");
        if (stun > 0) lines.Add(en ? $"Stun for {stun} turn(s)" : $"상대 기절 {stun}턴");
        if (bonus > 0) lines.Add(en ? $"Next attack +{bonus}" : $"다음 공격 +{bonus}");
        return string.Join(" · ", lines);
    }

    // 미리보기는 내용 확인용이다. 실제 크기와 줄바꿈은 게임 뷰에서 확인한다.
    void DrawPreview()
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.Width(210)))
        {
            english = GUILayout.Toolbar(english ? 1 : 0, new[] { "한국어", "English" }) == 1;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var center = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
                GUILayout.Label(english && !string.IsNullOrWhiteSpace(draft.titleEn) ? draft.titleEn : draft.titleKo ?? "", center);
                var rect = GUILayoutUtility.GetRect(196, 125);
                EditorGUI.DrawRect(rect, new Color(0.12f, 0.10f, 0.09f));
                if (draft.artwork)
                {
                    var image = AssetPreview.GetAssetPreview(draft.artwork);
                    if (image) GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit);
                    else if (AssetPreview.IsLoadingAssetPreview(draft.artwork.GetInstanceID())) Repaint();
                }
                GUILayout.Label(english ? $"ATK {draft.damage}   DEF {draft.block}   CD {draft.cooldownTurns}" :
                    $"공격 {draft.damage}   방어 {draft.block}   쿨 {draft.cooldownTurns}", center);
                GUILayout.Label(english && !string.IsNullOrWhiteSpace(draft.descriptionEn) ?
                    draft.descriptionEn : draft.description ?? "", EditorStyles.wordWrappedLabel, GUILayout.Height(76));
            }
            EditorGUILayout.LabelField("새 파일 이름 (확장자 제외)");
            fileName = EditorGUILayout.TextField(fileName);
            bool valid = draft.artwork && !string.IsNullOrWhiteSpace(draft.titleKo);
            if (!valid) EditorGUILayout.HelpBox("한국어 이름과 일러스트를 넣어 주세요.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!valid))
            {
                if (GUILayout.Button(source ? "복제본 만들기" : "카드 만들기", GUILayout.Height(32))) Save(true);
                using (new EditorGUI.DisabledScope(!source || !prefab))
                    if (GUILayout.Button("원본에 저장", GUILayout.Height(28))) Save(false);
            }
            if (source && GUILayout.Button("데이터 위치 보기")) EditorGUIUtility.PingObject(source);
            if (prefab && GUILayout.Button("프리팹 위치 보기")) EditorGUIUtility.PingObject(prefab);
            EditorGUILayout.HelpBox("적에게 추가하려면 EnemyCard의 Cards에 카드 데이터를 넣어 주세요. 적은 쿨타임 감소를 사용하지 않습니다.", MessageType.Info);
        }
    }

    void Save(bool create)
    {
        try
        {
            CardData saved;
            if (create) saved = CreatePair();
            else
            {
                if (!EditorUtility.DisplayDialog("원본 저장", source.name + "을 사용하는 모든 카드에 적용됩니다. 실행할 때 카드 하단에 공격·방어·설명을 함께 표시합니다.", "저장", "취소")) return;
                Undo.RecordObject(source, "카드 수정");
                EditorUtility.CopySerializedManagedFieldsOnly(draft, source);
                source.displayPrefab = prefab;
                EditorUtility.SetDirty(source);
                AssetDatabase.SaveAssetIfDirty(source);
                saved = source;
            }
            dirty = false;
            Scan();
            Load(saved);
            EditorGUIUtility.PingObject(saved);
            ShowNotification(new GUIContent("저장 완료  " + saved.name));
        }
        catch (Exception error)
        {
            EditorUtility.DisplayDialog("카드 저장 오류", error.Message, "확인");
        }
    }

    // 새 데이터와 독립 프리팹을 한 쌍으로 만든다. 이미 있는 파일은 덮어쓰지 않는다.
    CardData CreatePair()
    {
        string id = fileName.Trim();
        if (id.Length == 0 || id.Length > 80 || id.Any(c => !char.IsLetterOrDigit(c) && c != '_' && c != '-'))
            throw new InvalidOperationException("파일 이름에는 한글, 영문, 숫자, 밑줄, 하이픈을 사용해 주세요.");
        string dataPath = DataDir + "/" + id + ".asset";
        string prefabPath = PrefabDir + "/" + id + ".prefab";
        foreach (string path in new[] { dataPath, prefabPath })
            if (System.IO.File.Exists(path) || AssetDatabase.GenerateUniqueAssetPath(path) != path)
                throw new InvalidOperationException("이미 사용하는 파일 이름입니다. 다른 이름을 입력해 주세요.");

        GameObject root = PrefabUtility.LoadPrefabContents(Template);
        CardData data = null;
        bool madePrefab = false;
        try
        {
            if (!root.TryGetComponent(out CardUI ui) || !root.transform.Find("CardName") ||
                !root.transform.Find("CardOption") || !root.transform.Find("CardIllust"))
                throw new InvalidOperationException("Card_01의 카드 구성 요소를 확인해 주세요.");
            data = CreateInstance<CardData>();
            EditorUtility.CopySerializedManagedFieldsOnly(draft, data);
            data.displayPrefab = null;
            AssetDatabase.CreateAsset(data, dataPath);
            if (!AssetDatabase.Contains(data)) throw new InvalidOperationException("카드 데이터 생성 실패");
            root.name = id;
            ui.cardData = data;
            ui.ApplyCardFace();
            var result = PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out madePrefab);
            if (!madePrefab || !result || result.GetComponent<CardUI>().cardData != data)
                throw new InvalidOperationException("프리팹 연결 실패");
            data.displayPrefab = result;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            return data;
        }
        catch
        {
            if (madePrefab) AssetDatabase.DeleteAsset(prefabPath);
            if (data && AssetDatabase.GetAssetPath(data) == dataPath) AssetDatabase.DeleteAsset(dataPath);
            else if (data && !AssetDatabase.Contains(data)) DestroyImmediate(data);
            throw;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
