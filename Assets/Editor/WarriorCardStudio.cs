using System;
// 예외를 나타내는 Exception과 문자열 비교 방식을 지정하는 StringComparison을 사용한다.
using System.Collections.Generic;
// 카드 목록에 쓰는 제네릭 컬렉션 List<T>를 가져온다.
using System.Linq;
// 조건에 맞는 첫 항목을 찾는 FirstOrDefault와 조건을 검사하는 Any를 사용한다.
using TMPro;
// 카드 프리팹에서 TextMesh Pro의 공통 텍스트 형식인 TMP_Text를 찾을 때 쓴다.
using UnityEditor;
// EditorWindow, AssetDatabase 등 Unity 에디터 전용 기능을 가져온다.
using UnityEngine;
// GameObject, Sprite, Vector2 등 Unity의 기본 자료형을 사용한다.
using UnityEngine.UI;
// 카드 일러스트를 표시하는 UI 컴포넌트 Image를 사용한다.

public sealed class WarriorCardStudio : EditorWindow
// 작업 중에는 복사본만 수정한다. 저장을 누르기 전까지 원본에 기록하지 않는다.
// EditorWindow를 상속해 독립된 편집 창을 만든다. sealed는 이 클래스를 다시 상속할 수 없게 한다.
{
    const string DataDir = "Assets/04.Data/CardData";
    // const는 실행 중 바뀌지 않는 값이다. DataDir은 카드 데이터를 검색하고 저장할 폴더다.
    const string PrefabDir = "Assets/Prefabs/Card";
    // PrefabDir은 카드 모양과 UI가 들어 있는 프리팹의 검색 및 저장 위치다.
    const string Template = PrefabDir + "/Card_01.prefab";
    // Template은 새 카드를 만들 때 기본 배치와 버튼을 가져올 원본 프리팹의 경로다.
    CardData source, draft;
    // source는 프로젝트에 있는 원본이고 draft는 입력창에서만 수정하는 임시 CardData다.
    GameObject prefab;
    // prefab은 선택한 원본 카드에 연결된 프리팹이다. 새 카드라면 아직 연결된 대상이 없다.
    string search = "", fileName = "NewCard";
    // search는 목록의 검색어다. fileName은 새로 저장할 파일의 확장자를 제외한 이름이다.
    Vector2 listScroll, formScroll;
    // 두 Vector2는 각각 왼쪽 카드 목록과 가운데 입력 영역의 가로·세로 스크롤 위치를 기억한다.
    bool dirty, english;
    // dirty는 미저장 변경 여부를, english는 미리보기에서 영어를 선택했는지를 나타낸다.
    readonly List<CardData> cards = new List<CardData>();
    // CardData만 담는 빈 목록을 만든다. readonly여도 목록 안의 항목은 추가하거나 지울 수 있다.

    [MenuItem("Chameleon/카드 제작 도구")]
    // 대괄호 속 MenuItem은 Unity의 상단 메뉴와 바로 아래 메서드를 연결한다.
    static void Open()
    // 메뉴를 클릭하면 호출된다. static이므로 창을 먼저 만들지 않아도 이 메서드를 실행할 수 있다.
    {
        var window = GetWindow<WarriorCardStudio>("카드 제작 도구");
        // 이미 열린 창을 찾거나 새로 만든다. var는 반환값에 맞춰 window의 자료형을 추론한다.
        window.minSize = new Vector2(730, 530);
        // 창을 줄여도 너비 730, 높이 530보다 작아지지 않게 한다.
    }

    void OnEnable()
    // Unity가 이 창을 활성화하거나 스크립트를 다시 불러올 때 편집 상태를 초기화한다.
    {
        dirty = false;
        // 처음에는 저장할 변경 사항이 없으므로 false로 둔다.
        Scan();
        // 프로젝트에 저장된 카드를 읽어 왼쪽 목록을 채운다.
        Load(null);
        // null은 선택한 원본이 없다는 뜻이다. 빈 카드로 편집을 시작한다.
    }

    void OnDisable()
    // 창이 닫히거나 스크립트가 다시 로드되어 이 창이 비활성화될 때 호출된다.
    {
        if (draft) DestroyImmediate(draft);
        // 임시 객체가 아직 존재하면 즉시 해제한다. 저장하지 않은 입력도 이때 사라진다.
    }

    void Scan()
    // 에셋 이름과 제작 도구에서 저장한 카드 이름으로 검색할 수 있게 목록을 갱신한다.
    // 카드 폴더를 다시 읽고 검색에 사용할 목록을 만든다.
    {
        cards.Clear();
        // 이전 검색 결과를 목록에서 비운다. 디스크에 있는 카드 파일은 그대로 남는다.
        foreach (string id in AssetDatabase.FindAssets("t:CardData", new[] { DataDir }))
        // t:CardData로 자료형을 제한하고 DataDir 아래에서 찾은 에셋의 고유 식별자(GUID)를 하나씩 꺼낸다.
        {
            var card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(id));
            // GUID를 프로젝트 경로로 바꾼 뒤 해당 경로에서 CardData 에셋을 불러온다.
            if (card) cards.Add(card);
            // 불러오기에 성공한 Unity 객체만 목록 끝에 추가한다.
        }
        cards.Sort((a,b) => string.CompareOrdinal(a.name, b.name));
        // a와 b는 비교할 두 카드다. => 뒤의 비교 결과를 이용해 에셋 이름을 문자 코드 순으로 정렬한다.
    }

    static GameObject FindPrefab(CardData card)
    // 입력받은 카드와 연결된 프리팹을 찾는다. 창의 상태가 필요 없는 static 메서드다.
    {
        if (card.displayPrefab) return card.displayPrefab;
        // 데이터에 프리팹이 직접 연결되어 있으면 검색을 생략하고 바로 반환한다.
        foreach (string id in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }))
        // 직접 연결이 없는 예전 카드는 지정된 폴더 아래의 프리팹을 하나씩 검사한다.
        {
            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
            // 프리팹의 GUID를 경로로 변환한 뒤 루트 GameObject를 읽어 온다.
            if (obj && obj.TryGetComponent(out CardUI ui) && ui.cardData == card) return obj;
            // &&는 왼쪽부터 검사한다. 루트에서 찾은 CardUI를 ui에 담고 같은 카드를 참조할 때만 반환한다.
        }
        return null;
        // 끝까지 일치하는 프리팹을 찾지 못했다는 뜻으로 null을 반환한다.
    }

    void Load(CardData card)
    // 기존 카드의 실제 표시 문구를 가져온다. 숫자만 있는 칸은 설명에서 제외한다.
    // 선택한 카드를 편집기에 불러온다. card가 null이면 신규 작성 모드로 전환한다.
    {
        if (dirty && !EditorUtility.DisplayDialog("카드 변경", "저장하지 않은 내용을 버릴까요?", "버리기", "취소")) return;
        // 수정 중일 때만 확인창을 띄운다. 취소하면 !가 참이 되어 return으로 현재 편집 상태를 유지한다.
        if (draft) DestroyImmediate(draft);
        // 카드 전환이 확정되면 이전의 임시 복사본을 메모리에서 해제한다.
        source = card;
        // 원본에 저장할 때 대상을 찾을 수 있도록 선택한 카드의 참조를 보관한다.
        draft = card ? Instantiate(card) : CreateInstance<CardData>();
        // 조건 ? A : B 형식이다. 기존 카드면 복제하고 새 카드면 빈 ScriptableObject를 만든다.
        draft.hideFlags = HideFlags.HideAndDontSave;
        // 임시 데이터는 일반 편집 화면에서 숨기고 씬이나 프로젝트에 자동 저장되지 않게 한다.
        fileName = card ? card.name + "_Copy" : "NewCard";
        // 복제할 때는 원본 이름에 _Copy를 붙이고, 신규 작성 시에는 NewCard를 제안한다.
        prefab = card ? FindPrefab(card) : null;
        // 기존 카드는 연결된 프리팹을 찾고 신규 카드는 연결을 비워 둔다.
        if (prefab && string.IsNullOrEmpty(draft.titleKo))
        // 프리팹은 있지만 한국어 이름 필드가 비어 있을 때만 예전 UI에서 정보를 복원한다.
        {
            var labels = prefab.GetComponentsInChildren<TMP_Text>(true);
            // true를 전달해 비활성 자식까지 포함한 모든 TMP 텍스트 컴포넌트를 배열로 가져온다.
            draft.titleKo = labels.FirstOrDefault(t => t.name == "CardName")?.text?.Trim() ?? card.name;
            // CardName의 앞뒤 공백을 뺀다. ?.는 null에서 접근을 멈추고 ??는 결과가 null이면 에셋 이름을 쓴다.
            draft.description = labels.FirstOrDefault(t => t.name.StartsWith("CardOption") &&
            // t는 검사 중인 텍스트다. 이름이 CardOption으로 시작하고 다음 줄의 조건도 만족하는 첫 항목을 찾는다.
                !int.TryParse(t.text, out _))?.text?.Trim() ?? "";
                // 정수로 읽히는 숫자 칸은 제외한다. out _로 변환값은 버리고 설명이 없으면 빈 문자열을 쓴다.
            draft.artwork = prefab.transform.Find("CardIllust")?.GetComponent<Image>()?.sprite;
            // CardIllust 자식의 Image에서 일러스트를 가져온다. 자식이나 Image가 없으면 null이 된다.
            draft.titleEn = Translate(draft.titleKo);
            // 기존 한국어 카드 이름에 대응하는 영어 이름을 번역표에서 찾는다.
            draft.descriptionEn = Translate(draft.description);
            // 기존 설명에도 같은 번역표를 적용해 영어 설명 칸을 채운다.
        }
        dirty = false;
        // 불러오기를 마쳤으므로 아직 사용자가 수정한 내용은 없다.
    }

    static string Translate(string ko)
    // 한국어 원문을 받아 영어 입력란에 넣을 문자열을 반환한다.
    {
        string en = WarriorWords.Translate(ko, true);
        // 두 번째 인수 true는 WarriorWords에서 영어 문구를 요청한다는 뜻이다.
        return en == ko ? "" : en;
        // 번역 결과가 원문과 같으면 영어 입력란을 비우고, 다르면 번역 결과를 반환한다.
    }

    static int Number(string label, int value) => Mathf.Max(0, EditorGUILayout.IntField(label, value));
    // label은 항목 이름, value는 현재 값이다. IntField가 돌려준 값과 0 중 큰 쪽을 반환해 음수를 막는다.

    void OnGUI()
    // Unity가 이 창을 그리거나 입력 이벤트를 처리할 때마다 호출하는 IMGUI 메서드다.
    {
        if (!draft) return;
        // 임시 카드가 준비되지 않았으면 아래에서 필드에 접근하지 않도록 바로 종료한다.
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        // 실행 중이거나 플레이 모드에 진입할 때 편집을 막는다. using 범위를 벗어나면 이전 상태로 돌아간다.
        using (new EditorGUILayout.HorizontalScope())
        // 이 범위의 목록, 입력창, 미리보기를 왼쪽에서 오른쪽 순서로 배치한다.
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(175)))
            // 왼쪽에 너비 175의 상자를 만들고 그 안의 검색창과 버튼을 위에서 아래로 배치한다.
            {
                if (GUILayout.Button("＋ 새 카드", GUILayout.Height(30))) Load(null);
                // 높이 30의 새 카드 버튼이 눌린 경우에만 빈 편집본을 불러온다.
                search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
                // 검색창에 현재 검색어를 표시하고 사용자가 고친 문자열을 다시 search에 넣는다.
                listScroll = EditorGUILayout.BeginScrollView(listScroll);
                // 이전 스크롤 위치에서 목록을 그리고 새 위치를 다음 화면 갱신에 사용하도록 저장한다.
                foreach (var card in cards)
                // 목록 안에서 카드를 하나씩 꺼내 검색 결과 버튼을 만든다.
                {
                    if (!card) continue;
                    // 프로젝트에서 이미 삭제된 카드라면 continue로 이번 항목만 건너뛴다.
                    string label = string.IsNullOrEmpty(card.titleKo) ? card.name : card.titleKo;
                    // 버튼에 한국어 이름을 표시한다. 이름이 비어 있는 카드는 에셋 이름으로 대신한다.
                    if ((label + " " + card.name + " " + card.titleEn).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    // 표시명, 에셋명, 영어명을 합쳐 대소문자 구분 없이 검색한다. 위치가 음수이면 검색어가 없으므로 건너뛴다.
                    if (GUILayout.Button((source == card ? "● " : "") + label, GUILayout.Height(25))) Load(card);
                    // 원본으로 선택된 카드 앞에 ●를 붙인다. 버튼을 누르면 해당 카드를 편집기에 불러온다.
                }
                EditorGUILayout.EndScrollView();
                // 목록의 스크롤 범위를 닫아 아래의 새로고침 버튼은 스크롤되지 않게 한다.
                if (GUILayout.Button("목록 새로고침")) Scan();
                // 새로고침 버튼을 누르면 프로젝트의 카드 목록을 다시 검색한다.
            }
            formScroll = EditorGUILayout.BeginScrollView(formScroll);
            // 가운데 편집 영역에는 목록과 독립된 스크롤 위치를 사용한다.
            DrawForm();
            // 카드 이름, 일러스트, 전투 수치와 설명을 편집하는 화면을 그린다.
            EditorGUILayout.EndScrollView();
            // 편집 영역의 스크롤을 끝낸다. 오른쪽 미리보기는 이 영역에 포함되지 않는다.
            DrawPreview();
            // 현재 임시 카드의 미리보기와 저장 버튼을 그린다.
        }
    }

    void DrawForm()
    // 효과 입력 범위는 전투 스크립트와 CardData의 제한을 따른다.
    // 가운데 입력 영역을 구성하고 입력값을 draft에 반영한다.
    {
        EditorGUILayout.LabelField((source ? source.name : "새 카드") + (dirty ? "  *" : ""), EditorStyles.boldLabel);
        // 굵은 제목으로 원본 이름이나 새 카드를 표시한다. 저장하지 않은 변경이 있으면 *를 덧붙인다.
        EditorGUI.BeginChangeCheck();
        // 이 지점부터 EndChangeCheck까지 사용자가 입력값을 변경했는지 추적한다.
        draft.artwork = (Sprite)EditorGUILayout.ObjectField("일러스트", draft.artwork, typeof(Sprite), false);
        // Sprite만 받을 수 있는 선택 칸이다. 마지막 false는 씬 오브젝트를 연결하지 못하게 한다.
        draft.titleKo = EditorGUILayout.TextField("이름", draft.titleKo ?? "");
        // 한국어 이름을 한 줄로 편집한다. 기존 값이 null이면 빈 문자열로 시작한다.
        draft.titleEn = EditorGUILayout.TextField("English", draft.titleEn ?? "");
        // 영어 이름을 별도로 입력받아 같은 임시 카드에 저장한다.
        EditorGUILayout.Space();
        // 이름 영역과 전투 효과 영역 사이에 여백을 넣는다.
        EditorGUILayout.LabelField("전투 효과", EditorStyles.boldLabel);
        // 전투 효과 항목이 시작되는 위치에 굵은 소제목을 표시한다.
        draft.damage = Number("공격력", draft.damage);
        // 상대에게 줄 기본 피해량을 0 이상의 정수로 입력받는다.
        draft.block = Number("방어도", draft.block);
        // 카드를 사용한 쪽이 얻는 방어도를 입력받는다.
        draft.cooldownTurns = Number("쿨타임 (턴)", draft.cooldownTurns);
        // 플레이어가 카드를 다시 쓸 수 있을 때까지의 턴 수를 입력받는다.
        draft.lifeStealPercent = EditorGUILayout.IntSlider("흡혈 (%)", draft.lifeStealPercent, 0, 100);
        // 정수 슬라이더로 실제 입힌 피해의 몇 퍼센트를 회복할지 0부터 100까지 선택한다.
        draft.otherCooldownReduction = Number("다른 카드 쿨타임 감소", draft.otherCooldownReduction);
        // 사용한 카드 외에 다른 손패의 남은 쿨타임을 몇 턴 줄일지 설정한다.
        draft.targetStunTurns = Number("상대 기절 (턴)", draft.targetStunTurns);
        // 카드 사용자의 상대가 행동을 쉬게 되는 턴 수를 입력받는다.
        draft.nextAttackBonus = Number("다음 공격 추가 피해", draft.nextAttackBonus);
        // 다음에 기본 피해가 있는 공격을 할 때 더해 줄 피해량을 입력받는다.
        if (draft.lifeStealPercent > 0 && draft.damage == 0)
        // 흡혈 비율은 양수인데 기본 공격력이 0인지 검사한다.
            EditorGUILayout.HelpBox("기본 공격력이 0이면 흡혈이 발동하지 않아.", MessageType.Warning);
            // 바로 위 조건을 만족할 때만 경고를 띄운다. 경고가 저장을 차단하지는 않는다.
        EditorGUILayout.Space();
        // 전투 수치와 설명 편집 영역 사이에 여백을 만든다.
        draft.manualDescription = EditorGUILayout.Toggle("설명 직접 작성", draft.manualDescription);
        // 자동 모드에서는 수치를 바꾸는 즉시 양쪽 언어가 갱신된다.
        // 체크하면 직접 입력 모드, 해제하면 수치에 따른 자동 설명 모드가 된다.
        if (GUILayout.Button("효과 수치로 한·영 설명 다시 쓰기"))
        // 이 버튼을 누르면 수동으로 적어 둔 문장도 아래 두 줄에서 자동 설명으로 교체된다.
        {
            RefreshDescription();
            // 현재 전투 수치를 기준으로 한국어와 영어 설명을 모두 다시 작성한다.
            dirty = true;
            // 설명을 새로 작성했으므로 아직 저장하지 않은 변경이 있다고 표시한다.
        }
        if (draft.manualDescription)
        // 직접 작성 옵션이 켜져 있으면 두 언어의 입력창을 보여 준다.
        {
            EditorGUILayout.LabelField("한국어 설명");
            // 첫 번째 여러 줄 입력란 위에 한국어 설명이라는 제목을 붙인다.
            draft.description = EditorGUILayout.TextArea(draft.description ?? "", GUILayout.MinHeight(58));
            // 높이 58 이상인 여러 줄 입력란을 만든다. Enter로 입력한 줄바꿈도 문자열에 저장한다.
            EditorGUILayout.LabelField("English description");
            // 두 번째 입력란이 영어 설명용임을 표시한다.
            draft.descriptionEn = EditorGUILayout.TextArea(draft.descriptionEn ?? "", GUILayout.MinHeight(58));
            // 여러 줄로 적은 영어 설명을 한국어 설명과 별개로 저장한다.
        }
        else
        // 직접 작성 옵션이 꺼져 있으면 자동 설명을 표시하는 분기로 들어간다.
        {
            RefreshDescription();
            // 수치 변경을 놓치지 않도록 화면을 그릴 때마다 두 설명을 다시 계산한다.
            EditorGUILayout.HelpBox(draft.description + "\n\n" + draft.descriptionEn, MessageType.None);
            // 두 설명 사이에 \n\n으로 빈 줄을 넣고 별도 아이콘이 없는 안내 상자에 보여 준다.
        }
        if (EditorGUI.EndChangeCheck()) dirty = true;
        // 변경 감시를 마친다. 입력값이 하나라도 바뀌었다면 저장이 필요한 상태로 표시한다.
    }

    void RefreshDescription()
    // 기존 에셋의 설명 필드에도 게임에서 사용하는 문장을 저장한다.
    // 화면과 저장 과정에서 공통으로 호출하는 설명 갱신 메서드다.
    {
        draft.description = draft.DescribeEffects(false);
        // false를 넘겨 CardData가 만든 한국어 효과 문장을 한국어 설명 필드에 넣는다.
        draft.descriptionEn = draft.DescribeEffects(true);
        // true를 넘겨 같은 수치로 만든 영어 효과 문장을 영어 설명 필드에 넣는다.
    }

    void DrawPreview()
    // 미리보기는 내용 확인용이다. 실제 크기와 줄바꿈은 게임 뷰에서 확인한다.
    // 오른쪽 영역에 카드 내용과 파일 저장에 필요한 조작 항목을 표시한다.
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.Width(210)))
        // 미리보기와 저장 버튼을 너비 210의 세로 영역에 배치한다.
        {
            english = GUILayout.Toolbar(english ? 1 : 0, new[] { "한국어", "English" }) == 1;
            // 한국어 탭은 0, 영어 탭은 1이다. 선택 결과가 1일 때만 미리보기를 영어로 바꾼다.
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            // 카드 이름, 이미지, 설명이 한 묶음으로 보이도록 상자 안에 배치한다.
            {
                var center = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
                // 기존 굵은 글씨 스타일을 복사하고 글자를 가로와 세로 모두 중앙에 맞춘다.
                GUILayout.Label(english && !string.IsNullOrWhiteSpace(draft.titleEn) ? draft.titleEn : draft.titleKo ?? "", center);
                // 영어 모드이고 영어 이름이 있을 때만 영어를 표시한다. 그 외에는 한국어 이름을 사용한다.
                var rect = GUILayoutUtility.GetRect(196, 125);
                // 일러스트를 그릴 너비 196, 높이 125의 사각형 위치를 레이아웃에서 받아 온다.
                EditorGUI.DrawRect(rect, new Color(0.12f, 0.10f, 0.09f));
                // 미리보기 이미지의 투명한 부분이 잘 보이도록 사각형을 어두운 갈색으로 채운다.
                if (draft.artwork)
                // 일러스트가 연결된 경우에만 미리보기 이미지를 요청한다.
                {
                    var image = AssetPreview.GetAssetPreview(draft.artwork);
                    // Unity가 이 Sprite에 대해 생성한 미리보기 텍스처를 요청한다. 생성 중에는 null일 수 있다.
                    if (image) GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit);
                    // 텍스처가 준비되면 원본 비율을 유지하며 사각형 안에 전부 들어오도록 그린다.
                    else if (AssetPreview.IsLoadingAssetPreview(draft.artwork.GetInstanceID())) Repaint();
                    // 아직 생성 중이면 에셋의 인스턴스 ID로 상태를 확인하고 Repaint로 다시 그리기를 요청한다.
                }
                var body = new GUIStyle(EditorStyles.wordWrappedLabel)
                // 긴 설명이 가로 공간에 맞춰 줄바꿈되도록 기본 스타일을 복사한다.
                {
                    alignment = TextAnchor.MiddleCenter
                    // 객체 초기화 구문으로 설명의 가로·세로 정렬을 가운데로 지정한다.
                };
                GUILayout.Label(draft.EffectText(english), body, GUILayout.MinHeight(76));
                // 선택한 언어의 실제 효과 문장을 받아 최소 높이 76의 영역에 표시한다.
            }
            EditorGUILayout.LabelField("새 파일 이름 (확장자 제외)");
            // 새 파일 이름을 입력할 때 확장자는 생략하도록 안내한다.
            fileName = EditorGUILayout.TextField(fileName);
            // 새 카드 또는 복제본을 저장할 파일 이름을 받는다. 기존 에셋 이름을 바꾸지는 않는다.
            bool valid = draft.artwork && !string.IsNullOrWhiteSpace(draft.titleKo);
            // 일러스트가 있고 한국어 이름에 공백 이외의 문자가 있어야 valid가 참이 된다.
            if (!valid) EditorGUILayout.HelpBox("한국어 이름과 일러스트를 넣어 주세요.", MessageType.Info);
            // 필수 입력이 부족하면 채워야 할 항목을 안내한다.
            using (new EditorGUI.DisabledScope(!valid))
            // valid가 거짓일 때 이 범위 안의 생성 및 저장 버튼을 비활성화한다.
            {
                if (GUILayout.Button(source ? "복제본 만들기" : "카드 만들기", GUILayout.Height(32))) Save(true);
                // 선택된 원본에 따라 버튼 문구를 바꾼다. 두 경우 모두 true를 넘겨 새 파일을 만든다.
                using (new EditorGUI.DisabledScope(!source || !prefab))
                // 원본 데이터나 연결된 프리팹 중 하나라도 없으면 원본 저장 버튼을 추가로 잠근다.
                    if (GUILayout.Button("원본에 저장", GUILayout.Height(28))) Save(false);
                    // false를 넘겨 기존 카드 데이터를 수정하는 저장 경로를 선택한다.
            }
            if (source && GUILayout.Button("데이터 위치 보기")) EditorGUIUtility.PingObject(source);
            // 원본이 있고 버튼을 누르면 Project 창에서 해당 카드 데이터의 위치를 강조한다.
            if (prefab && GUILayout.Button("프리팹 위치 보기")) EditorGUIUtility.PingObject(prefab);
            // 연결된 프리팹이 있고 버튼을 누르면 Project 창에서 그 프리팹을 강조한다.
            EditorGUILayout.HelpBox("적에게 추가하려면 EnemyCard의 Cards에 카드 데이터를 넣어 주세요. 적은 쿨타임 감소를 사용하지 않습니다.", MessageType.Info);
            // 적에게 카드를 등록하는 방법과 적에게 적용되지 않는 효과를 안내한다.
        }
    }

    void Save(bool create)
    // create가 true면 새 에셋을 만들고 false면 선택한 원본 데이터를 수정한다.
    {
        try
        // 저장 과정에서 발생하는 예외를 아래 catch에서 처리할 수 있게 범위를 연다.
        {
            if (!draft.manualDescription) RefreshDescription();
            // 자동 설명 모드라면 저장 직전의 수치를 기준으로 설명을 갱신한다.
            CardData saved;
            // 어느 저장 방식을 사용하든 최종적으로 저장된 카드를 saved에 담는다.
            if (create) saved = CreatePair();
            // 신규 생성이나 복제라면 데이터와 프리팹을 한 쌍으로 만들고 새 데이터를 받는다.
            else
            // create가 false인 경우 기존 원본을 수정하는 절차로 넘어간다.
            {
                if (!EditorUtility.DisplayDialog("원본 저장", source.name + "을 사용하는 모든 카드에 적용됩니다. 카드 하단의 효과 문장도 함께 변경됩니다.", "저장", "취소")) return;
                // 이 에셋을 공유하는 모든 카드에 영향을 준다고 알린다. 취소를 누르면 변경 전에 종료한다.
                Undo.RecordObject(source, "카드 수정");
                // 변경 전 원본을 Unity의 실행 취소 기록에 등록해 카드 수정을 되돌릴 수 있게 한다.
                EditorUtility.CopySerializedManagedFieldsOnly(draft, source);
                // 임시 카드에서 Unity가 직렬화하는 C# 필드 값을 기존 원본 객체에 복사한다.
                source.displayPrefab = prefab;
                // 원본 카드가 편집기에 연결되어 있던 프리팹을 계속 참조하도록 지정한다.
                EditorUtility.SetDirty(source);
                // 원본 에셋에 저장할 변경 사항이 생겼다고 Unity에 알린다.
                AssetDatabase.SaveAssetIfDirty(source);
                // 변경된 원본 에셋을 디스크에 기록한다. 다른 에셋까지 일괄 저장하지 않는다.
                saved = source;
                // 원본을 수정했으므로 후속 처리에서 사용할 저장 결과도 원본으로 지정한다.
            }
            dirty = false;
            // 저장이 끝나서 다시 불러올 때 변경 폐기 확인창이 뜨지 않도록 표시를 해제한다.
            Scan();
            // 새 에셋이 목록에 나타나도록 카드 폴더를 다시 읽는다.
            Load(saved);
            // 방금 저장한 카드를 원본으로 선택하고 다음 편집을 위한 복사본을 만든다.
            EditorGUIUtility.PingObject(saved);
            // Project 창에서 저장된 카드 데이터의 위치를 강조한다.
            ShowNotification(new GUIContent("저장 완료  " + saved.name));
            // 카드 제작 창에 저장 완료 문구와 에셋 이름을 잠시 표시한다.
        }
        catch (Exception error)
        // try 안에서 예외가 발생하면 해당 예외 객체를 error라는 이름으로 받는다.
        {
            EditorUtility.DisplayDialog("카드 저장 오류", error.Message, "확인");
            // 예외에 포함된 오류 메시지를 확인창에 표시한다.
        }
    }

    CardData CreatePair()
    // 새 데이터와 독립 프리팹을 한 쌍으로 만든다. 이미 있는 파일은 덮어쓰지 않는다.
    // 새 데이터와 프리팹을 생성하고 연결한 뒤 새 CardData를 호출한 쪽에 반환한다.
    {
        string id = fileName.Trim();
        // 파일 이름 양끝의 공백을 제거한다. 여기서 id는 확장자를 뺀 이름이고 에셋 GUID와는 다르다.
        if (id.Length == 0 || id.Length > 80 || id.Any(c => !char.IsLetterOrDigit(c) && c != '_' && c != '-'))
        // 이름 길이가 1~80 범위인지 확인한다. Any는 문자·숫자·밑줄·하이픈 외의 글자가 하나라도 있으면 참이다.
            throw new InvalidOperationException("파일 이름에는 한글, 영문, 숫자, 밑줄, 하이픈을 사용해 주세요.");
            // 잘못된 이름이면 예외를 발생시켜 파일을 만들기 전에 저장을 중단한다.
        string dataPath = DataDir + "/" + id + ".asset";
        // 데이터 폴더에 파일 이름과 .asset 확장자를 붙여 저장 경로를 만든다.
        string prefabPath = PrefabDir + "/" + id + ".prefab";
        // 같은 파일 이름에 .prefab 확장자를 붙여 프리팹 경로를 만든다.
        foreach (string path in new[] { dataPath, prefabPath })
        // 두 경로를 임시 배열에 넣고 path에 하나씩 꺼내 중복 검사를 한다.
            if (System.IO.File.Exists(path) || AssetDatabase.GenerateUniqueAssetPath(path) != path)
            // 실제 파일이 있거나 Unity가 중복을 피하려고 다른 경로를 제안하는지 확인한다.
                throw new InvalidOperationException("이미 사용하는 파일 이름입니다. 다른 이름을 입력해 주세요.");
                // 둘 중 한 경로라도 중복되면 두 파일 모두 생성하기 전에 예외를 발생시킨다.

        GameObject root = PrefabUtility.LoadPrefabContents(Template);
        // 템플릿 프리팹을 독립된 편집 공간에 불러온다. root는 그 안의 최상위 오브젝트다.
        CardData data = null;
        // 새 카드 데이터를 보관할 변수다. 아직 객체를 만들지 않았으므로 null로 시작한다.
        bool madePrefab = false;
        // 새 프리팹을 실제로 저장했는지 기록한다. 오류가 발생하면 정리할 파일을 판단하는 데 쓴다.
        try
        // 생성과 연결을 시도한다. 실패하면 catch로 이동하고 성공 여부에 관계없이 finally를 실행한다.
        {
            if (!root.TryGetComponent(out CardUI ui) || !root.transform.Find("CardName") ||
            // 루트에서 CardUI를 찾아 ui에 담고 카드 이름을 표시할 CardName 자식도 있는지 확인한다.
                !root.transform.Find("CardOption") || !root.transform.Find("CardIllust"))
                // ||로 앞 조건에 이어 설명 칸 CardOption이나 그림 칸 CardIllust가 누락되었는지도 검사한다.
                throw new InvalidOperationException("Card_01의 카드 구성 요소를 확인해 주세요.");
                // 필수 구성 요소가 하나라도 없으면 어떤 템플릿을 점검해야 하는지 알리는 예외를 발생시킨다.
            data = CreateInstance<CardData>();
            // 메모리에 새 CardData 객체를 만든다. 이 단계에서는 아직 파일이 없다.
            EditorUtility.CopySerializedManagedFieldsOnly(draft, data);
            // 편집본의 이름, 수치, 설명, 일러스트 등 직렬화 대상 필드를 새 데이터에 복사한다.
            data.displayPrefab = null;
            // 복제 과정에서 따라온 예전 프리팹 참조를 지워 새 프리팹과 연결할 준비를 한다.
            AssetDatabase.CreateAsset(data, dataPath);
            // 메모리의 CardData를 지정한 경로에 Unity 에셋으로 만든다.
            if (!AssetDatabase.Contains(data)) throw new InvalidOperationException("카드 데이터 생성 실패");
            // 데이터가 에셋 데이터베이스에 등록되지 않았다면 생성 실패로 처리한다.
            root.name = id;
            // 편집 공간에 불러온 프리팹 루트의 이름을 새 파일 이름에 맞춘다.
            ui.cardData = data;
            // 새 프리팹의 CardUI가 새로 만든 카드 데이터를 참조하게 한다.
            ui.ApplyCardFace();
            // CardUI가 새 데이터의 이름과 일러스트, 효과 문장을 읽어 카드 앞면에 반영한다.
            var result = PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out madePrefab);
            // 새 경로에 프리팹을 저장한다. result로 에셋을 받고 out madePrefab으로 성공 여부도 받는다.
            if (!madePrefab || !result || result.GetComponent<CardUI>().cardData != data)
            // 저장 성공 여부, 반환된 객체의 존재, CardUI가 참조하는 데이터가 맞는지 차례로 확인한다.
                throw new InvalidOperationException("프리팹 연결 실패");
                // 검사를 통과하지 못하면 예외를 발생시켜 아래의 실패 정리 절차로 이동한다.
            data.displayPrefab = result;
            // 카드 데이터에서도 새 프리팹을 찾을 수 있게 역방향 참조를 연결한다.
            EditorUtility.SetDirty(data);
            // 처음 파일을 만든 뒤 프리팹 참조가 추가됐으므로 변경된 에셋으로 표시한다.
            AssetDatabase.SaveAssetIfDirty(data);
            // 마지막으로 추가된 프리팹 연결을 카드 데이터 파일에 저장한다.
            return data;
            // 완성된 카드 데이터를 Save에 반환한다. 실제 반환 전에 finally가 실행된다.
        }
        catch
        // 생성 과정에서 예외가 발생하면 이번 작업에서 만든 파일과 임시 객체를 정리한다.
        {
            if (madePrefab) AssetDatabase.DeleteAsset(prefabPath);
            // 프리팹 저장에 성공한 뒤 문제가 생겼을 때만 방금 만든 프리팹을 삭제한다.
            if (data && AssetDatabase.GetAssetPath(data) == dataPath) AssetDatabase.DeleteAsset(dataPath);
            // 데이터 객체가 존재하고 실제 경로가 이번 생성 경로와 일치할 때만 해당 에셋을 삭제한다.
            else if (data && !AssetDatabase.Contains(data)) DestroyImmediate(data);
            // 파일로 등록되지 않고 메모리에만 남은 데이터 객체라면 즉시 해제한다.
            throw;
            // 원래 예외를 그대로 다시 던져 Save의 catch에서 원인을 사용자에게 보여 주게 한다.
        }
        finally
        // 성공으로 반환하거나 오류로 종료해도 반드시 실행되는 정리 구간이다.
        {
            PrefabUtility.UnloadPrefabContents(root);
            // 템플릿을 편집하던 임시 공간을 닫고 루트와 자식 오브젝트를 메모리에서 해제한다.
        }
    }
}
