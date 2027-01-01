using System.Collections.Generic;
using System.Text.RegularExpressions;

// 원본 문구로 기존 프리팹을 찾아 양쪽 언어에 연결한다. 숫자와 에셋 이름은 변경하지 않는다.
public static class WarriorWords
{
    private static readonly Dictionary<string, string[]> words = new Dictionary<string, string[]>();

    private static string Key(string source) => Regex.Replace(source.Trim(), @"\s+", " ");

    private static void Pair(string ko, string en)
    {
        var row = new[] { ko, en };
        words[Key(ko)] = row;
        words[Key(en)] = row;
    }

    static WarriorWords()
    {
        Pair("체력 물약\n체력을 7 회복한다.", "Health Potion\nRestore 7 HP.");
        Pair("폭발병\n적에게 고정 피해 7을 준다.", "Explosive Flask\nDeal 7 damage through armor.");
        Pair("시간물약\n대기 중인 손패 1장의 쿨타임을 무작위로 초기화한다.", "Time Potion\nReady a random card on cooldown.");
        Pair("강철혈액물약\n다음 공격의 피해와 기절을 막는다.", "Ironblood Potion\nBlock the next attack and its stun.");
        Pair("게임 시작", "Start");
        Pair("이어하기", "Continue");
        Pair("환경설정", "Option");
        Pair("게임 종료", "Quit");
        Pair("설정", "Settings");
        Pair("닫기", "Close");
        Pair("타이틀", "Title");
        Pair("저장 후 돌아가기", "Save and Back");
        Pair("해상도", "Resolution");
        Pair("그래픽 품질", "Quality");
        Pair("전체 화면", "Fullscreen");
        Pair("창 모드", "Window");
        Pair("진동", "Vibration");
        Pair("매우 낮음", "Very Low");
        Pair("낮음", "Low");
        Pair("보통", "Medium");
        Pair("높음", "High");
        Pair("매우 높음", "Very High");
        Pair("최고", "Ultra");
        Pair("승리!", "Victory!");
        Pair("패배", "Defeat");
        Pair("턴 넘기기", "Pass Turn");
        Pair("교체 확정", "Confirm");
        Pair("교체할 손패를 선택하세요", "Choose a card to replace");
        Pair("획득할 카드", "New Card");
        Pair("메인메뉴로 돌아가기", "Main Menu");
        Pair("<size=40>아무것도 하지 않습니다.</size>\n노드맵으로 이동", "<size=40>Skip</size>\nReturn to the map");
        Pair("<size=40>유해에서 힘을 끌어냅니다.</size>\n적의 카드하나와 내 카드 하나를 교체", "<size=40>Absorb Power</size>\nSwap one card for an enemy card");
        Pair("<size=40>유해를 뒤져봅니다.</size>\n새로운 아이템 획득", "<size=40>Search the Remains</size>\nGain an item");
        Pair("사용하면 체력을 5 회복한다.", "Restore 5 HP.");
        Pair("둔기 공격", "Bash");
        Pair("도약", "Leap");
        Pair("승리의 깃발", "Victory Banner");
        Pair("기사도", "Chivalry");
        Pair("흡혈", "Drain");
        Pair("피보라", "Blood Spray");
        Pair("가르기", "Cleave");
        Pair("무장 해제", "Disarm");
        Pair("광신도", "Zealot");
        Pair("어둠의 화살", "Dark Arrow");
        Pair("화염방벽", "Flame Wall");
        Pair("화염분사", "Flame Jet");
        Pair("수확하는 낫", "Reaping Scythe");
        Pair("암습", "Ambush");
        Pair("상대는 다음턴에 기절한다.", "Stun the target next turn.");
        Pair("사용 시 패에있는 카드의 \n쿨타임이 1 감소한다.", "Reduce hand cooldowns by 1.");
        Pair("피해를 준 만큼 회복한다.", "Heal for damage dealt.");
        Pair("다음 공격은 3의 피해를 추가로입힌다.", "Your next attack deals 3 extra damage.");
        Pair("체력이 없습니다", "No HP left");
        Pair("효과 설정을 확인해 주세요", "Invalid effect");
        Pair("지불 후 HP가 1 이상이어야 합니다", "You must keep at least 1 HP");
        Pair("최대 HP가 1 이상 남아야 합니다", "Max HP must stay above 0");
        Pair("인벤토리 공간 부족", "Not enough inventory space");
        Pair("교체할 카드가 없습니다", "No cards available");
        Pair("알 수 없는 효과", "Unknown effect");
        Pair("아이템 목록이 비어 있습니다", "No items available");
        Pair("턴", "Turn");
        Pair("앞에 커다란 산맥이 보인다.\n자세히 보니, 산의 꼭대기에서 뭔가 반짝이고 있다.\n어떻게 할까?", "A mountain range towers ahead.\nSomething glints at the summit.\nWhat will you do?");
        Pair("빠르게 돌파한다.", "Push through");
        Pair("HP 5 감소, 무작위 아이템 2개 획득", "Lose 5 HP and gain 2 random items.");
        Pair("천천히 등반한다.", "Climb slowly");
        Pair("무작위 아이템 1개 획득", "Gain 1 random item.");
        Pair("천천히 주위를 거닌다.", "Explore the foothills");
        Pair("HP 5 회복", "Recover 5 HP.");
        Pair("뚜껑에 핏빛 문양이 새겨져 있다. 봉인을 풀려면 체력을 바쳐야 한다.", "A blood-red sigil marks the lid. The seal demands a sacrifice of health.");
        Pair("손바닥을 댄다", "Press your palm against it");
        Pair("HP 4를 소모하고 무작위 아이템 1개를 얻는다.", "Spend 4 HP to gain 1 random item.");
        Pair("봉인을 깨뜨린다", "Break the seal");
        Pair("최대 HP 2를 소모하고 무작위 아이템 2개를 얻는다.", "Lose 2 max HP and gain 2 random items.");
        Pair("지나간다", "Move on");
        Pair("보급함을 그대로 두고 길을 잇는다.", "Leave the chest untouched.");
        Pair("망루를 지키는 적이 길을 막는다. 도전을 받아들이거나 우회할 수 있다.", "A sentry blocks the way at the watchtower. Will you fight or take a detour?");
        Pair("결투를 신청한다", "Challenge the sentry");
        Pair("일반 적과 전투한다. 승리하면 기본 보상과 함께 최대 HP와 현재 HP가 3 오른다.", "Fight a regular enemy. Win to gain 3 HP and 3 max HP in addition to the usual reward.");
        Pair("우회한다", "Take a detour");
        Pair("전투를 건너뛰고 다음 노드로 향한다.", "Skip the fight and move to the next node.");
        words["FullScrenn"] = words["Fullscreen"];
    }

    // 전체 문장을 먼저 확인하고, 이벤트 선택지에 붙는 각 줄과 조건을 처리한다.
    public static string Translate(string source, bool english)
    {
        if (string.IsNullOrWhiteSpace(source)) return source;
        int index = english ? 1 : 0;
        if (words.TryGetValue(Key(source), out var full)) return full[index];

        var turn = Regex.Match(source.Trim(), @"^(?:Turn|턴)\s*(\d+)$");
        if (turn.Success) return (english ? "Turn " : "턴 ") + turn.Groups[1].Value;
        if (!english) return source;

        // 원정 결과의 태그 및 실시간 통계 수치를 보존한다.
        if (source.Contains("원정 완료!") || source.Contains("원정 실패"))
        {
            string result = source.Replace("원정 완료!", "Victory!").Replace("원정 실패", "Defeat")
                .Replace("최종 보스를 처치했습니다", "You defeated the final boss.")
                .Replace("전투에서 쓰러졌습니다", "You fell in battle.")
                .Replace("카드 교체", "Cards swapped").Replace("총 피해량", "Total damage")
                .Replace("한 번에 입힌 최대 피해", "Biggest hit");
            return Regex.Replace(result, @"(\d)회", "$1");
        }

        string[] lines = source.Replace("\r", "").Split('\n');
        bool changed = false;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            bool wrapped = line.StartsWith("(") && line.EndsWith(")");
            if (wrapped) line = line.Substring(1, line.Length - 2);
            string translated;
            if (words.TryGetValue(Key(line), out var entry)) translated = entry[1];
            else
            {
                translated = Regex.Replace(line, @"^현재 HP (\d+) 이상 필요$", "Requires at least $1 HP");
                translated = Regex.Replace(translated, @"^최대 HP (\d+) 이상 필요$", "Requires at least $1 max HP");
                if (translated == line) continue;
            }
            lines[i] = wrapped ? "(" + translated + ")" : translated;
            changed = true;
        }
        return changed ? string.Join("\n", lines) : source;
    }
}
