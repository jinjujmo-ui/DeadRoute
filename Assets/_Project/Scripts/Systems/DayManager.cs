using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

namespace DeadRoute
{
    public partial class DayManager : MonoBehaviour
    {
        public PlayerController player;
        [HideInInspector] public AlienAI alien; // Existing scene reference retained for legacy editor tools.
        public SpawnManager spawnManager;
        public NavMeshSurface surface;
        public Transform home;
        public Transform[] spawns;
        public GameObject[] reinforcement;
        public Material glow;
        public TMP_Text status, hint, reticle, speaker, dialogue;
        public Button[] buttons;
        public GameObject panel;
        public Image flash;
        [Min(0)] public int bombDamage = 100, threshold = 50;
        [Min(1)] public int durability = 50, upgrade = 55;
        [Min(0)] public int coreBonus = 55;
        public bool requireCore = true;
        public int Day { get; private set; } = 1;
        public int Level { get; private set; } = 1;
        public int Shells { get; private set; }
        public int Energy { get; private set; }
        public PlayerHealth Health { get; private set; }
        public enum Phase { Story, Preparation, Combat, WaveComplete, Maintenance, BossCombat, FinalUpgrade, Bombardment, Victory, GameOver, DayTransition, Arrival }
        public Phase State { get; private set; }
        public bool Fighting => (State == Phase.Combat || State == Phase.BossCombat) && !Health.Dead;
        public bool CanCollect => !player.Indoors && (State == Phase.WaveComplete || (Fighting && Day > 1));
        public bool Worked { get; private set; }
        public bool Installed { get; private set; }
        public bool Core { get; private set; }
        PlayerCombat combat;
        AlienAI boss;
        Story script;
        GameObject wrench;
        Transform coreDrop;
        internal int activeSpecials;
        int remaining;
        bool hitLine;
        float noticeUntil;
        string notice;
        Vector3 outside;
        readonly string[] stations = { "Door", "Gaming Screen", "Single Bed", "Wrench", "Salvage vault", "Desk" };
        readonly string[] labels = { "현관", "TV", "침대", "렌치", "부산물 보관함", "작업대" };
        readonly Vector3[] points = new Vector3[6];

        void Start()
        {
            Health = player.GetComponent<PlayerHealth>();
            combat = player.GetComponent<PlayerCombat>();
            outside = player.transform.position;
            surface.BuildNavMesh();
            script = Story.Load();
            InitUI();
            const string path = "Assets/_Project/Scenes/HouseInterior.unity";
            var house = SceneManager.GetSceneByPath(path);
            if (!house.isLoaded)
            {
                player.ShowMenu(true);
#if UNITY_EDITOR
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path,
                    new LoadSceneParameters(LoadSceneMode.Additive));
#else
                SceneManager.LoadScene("HouseInterior", LoadSceneMode.Additive);
#endif
                StartCoroutine(WaitForRoom());
                return;
            }
            SetupRoom(house);
        }

        System.Collections.IEnumerator WaitForRoom()
        {
            yield return new WaitUntil(() => SceneManager.GetSceneByName("HouseInterior").isLoaded);
            SetupRoom(SceneManager.GetSceneByName("HouseInterior"));
        }

        void SetupRoom(Scene room)
        {
            BindRoom(room);
            AudioManager.Play(Cue.Start);
            SceneManager.sceneLoaded += RoomReloaded;
            PrepareMorning();
            Morning();
        }

        void RoomReloaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "HouseInterior" && mode == LoadSceneMode.Additive && !wrench)
                BindRoom(scene);
        }

        void BindRoom(Scene room)
        {
            var roots = room.GetRootGameObjects();
            for (int i = 0; i < stations.Length; i++)
            {
                var obj = System.Array.Find(roots, o => o.name == stations[i]);
                if (!obj) throw new System.InvalidOperationException("Missing interior station: "+stations[i]);
                points[i] = obj.transform.position;
                if (i == 3) wrench = obj;
            }
            workRotation = wrench.transform.rotation;
            wrench.SetActive(HasMetWrench);
        }

        void PrepareMorning()
        {
            AudioManager.Current?.Environment(true,points[1]);
            Worked = false;
            noticeUntil = 0;
            wrench.SetActive(HasMetWrench);
            if (Day == 1) player.Relocate(new Vector3(98.65f,.12f,3.28f), -30, true);
            else if (Day == 2 && !HasMetWrench) player.Relocate(new Vector3(98.1f,.12f,-1.75f), 157, true);
            else player.Relocate(new Vector3(100,.12f,-2), 0, true);
        }

        void Morning()
        {
            if (Day == 2)
            {
                if (!HasMetWrench) StartCoroutine(Knock());
                else { State = Phase.Preparation; player.ShowMenu(false); }
                return;
            }
            if (Day == 5) AudioManager.Play(Cue.Signal,points[5]);
            if (Day == 6) AudioManager.Play(Cue.BossWarning);
            if (Day == 4 && !quakePlayed)
            {
                quakePlayed = true;
                AudioManager.Play(Cue.Earthquake);
                Talk("day4", () => { StopMorningQuake(); State = Phase.Preparation; });
                var source = AudioManager.Current?.MorningRumble;
                if (source && source.clip)
                {
                    quakeOrigin = player.view.transform.position;
                    quakeMotion = StartCoroutine(MorningQuake(source));
                }
                return;
            }
            Talk("day"+Day, () => State = Phase.Preparation);
            if (Day == 7) StartCoroutine(Shake(.55f,.045f));
        }

        bool quakePlayed;
        Coroutine quakeMotion;
        Vector3 quakeOrigin;

        System.Collections.IEnumerator MorningQuake(AudioSource source)
        {
            var clip = source.clip;
            float start = Time.unscaledTime;
            while (source && source.clip == clip && source.isPlaying && State == Phase.Story && player.Indoors)
            {
                float t = Time.unscaledTime - start;
                if (t >= clip.length) break;
                float strength = .052f * Mathf.Clamp01((clip.length-t)*1.5f);
                player.view.transform.position = quakeOrigin + new Vector3(
                    Mathf.Sin(t*51), Mathf.Sin(t*68), Mathf.Cos(t*37)*.35f) * strength;
                yield return null;
            }
            if (player.Indoors) player.view.transform.position = quakeOrigin;
            quakeMotion = null;
        }

        void StopMorningQuake()
        {
            if (quakeMotion != null)
            {
                StopCoroutine(quakeMotion);
                quakeMotion = null;
                player.view.transform.position = quakeOrigin;
            }
            AudioManager.Current?.EndRumble();
        }

        void Leave()
        {
            AudioManager.Current?.Environment(false,outside);
            player.Relocate(outside,0,false);
            AudioManager.Play(Cue.Door);
            if (Day == 7) Talk("boss",BeginWave);
            else BeginWave();
        }

        void BeginWave()
        {
            State = Day == 7 ? Phase.BossCombat : Phase.Combat;
            if (!spawnManager || !spawnManager.TrySpawn(this, out remaining, out boss))
            {
                State = Phase.Preparation;
                player.Relocate(new Vector3(100,.1f,-4),0,true);
                AudioManager.Current?.Environment(true,points[1]);
                Debug.LogError($"Day {Day}: check SpawnManager, eligible prefabs and NavMesh paths.", this);
                Message("시스템","등장 설정 또는 이동 경로를 확인한 뒤 현관에서 다시 시도하세요.");
                return;
            }
            if (Day == 1) Notify(script["contact"][0].text,3);
            if (boss)
            {
                ShowBossBar();
                AudioManager.Play(Cue.BossWarning);
                AudioManager.Play(Cue.Roar,boss.transform.position);
                AudioManager.Current?.ChangeMusic(Music.BossBattle);
            }
            else
            {
                AudioManager.Play(Cue.Wave);
                AudioManager.Current?.ChangeMusic(Music.Combat);
            }
        }

        public void Defeated(Vector3 at, int amount = 1)
        {
            if (!Fighting) return;
            bool special = Day == 7;
            var drop = GameObject.CreatePrimitive(special ? PrimitiveType.Sphere : PrimitiveType.Cube);
            drop.name = special ? "Core" : "Salvage";
            drop.transform.SetPositionAndRotation(at + Vector3.up * .65f,Quaternion.Euler(45,0,45));
            drop.transform.localScale = Vector3.one * (special ? .96f : .45f);
            drop.GetComponent<Collider>().isTrigger = true;
            var renderer = drop.GetComponent<Renderer>();
            renderer.sharedMaterial = glow;
            if (special)
            {
                coreDrop = drop.transform;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor",new Color(1,.48f,.06f));
                renderer.SetPropertyBlock(tint);
            }
            var item = drop.AddComponent<Salvage>();
            item.owner = this;
            item.isCore = special;
            item.amount = special ? 1 : Mathf.Max(1, amount);
            if (special) AudioManager.Current?.ChangeMusic(Music.Silence);
            AudioManager.Play(special ? Cue.CoreDrop : Cue.Drop,drop.transform.position);
            if (--remaining != 0) return;
            if (!special)
            {
                AudioManager.Current?.ChangeMusic(Music.Silence);
                AudioManager.Play(Cue.Clear);
            }
            noticeUntil = 0;
            State = Phase.WaveComplete;
            if (special)
            {
                bossPanel.SetActive(false);
                Talk("core", () => State = Phase.WaveComplete);
            }
            if (Day == 1) Talk("found", () => State = Phase.WaveComplete);
        }

        public bool Collect(bool special, int amount = 1)
        {
            if (!CanCollect) return false;
            if (special)
            {
                if (Day != 7 || State != Phase.WaveComplete || Core) return false;
                Core = true;
                Notify("특수 코어 획득 완료   /   집으로 귀환하세요",2);
            }
            else
            {
                if (amount < 1) return false;
                if (Day == 1 && Shells == 0) Notify("새로운 아이템 획득   /   외계 부산물",2);
                Shells += amount;
                Energy += amount;
            }
            AudioManager.Play(special ? Cue.CorePickup : Cue.Pickup);
            return true;
        }

        void ReturnHome()
        {
            if (Day == 1 && Shells == 0 || Day == 7 && !Core) return;
            player.Relocate(new Vector3(100,.1f,-4),0,true);
            AudioManager.Current?.Environment(true,points[1]);
            AudioManager.Play(Cue.EnterDoor);
            noticeUntil = 0;
            if (Day == 1) Talk("night",NextDay);
            else if (Day == 7) State = Phase.FinalUpgrade;
            else Talk("after"+Day, () => State = Phase.Maintenance);
        }

        void NextDay()
        {
            if (Day >= 7 || !player.Indoors || (Day == 1 ? State != Phase.Story :
                State != Phase.Maintenance || !Worked)) return;
            State = Phase.DayTransition;
            player.ShowMenu(true);
            StartCoroutine(ChangeDay());
        }

        int Closest()
        {
            float best = 2.55f;
            int result = -1;
            for (int i = 0; i < points.Length; i++)
            {
                if (i == 3 && !HasMetWrench) continue;
                Vector3 delta = points[i] - player.transform.position;
                delta.y = 0;
                if (delta.magnitude >= best) continue;
                best = delta.magnitude;
                result = i;
            }
            return result;
        }

        void UseStation(int index)
        {
            switch (index)
            {
                case 0:
                    if (State == Phase.Preparation) Leave();
                    else Notify("오늘 전투는 끝났어. 안에서 쉬자.",2);
                    break;
                case 1:
                    Message("정부 방송","제7격리구역   /   7일 차 18시 공습 예정. 안전한 곳에 대피하십시오.");
                    break;
                case 2:
                    if (State == Phase.FinalUpgrade && !requireCore) Talk("bomb",Bombard);
                    else if (State == Phase.Maintenance && Worked) NextDay();
                    else Notify(State == Phase.Maintenance ? "렌치에게 정비를 맡기거나 건너뛴 뒤 쉬자." : "아직 잠들 때가 아니야.",2);
                    break;
                case 3:
                    if (State == Phase.FinalUpgrade && Core)
                        Talk("upgrade",Install);
                    else if (State == Phase.Maintenance && !Worked) Workshop();
                    else Message("렌치",Worked ? "오늘 작업은 마감이야. 침대에서 푹 쉬어!" :
                        Day == 6 ? "내일 올 상위 개체의 코어가 필요해. 오늘이 마지막 정비야." :
                        Day == 7 ? "상위 개체를 쓰러뜨리고 코어를 꼭 챙겨 와!" : script["day"+Day][0].actor == "렌치" ? script["day"+Day][0].text : "오늘도 무사히 돌아와. 작업대는 준비해 둘게.");
                    break;
                case 4:
                    Message("부산물 보관함",$"외피 {Shells}    에너지 {Energy}    특수 코어 {(Core ? 1 : 0)}");
                    break;
                case 5:
                    if (State == Phase.Maintenance && !Worked) Workshop();
                    else Message("작업대", Worked ? "오늘 정비는 끝났습니다." :
                        State == Phase.FinalUpgrade ? "렌치에게 코어를 전달하세요." : "정비는 2~6일 차 전투가 끝난 뒤 가능합니다.");
                    break;
            }
        }

        void Install()
        {
            if (!Core || Installed || Day != 7) return;
            Core = false;
            Installed = true;
            durability += coreBonus;
            reinforcement[1].SetActive(true);
            AudioManager.Play(Cue.Fortify);
            Talk("installed", () => Talk("bomb", Bombard));
        }

        public void Notify(string text, float seconds)
        {
            notice = text;
            noticeUntil = Time.time + seconds;
        }

        void LateUpdate()
        {
            if (!wrench) return;
            UpdateAudioSettings();
            if (State == Phase.DayTransition || State == Phase.Arrival) return;
            if (player.transform.position.y < -4) Health.Damage(Health.maximum);
            if (Health.Dead)
            {
                reticle.enabled = false;
                hint.text = "";
                status.text = $"DAY {Day}   HP 0";
                if (State != Phase.GameOver && player.DeathComplete) Result(false,true);
                return;
            }
            var keys = Keyboard.current;
            if (player.Paused)
            {
                hint.text = "일시정지    /    Esc 재개    /    Enter 처음부터";
                if (keys != null && keys.enterKey.wasPressedThisFrame) Restart();
                return;
            }
            reticle.enabled = !player.InMenu && player.QuarterView && player.combatCamera.PointerInside &&
                Time.time < combat.ConfirmUntil && Mouse.current != null;
            if (reticle.enabled)
            {
                reticle.text = "×";
                reticle.rectTransform.position = Mouse.current.position.ReadValue();
            }
            if (Day == 1 && Fighting && !hitLine && combat.ConfirmUntil > Time.time)
            {
                hitLine = true;
                Notify(script["hit"][0].text,2);
            }
            if (State == Phase.BossCombat && boss) RefreshBossBar();
            string wave = Fighting ? (boss ? "보스전" : $"남은 적 {remaining}") : Core ? "코어 보유" : "";
            string work = State == Phase.Maintenance && !Worked ? "정비 1회" : "";
            string mode = player.Indoors ? "" : combat.IsMelee ? "[2 근접]" : "[1 원거리]";
            status.text = $"DAY {Day}   D-{7-Day}    HP {Health.Current}    {mode} 탄약 {combat.Loaded}/{combat.reserve}    위력 {(combat.IsMelee && !player.Indoors ? combat.melee.damage : combat.damage)}    외피 {Shells}    에너지 {Energy}    집 Lv.{Level}{(Installed ? "+코어" : "")}  {durability}    {work}{wave}";
            if (player.InMenu) { hint.text = ""; return; }
            bool use = keys != null && keys.eKey.wasPressedThisFrame;
            if (player.Indoors)
            {
                int index = Closest();
                string task = State == Phase.Preparation ? "현관으로 나가기" : State == Phase.FinalUpgrade ? (requireCore ? "렌치에게 코어 전달" : "렌치에게 코어 전달 또는 침대에서 보강 생략") :
                    Worked ? "침대에서 다음 날로" : "렌치에게 정비 요청";
                hint.text = index < 0 ? "WASD 이동    /    "+task : "E  "+labels[index]+"    /    "+task;
                if (use && index >= 0) UseStation(index);
            }
            else if (State == Phase.WaveComplete)
            {
                bool needCore = Day == 7 && !Core;
                Vector3 target = needCore && coreDrop ? coreDrop.position : home.position;
                Vector3 local = player.transform.InverseTransformPoint(target);
                string dir = local.z < 0 ? "뒤" : Mathf.Abs(local.x) < 1 ? "앞" : local.x < 0 ? "왼쪽" : "오른쪽";
                bool near = !needCore && local.magnitude < 2.8f;
                hint.text = Day == 1 && Shells == 0 ? "청록색 부산물 가까이에서 E로 수집" :
                    near ? "E  집으로 들어가기" : (needCore ? "E  금색 코어 수집" : "E  부산물 수집   /   청록색 기둥으로 귀환") + $"   {dir}  {local.magnitude:F0} m";
                if (near && use) ReturnHome();
            }
            else if (combat.IsMelee)
                hint.text = "근접 모드    좌클릭 공격    1 원거리 전환" + (combat.Loaded + combat.reserve == 0 ? "    /    탄약 소진" : "");
            else hint.text = combat.Reloading ? "재장전 중" : combat.Loaded == 0 ?
                (combat.reserve > 0 ? "R 재장전    /    2 근접 전환" : "탄약 소진    /    2 근접 전환") :
                "WASD 이동    좌클릭 발사    R 재장전    2 근접 전환    Shift 달리기    Space 점프    Esc 일시정지";
            if (noticeUntil > Time.time && !(Fighting && combat.Loaded == 0)) hint.text = notice;
        }

        void Restart()
        {
            Time.timeScale = 1;
            var scene = gameObject.scene;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}


