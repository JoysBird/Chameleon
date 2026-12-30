using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

public class EventManager : MonoBehaviour
{
    // Inspector에서 등장할 이벤트 데이터 목록을 등록한다.
    [Header("이벤트 목록")]
    public EventData[] eventList;

    // 왼쪽에 표시할 이벤트 이미지와 설명을 연결한다.
    [Header("이벤트 정보 UI")]
    public Image eventImage;
    public TMP_Text eventDescription;

    // 오른쪽에 배치된 선택지 버튼을 연결한다.
    [Header("선택지 UI")]
    public Button[] choiceButtons;

    // 실제 이벤트 효과를 실행할 매니저를 연결한다.
    [Header("이벤트 효과")]
    public EventEffectManager effectManager;

    // 이벤트가 종료되면 돌아갈 Scene 이름을 지정한다.
    [Header("복귀 Scene")]
    public string mapSceneName = "03MapScene";

    [Header("이벤트 전투 Scene")]
    public string battleSceneName = "04BattleScene";

    // 체력이나 빈 슬롯이 바뀌면 열려 있는 선택지의 조건도 다시 검사한다.
    private PlayerDataManager player;
    private int shownHP, shownMaxHP, shownFreeSlots;
    private int leaveButtonIndex = -1;

    // 현재 등장한 이벤트와 이벤트 종료 여부를 저장한다.
    private EventData currentEvent;
    private bool eventFinished;
    private CardData[] offers;
    private int offerIndex, slot;
    private bool shownEnglish;
    private string destination;

    private static string CardName(CardData card, bool english) =>
        english && !string.IsNullOrEmpty(card.titleEn) ? card.titleEn : card.titleKo;

    // 기존 선택지 세 칸을 교체, 다음 슬롯, 건너뛰기로 전환한다.
    private void ShowOffer()
    {
        bool en = shownEnglish = WarriorLanguage.IsEnglish;
        CardData reward = offers[offerIndex];
        CardData current = effectManager.CurrentCard(slot);
        eventImage.enabled = reward.artwork;
        eventImage.sprite = reward.artwork;
        eventImage.preserveAspect = true;
        eventDescription.enableAutoSizing = true;
        eventDescription.fontSizeMin = 14;
        eventDescription.fontSizeMax = 46;
        eventDescription.text = CardName(reward, en) + (en ? "  /  Cooldown " : "  /  쿨타임 ") +
            reward.cooldownTurns + "\n" + reward.EffectText(en);
        string[] labels = {
            (en ? "Replace " : "교체하기 ") + (slot + 1) + "/4\n" + CardName(current, en),
            en ? "Next hand slot" : "다음 손패 보기",
            en ? "Keep hand (no refund)" : "교체 안 함 (비용 반환 없음)"
        };
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            var button = choiceButtons[i];
            if (!button) continue;
            button.gameObject.SetActive(i < labels.Length);
            if (i >= labels.Length) continue;
            button.interactable = true;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = 40;
            text.text = labels[i];
        }
    }

    private void ResolveOffer(int index)
    {
        if (index == 1)
        {
            slot = (slot + 1) % 4;
            ShowOffer();
            return;
        }
        if (index != 0 && index != 2) return;
        CardData card = offers[offerIndex++];
        if (index == 0)
            RewardCardManager.SaveReplacement(slot, card, card.displayPrefab);
        if (offerIndex < offers.Length)
        {
            slot = (slot + 1) % 4;
            ShowOffer();
            return;
        }
        offers = null;
        CircleTransition.LoadScene(destination);
    }

    // EventScene에 진입하면 버튼 기능을 연결하고 랜덤 이벤트를 불러온다.
    private void Start()
    {
        // 필수 UI와 매니저가 연결되어 있는지 검사한다.
        if (eventImage == null || eventDescription == null ||
            choiceButtons == null || effectManager == null)
        {
            Debug.LogWarning("EventManager의 Inspector 연결을 확인해줘.");
            return;
        }

        // 각 버튼에 해당하는 선택지 실행 기능을 연결한다.
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            if (choiceButtons[i] == null)
                continue;

            int choiceIndex = i;

            choiceButtons[i].onClick.AddListener(
                () => SelectChoice(choiceIndex)
            );
        }

        player = PlayerDataManager.GetOrCreate();
        LoadRandomEvent();
    }

    // 등록된 이벤트 목록에서 하나를 무작위로 선택한다.
    private void LoadRandomEvent()
    {
        List<EventData> validEvents = new List<EventData>();

        // 연결되지 않은 이벤트 데이터는 제외한다.
        if (eventList != null)
        {
            foreach (EventData data in eventList)
            {
                if (data != null)
                    validEvents.Add(data);
            }
        }

        // 등록된 이벤트가 없다면 실행을 중단한다.
        if (validEvents.Count == 0)
        {
            Debug.LogWarning("등록된 이벤트가 없습니다.");
            ShowLeaveButton();
            return;
        }

        // 이벤트를 무작위로 선택하고 화면에 표시한다.
        int randomIndex = Random.Range(0, validEvents.Count);

        currentEvent = validEvents[randomIndex];

        UpdateEventUI();
    }

    // 현재 이벤트의 이미지, 설명, 선택지를 화면에 표시한다.
    private void UpdateEventUI()
    {
        // 왼쪽 이벤트 이미지와 설명을 변경한다.
        eventImage.sprite = currentEvent.eventImage;
        eventImage.enabled = currentEvent.eventImage != null;
        eventDescription.text = currentEvent.description;
        eventImage.color = Color.white;

        shownHP = player.CurrentHP;
        shownMaxHP = player.MaxHP;
        shownFreeSlots = InventoryManager.FreeSlotCount;
        leaveButtonIndex = -1;
        bool hasAvailableChoice = false;

        // 오른쪽 선택지 버튼의 내용을 변경한다.
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            if (choiceButtons[i] == null)
                continue;

            // 현재 이벤트에 해당 선택지가 있는지 검사한다.
            bool hasChoice = currentEvent.choices != null
                && i < currentEvent.choices.Length
                && currentEvent.choices[i] != null;

            choiceButtons[i].gameObject.SetActive(hasChoice);

            if (!hasChoice)
                continue;

            // 해당 버튼에 표시할 선택지 데이터를 가져온다.
            EventChoice choice = currentEvent.choices[i];

            bool available = CanChoose(choice, out string reason);
            choiceButtons[i].interactable = available;
            hasAvailableChoice |= available;

            TMP_Text buttonText =
                choiceButtons[i].GetComponentInChildren<TMP_Text>(true);

            // 선택지 이름과 효과 설명을 두 줄로 표시한다.
            if (buttonText != null)
            {
                buttonText.text =
                    choice.choiceText + "\n" + choice.effectDescription;
                if (!available)
                    buttonText.text += "\n(" + reason + ")";
            }
        }

        if (!hasAvailableChoice)
            ShowLeaveButton();
    }

    // 아이템 사용 등으로 조건이 바뀐 프레임에만 버튼을 다시 그린다.
    private void LateUpdate()
    {
        if (offers != null && shownEnglish != WarriorLanguage.IsEnglish) ShowOffer();
        if (!eventFinished && currentEvent != null &&
            (shownHP != player.CurrentHP || shownMaxHP != player.MaxHP ||
             shownFreeSlots != InventoryManager.FreeSlotCount))
            UpdateEventUI();
    }

    // 선택 전의 체력 조건과 선택 후의 효과 비용을 각각 확인한다.
    private bool CanChoose(EventChoice choice, out string reason)
    {
        if (player.CurrentHP < choice.minimumCurrentHP)
        {
            reason = $"현재 HP {choice.minimumCurrentHP} 이상 필요";
            return false;
        }
        if (player.MaxHP < choice.minimumMaxHP)
        {
            reason = $"최대 HP {choice.minimumMaxHP} 이상 필요";
            return false;
        }
        return effectManager.CanApply(choice.effects, out reason);
    }

    // 선택 가능한 항목이 하나도 없으면 비용 없이 맵으로 나갈 수 있다.
    private void ShowLeaveButton()
    {
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            Button button = choiceButtons[i];
            if (button == null)
                continue;

            leaveButtonIndex = i;
            button.gameObject.SetActive(true);
            button.interactable = true;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = "지나간다";
            return;
        }
    }

    // 이동할 씬부터 검사하고, 클릭한 선택지의 효과를 한 번만 지불한다.
    public void SelectChoice(int choiceIndex)
    {
        if (CircleTransition.Busy || choiceIndex < 0) return;
        if (offers != null)
        {
            ResolveOffer(choiceIndex);
            return;
        }
        if (eventFinished)
            return;

        EventChoice choice = null;
        if (choiceIndex != leaveButtonIndex)
        {
            if (currentEvent == null || currentEvent.choices == null ||
                choiceIndex >= currentEvent.choices.Length)
                return;

            choice = currentEvent.choices[choiceIndex];
            if (choice == null || !CanChoose(choice, out _))
                return;
        }

        bool startsBattle = choice != null && choice.startEncounter;
        destination = startsBattle ? battleSceneName : mapSceneName;
        if (!Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogWarning($"Build Profiles에서 {destination} 씬을 확인해줘.", this);
            return;
        }

        if (choice?.effects != null && System.Array.Exists(choice.effects,
            e => e != null && e.effectType == EventEffectType.GetRandomCard && e.value > 0))
        {
            if (choiceButtons.Length < 3) return;
            for (int i = 0; i < 3; i++)
                if (!choiceButtons[i] || !choiceButtons[i].GetComponentInChildren<TMP_Text>(true)) return;
        }
        eventFinished = true;
        CardData[] drawn = null;
        if (choice != null && !effectManager.ApplyEffects(choice.effects, out drawn))
        {
            eventFinished = false;
            UpdateEventUI();
            return;
        }

        if (startsBattle)
            player.QueueEncounterBonus(choice.victoryBonusMaxHP);

        if (drawn != null && drawn.Length > 0)
        {
            offers = drawn;
            ShowOffer();
            return;
        }
        CircleTransition.LoadScene(destination);
    }
}
