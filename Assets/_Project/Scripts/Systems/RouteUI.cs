using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeadRoute
{
    public partial class DayManager
    {
        public enum Emotion { Neutral, Surprised, Confused, Worried, Happy, Serious, Tired }
        [System.Serializable] public class Portrait
        {
            public string actor;
            public Emotion emotion;
            public Sprite sprite;
        }
        public Portrait[] portraits = new Portrait[0];
        TMP_FontAsset korean;
        Image veil, picture;
        TMP_Text face;
        GameObject bossPanel;
        TMP_Text bossLabel;
        Image bossFill;

        void ShowBossBar()
        {
            var track = new GameObject("Boss HP",typeof(RectTransform)).AddComponent<Image>();
            bossPanel = track.gameObject;
            track.transform.SetParent(transform,false);
            track.transform.SetSiblingIndex(veil.transform.GetSiblingIndex());
            Place(track.rectTransform,.23f,.832f,.54f,.061f);
            track.color = new Color(.06f,.045f,.085f,.95f);
            track.raycastTarget = false;
            bossFill = new GameObject("Health",typeof(RectTransform)).AddComponent<Image>();
            bossFill.transform.SetParent(track.transform,false);
            bossFill.color = new Color(.81f,.22f,.16f);
            bossFill.raycastTarget = false;
            bossLabel = Instantiate(status,track.transform);
            Place(bossLabel.rectTransform,0,.21f,1,.79f);
            RefreshBossBar();
        }

        void RefreshBossBar()
        {
            float ratio = Mathf.Clamp01((float)boss.health / boss.MaxHealth);
            Place(bossFill.rectTransform,0,0,ratio,.21f);
            bossLabel.text = $"{boss.Data.displayName}     {boss.health} / {boss.MaxHealth}";
        }
        Button confirm;
        Story.Line[] pages;
        int page, selection;
        System.Action finished;
        bool shopping;
        PortraitGraphic avatar;
        static readonly string[] tasks = {
            "탄약 보충   +60\n<size=19>에너지 3개</size>",
            "총기 위력 강화   +10\n<size=19>에너지 5개</size>",
            "체력 회복   +60\n<size=19>에너지 3개</size>",
            "집 강화\n<size=19>외피 6개</size>"
        };
        static void Place(RectTransform t,float x,float y,float width,float height)
        {
            t.anchorMin = new Vector2(x,y);
            t.anchorMax = new Vector2(x+width,y+height);
            t.offsetMin = t.offsetMax = Vector2.zero;
        }

        void InitUI()
        {
            korean = TMP_FontAsset.CreateFontAsset("Malgun Gothic","Regular",52);
            if (korean)
                foreach(var label in GetComponentsInChildren<TMP_Text>(true)) label.font = korean;
            status.enableAutoSizing = true;
            status.fontSizeMax = 24;
            status.fontSizeMin = 13;
            Place(status.rectTransform,.02f,0,.96f,1);
            veil = new GameObject("Dim",typeof(RectTransform)).AddComponent<Image>();
            veil.transform.SetParent(transform,false);
            veil.transform.SetSiblingIndex(panel.transform.GetSiblingIndex());
            Place(veil.rectTransform,0,0,1,1);
            veil.color = new Color(.01f,.025f,.06f,.46f);
            picture = new GameObject("Portrait",typeof(RectTransform)).AddComponent<Image>();
            picture.transform.SetParent(panel.transform,false);
            Place(picture.rectTransform,.035f,.19f,.16f,.64f);
            picture.preserveAspect = true;
            face = Instantiate(speaker,picture.transform);
            Place(face.rectTransform,0,0,1,1);
            face.fontSize = 40;
            face.color = Color.white;
            avatar = new GameObject("Avatar",typeof(RectTransform)).AddComponent<PortraitGraphic>();
            avatar.transform.SetParent(picture.transform,false);
            avatar.raycastTarget=false;
            Place(avatar.rectTransform,0,0,1,1);
            confirm = Instantiate(buttons[0],panel.transform);
            confirm.name = "Confirm";
            confirm.onClick.AddListener(() => Choose(5));
            for (int i=0;i<buttons.Length;i++)
            {
                int index=i;
                buttons[i].onClick.AddListener(() => Choose(index));
                buttons[i].gameObject.AddComponent<DisabledSound>();
            }
            confirm.gameObject.AddComponent<DisabledSound>();
            Close();
        }

        void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= RoomReloaded;
            if (knocking) Destroy(knocking);
            if (opening) Destroy(opening);
            if (korean) Destroy(korean);
            if (rumble) Destroy(rumble);
        }

        void SetButton(Button b,string caption,float x,float y,float w,float h,bool enabled = true)
        {
            b.gameObject.SetActive(true);
            Place((RectTransform)b.transform,x,y,w,h);
            var label=b.GetComponentInChildren<TMP_Text>();
            Place(label.rectTransform,.01f,0,.98f,1);
            label.enableAutoSizing=true;
            label.fontSizeMin=15;
            label.fontSizeMax=24;
            label.text=caption;
            b.interactable=enabled;
            b.image.color=enabled ? new Color(.06f,.42f,.43f) : new Color(.24f,.29f,.36f);
        }

        void Open()
        {
            player.ShowMenu(true);
            panel.SetActive(true);
            veil.gameObject.SetActive(true);
            picture.gameObject.SetActive(false);
            foreach(var b in buttons) b.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            dialogue.enableAutoSizing=true;
            dialogue.fontSizeMin=17;
            dialogue.fontSizeMax=29;
            speaker.fontSize=30;
        }

        void Close()
        {
            shopping=false;
            panel.SetActive(false);
            veil.gameObject.SetActive(false);
            player.ShowMenu(false);
        }

        void Talk(string id,System.Action after) => Read(script[id],after);
        void Message(string actor,string text)
        {
            var prior=State;
            Read(new[]{new Story.Line {actor=actor,text=text,mood="Neutral"}},()=>State=prior);
        }

        void Read(Story.Line[] lines,System.Action after)
        {
            State=Phase.Story;
            pages=lines;
            page=0;
            finished=after;
            ShowLine();
        }

        void ShowLine()
        {
            Open();
            var line=pages[page];
            if (line.actor=="정부 방송" && (page==0 || pages[page-1].actor!=line.actor))
                AudioManager.Current?.Broadcast(true);
            Place((RectTransform)panel.transform,.07f,.1f,.86f,.34f);
            Place(speaker.rectTransform,.22f,.69f,.74f,.24f);
            Place(dialogue.rectTransform,.22f,.28f,.74f,.4f);
            speaker.text=line.actor;
            dialogue.text=line.text;
            picture.gameObject.SetActive(true);
            System.Enum.TryParse(line.mood,out Emotion mood);
            var portrait=System.Array.Find(portraits,p=>p.actor==line.actor && p.emotion==mood);
            picture.sprite=portrait?.sprite;
            bool person = line.actor=="렌치" || line.actor=="플레이어";
            face.enabled=!picture.sprite && !person;
            avatar.enabled=!picture.sprite && person;
            if (avatar.enabled) avatar.Set(line.actor=="렌치",mood);
            picture.color=picture.sprite ? Color.white : line.actor=="렌치" ? new Color(.75f,.39f,.13f) :
                line.actor=="플레이어" ? new Color(.09f,.39f,.43f) : new Color(.2f,.29f,.48f);
            face.text=line.actor=="정부 방송" ? "TV" : "!";
            SetButton(buttons[0],page+1==pages.Length ? "계속" : $"다음    {page+1}/{pages.Length}",.76f,.055f,.2f,.2f);
        }

        public bool CanWork(int i)
        {
            if (State!=Phase.Maintenance || Worked || Day<2 || Day>6) return false;
            switch(i)
            {
                case 0: return Energy>=3;
                case 1: return Energy>=5;
                case 2: return Energy>=3 && Health.Current<Health.maximum;
                case 3: return Shells>=6 && Level==1;
                case 4: return true;
                default: return false;
            }
        }

        void Workshop()
        {
            if (!shopping) AudioManager.Play(Cue.Open);
            Open();
            shopping=true;
            selection=-1;
            Place((RectTransform)panel.transform,.14f,.12f,.72f,.76f);
            Place(speaker.rectTransform,.02f,.85f,.96f,.13f);
            Place(dialogue.rectTransform,.03f,.69f,.94f,.16f);
            speaker.text=$"DAY {Day}   /   정비 시간     ·     1회 남음";
            dialogue.text=$"렌치    오늘은 어디를 손봐 줄까? 신중하게 골라!\n<size=21>집 Lv.{Level}    내구도 {durability}    외피 {Shells}    에너지 {Energy}</size>";
            for(int i=0;i<4;i++)
                SetButton(buttons[i],tasks[i],.05f+.46f*(i%2),.45f-.225f*(i/2),.44f,.2f,CanWork(i));
            SetButton(buttons[4],"정비 건너뛰기",.05f,.055f,.29f,.125f);
            SetButton(confirm,"선택한 정비 작업 확인",.36f,.055f,.59f,.125f,false);
        }

        public void Choose(int index)
        {
            if (!panel.activeSelf) return;
            if (State==Phase.Victory || State==Phase.GameOver) { Restart(); return; }
            if (State==Phase.Story && index==0)
            {
                if (pages[page].actor=="정부 방송" && (page+1==pages.Length || pages[page+1].actor!=pages[page].actor))
                    AudioManager.Current?.Broadcast(false);
                else AudioManager.Play(Cue.Click);
                if (++page<pages.Length) { ShowLine(); return; }
                var after=finished;
                finished=null;
                Close();
                after();
                return;
            }
            if (!shopping || State!=Phase.Maintenance || Worked) return;
            if (index!=5)
            {
                if (!CanWork(index)) { AudioManager.Play(Cue.Denied); return; }
                AudioManager.Play(Cue.Select);
                Workshop();
                selection=index;
                buttons[index].image.color=new Color(.82f,.44f,.12f);
                SetButton(confirm,index==4 ? "건너뛰기 확정" : "선택한 정비 작업 확인",.36f,.055f,.59f,.125f);
                return;
            }
            if (!CanWork(selection)) { AudioManager.Play(Cue.Denied); return; }
            Worked=true;
            switch(selection)
            {
                case 0: Energy-=3; combat.reserve+=60; break;
                case 1: Energy-=5; combat.damage+=10; break;
                case 2: Energy-=3; Health.Heal(60); break;
                case 3:
                    Shells-=6;
                    Level++;
                    durability+=upgrade;
                    reinforcement[0].SetActive(true);
                    break;
            }
            AudioManager.Play(selection==4 ? Cue.Close : Cue.Confirm);
            if (selection==1 || selection==3) AudioManager.Play(Cue.Tool,points[5]);
            if (selection<4) AudioManager.Play(selection==0 ? Cue.Supply : selection==1 ? Cue.Upgrade :
                selection==2 ? Cue.Heal : Cue.Fortify);
            Close();
            string key=selection==4 ? "skip" : Day==2 || Day==6 ? "done"+Day : "done";
            Talk(key,()=>State=Phase.Maintenance);
        }

        void Result(bool won,bool early=false)
        {
            if (early) AudioManager.Current?.ChangeMusic(Music.GameOver);
            AudioManager.Play(Cue.End);
            if (bossPanel) bossPanel.SetActive(false);
            State=won ? Phase.Victory : Phase.GameOver;
            Open();
            Place((RectTransform)panel.transform,.07f,.22f,.86f,.56f);
            Place(speaker.rectTransform,0,.58f,1,.27f);
            Place(dialogue.rectTransform,.03f,.29f,.94f,.25f);
            speaker.fontSize=48;
            speaker.text=early ? "GAME OVER" : won ? "SURVIVED — DAY 7" : "GAME OVER — DAY 7";
            dialogue.text=early ? "체력이 바닥났습니다." :
                (won ? "ENDING: 마지막 생존자" : "ENDING: 부족했던 준비\n다음엔 집부터 강화해야겠어…")+
                $"\n<size=20>남은 내구도 {durability}   /   생존 기준 {threshold}</size>";
            SetButton(buttons[0],"다시 시작",.37f,.07f,.26f,.15f);
        }
    }
}
