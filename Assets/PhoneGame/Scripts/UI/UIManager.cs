using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PhoneGame
{
    /// <summary>Builds and drives the whole mobile UI: HUD, touch controls and modal panels.</summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        enum Panel { None, Inventory, Craft, Quests, Dialog, Menu, Death }

        static readonly Color PanelBg = new Color(0.1f, 0.12f, 0.16f, 0.96f);
        static readonly Color RowBg = new Color(1f, 1f, 1f, 0.06f);
        static readonly Color BtnBlue = new Color(0.22f, 0.45f, 0.8f, 0.95f);
        static readonly Color BtnGreen = new Color(0.25f, 0.62f, 0.32f, 0.95f);
        static readonly Color BtnGray = new Color(0.35f, 0.37f, 0.42f, 0.95f);
        static readonly Color BtnRed = new Color(0.75f, 0.28f, 0.25f, 0.95f);

        RectTransform root, safe;

        // HUD
        RectTransform hpFill, xpFill;
        Text hpText, levelText, clockText, coordText, questText, promptText;
        RectTransform toastRoot;
        readonly List<KeyValuePair<Text, float>> toasts = new List<KeyValuePair<Text, float>>();
        Image hurtFlash;
        float hurtAlpha;

        // Controls
        VirtualJoystick joystick;
        ActionButton attackBtn, jumpBtn;
        Button interactBtn, potionBtn;

        // Modal
        GameObject modal;
        RectTransform window, listContent;
        Text windowTitle, windowHeader;
        Button closeBtn;
        Panel current = Panel.None;
        NPC dialogNpc;
        bool confirmNewWorld;

        PlayerController Player => PlayerController.Instance;
        PlayerStats Stats => PlayerStats.Instance;
        GameManager GM => GameManager.Instance;

        public static UIManager Create(Transform parent)
        {
            var go = new GameObject("UI", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var ui = go.AddComponent<UIManager>();
            ui.Build(parent);
            return ui;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (current != Panel.None) Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------ build
        void Build(Transform parent)
        {
            Instance = this;
            EnsureEventSystem(parent);

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;

            var look = UIFactory.Image("LookArea", root, new Color(0, 0, 0, 0));
            UIFactory.Stretch(look.rectTransform);
            look.gameObject.AddComponent<TouchLookArea>();

            hurtFlash = UIFactory.Image("HurtFlash", root, new Color(0.8f, 0f, 0f, 0f));
            UIFactory.Stretch(hurtFlash.rectTransform);
            hurtFlash.raycastTarget = false;

            safe = UIFactory.Rect("SafeArea", root);
            UIFactory.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            BuildHud();
            BuildControls();
            BuildModal();

            GameEvents.Toast += AddToast;
            GameEvents.PlayerHurt += OnPlayerHurt;
            GameEvents.InventoryChanged += OnDataChanged;
            GameEvents.QuestsChanged += OnDataChanged;
        }

        static void EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current != null) return;
#if UNITY_2023_1_OR_NEWER
            if (FindFirstObjectByType<EventSystem>() != null) return;
#else
            if (FindObjectOfType<EventSystem>() != null) return;
#endif
            var go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildHud()
        {
            // HP bar
            var hpBg = UIFactory.Image("HpBg", safe, new Color(0, 0, 0, 0.55f));
            UIFactory.Place(hpBg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(460, 40));
            var fill = UIFactory.Image("HpFill", hpBg.transform, new Color(0.85f, 0.2f, 0.22f));
            hpFill = fill.rectTransform;
            UIFactory.Stretch(hpFill, 4, 4, 4, 4);
            hpFill.anchorMax = new Vector2(1, 1);
            hpText = UIFactory.OutlinedText(hpBg.transform, "100/100", 24, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Stretch(hpText.rectTransform);

            // Level + XP
            levelText = UIFactory.OutlinedText(safe, "Lv.1", 30, new Color(1f, 0.9f, 0.4f), TextAnchor.MiddleLeft);
            UIFactory.Place(levelText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -78), new Vector2(120, 36));
            var xpBg = UIFactory.Image("XpBg", safe, new Color(0, 0, 0, 0.55f));
            UIFactory.Place(xpBg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -88), new Vector2(350, 16));
            var xf = UIFactory.Image("XpFill", xpBg.transform, new Color(0.35f, 0.7f, 1f));
            xpFill = xf.rectTransform;
            UIFactory.Stretch(xpFill, 2, 2, 2, 2);

            // Quest tracker
            questText = UIFactory.OutlinedText(safe, "", 26, Color.white, TextAnchor.UpperLeft);
            UIFactory.Place(questText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -125), new Vector2(640, 300));

            // Clock + coordinates
            clockText = UIFactory.OutlinedText(safe, "", 32, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Place(clockText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(600, 46));
            coordText = UIFactory.OutlinedText(safe, "", 22, new Color(0.85f, 0.85f, 0.85f), TextAnchor.MiddleCenter);
            UIFactory.Place(coordText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(600, 30));

            // Top-right menu buttons
            string[] labels = { "菜单", "任务", "合成", "背包" };
            Panel[] panels = { Panel.Menu, Panel.Quests, Panel.Craft, Panel.Inventory };
            for (int i = 0; i < labels.Length; i++)
            {
                Panel p = panels[i];
                var b = UIFactory.Button(safe, labels[i], new Color(0.1f, 0.12f, 0.16f, 0.75f), () => Open(p), 30);
                UIFactory.Place((RectTransform)b.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30 - i * 165, -26), new Vector2(150, 80));
            }

            // Prompt + toasts
            promptText = UIFactory.OutlinedText(safe, "", 28, new Color(1f, 0.95f, 0.6f), TextAnchor.MiddleCenter);
            UIFactory.Place(promptText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(900, 50));

            toastRoot = UIFactory.Rect("Toasts", safe);
            UIFactory.Place(toastRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(900, 320));
            var vlg = toastRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.spacing = 6;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
        }

        void BuildControls()
        {
            joystick = VirtualJoystick.Create(safe);

            attackBtn = ActionButton.Create(safe, "攻击", new Color(0.85f, 0.3f, 0.25f, 0.85f), new Vector2(-220, 220), 230, 40);
            jumpBtn = ActionButton.Create(safe, "跳跃", new Color(0.25f, 0.5f, 0.85f, 0.85f), new Vector2(-455, 135), 150, 32);
            jumpBtn.OnPressed = () => { if (Player != null) Player.QueueJump(); };

            interactBtn = UIFactory.Button(safe, "对话", new Color(0.95f, 0.7f, 0.15f, 0.9f), () => { if (Player != null) Player.TryInteract(); }, 32, UIFactory.CircleSprite);
            UIFactory.Place((RectTransform)interactBtn.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-440, 360), new Vector2(160, 160));
            interactBtn.gameObject.SetActive(false);

            potionBtn = UIFactory.Button(safe, "药水", new Color(0.8f, 0.3f, 0.5f, 0.85f), UseBestHeal, 24, UIFactory.CircleSprite);
            UIFactory.Place((RectTransform)potionBtn.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-200, 450), new Vector2(130, 130));
        }

        void BuildModal()
        {
            var dim = UIFactory.Image("Modal", root, new Color(0, 0, 0, 0.6f));
            UIFactory.Stretch(dim.rectTransform);
            modal = dim.gameObject;

            var win = UIFactory.Image("Window", dim.transform, PanelBg);
            window = win.rectTransform;
            UIFactory.Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 880));

            windowTitle = UIFactory.Text(window, "", 46, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Place(windowTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(900, 70));

            closeBtn = UIFactory.Button(window, "关闭", BtnRed, Close, 30);
            UIFactory.Place((RectTransform)closeBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(150, 70));

            windowHeader = UIFactory.Text(window, "", 26, new Color(0.85f, 0.88f, 0.95f), TextAnchor.MiddleCenter);
            UIFactory.Place(windowHeader.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(1200, 50));

            var area = UIFactory.Rect("List", window);
            UIFactory.Stretch(area, 30, 30, 160, 30);
            listContent = UIFactory.ScrollList(area);

            modal.SetActive(false);
        }

        // ------------------------------------------------------------------ runtime
        void Update()
        {
            var stats = Stats;
            var player = Player;
            if (stats == null || player == null) return;

            float hpRatio = Mathf.Clamp01(stats.Hp / stats.MaxHp);
            hpFill.anchorMax = new Vector2(hpRatio, 1);
            hpText.text = $"{Mathf.CeilToInt(stats.Hp)}/{Mathf.CeilToInt(stats.MaxHp)}";
            levelText.text = $"Lv.{stats.Level}";
            xpFill.anchorMax = new Vector2(Mathf.Clamp01((float)stats.Xp / stats.XpToNext), 1);
            if (DayNightCycle.Instance != null) clockText.text = DayNightCycle.Instance.ClockText;
            Vector3 p = player.transform.position;
            coordText.text = TerrainSampler.InVillage(p) ? $"新手村（安全区）  X {p.x:0}  Z {p.z:0}" : $"X {p.x:0}  Z {p.z:0}";
            if (GM != null) questText.text = GM.Quests.TrackerText();

            bool hudActive = current == Panel.None;
            var npc = player.NearestNPC;
            bool showInteract = hudActive && npc != null;
            if (interactBtn.gameObject.activeSelf != showInteract) interactBtn.gameObject.SetActive(showInteract);
            promptText.text = showInteract ? $"靠近了 {npc.DisplayName}，点击「对话」" : "";

            if (GM != null)
            {
                var inv = GM.Inventory;
                int potions = inv.Count(ItemId.HealthPotion), berries = inv.Count(ItemId.Berry);
                UIFactory.SetLabel(potionBtn, potions > 0 ? $"药水\n×{potions}" : berries > 0 ? $"浆果\n×{berries}" : "药水\n×0");
            }

            player.MoveInput = hudActive ? joystick.Value : Vector2.zero;
            player.AttackHeld = hudActive && attackBtn.Held;

            if (hurtAlpha > 0f)
            {
                hurtAlpha = Mathf.Max(0f, hurtAlpha - Time.unscaledDeltaTime * 1.5f);
                hurtFlash.color = new Color(0.8f, 0f, 0f, hurtAlpha);
            }

            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - toasts[i].Value;
                var t = toasts[i].Key;
                if (age > 3f)
                {
                    Destroy(t.gameObject);
                    toasts.RemoveAt(i);
                }
                else if (age > 2.3f)
                {
                    var c = t.color;
                    t.color = new Color(c.r, c.g, c.b, 1f - (age - 2.3f) / 0.7f);
                }
            }

            if (stats.IsDead && current != Panel.Death) Open(Panel.Death);
        }

        void AddToast(string msg)
        {
            if (toastRoot == null) return;
            while (toasts.Count >= 5)
            {
                Destroy(toasts[0].Key.gameObject);
                toasts.RemoveAt(0);
            }
            var t = UIFactory.OutlinedText(toastRoot, msg, 30, Color.white, TextAnchor.MiddleCenter);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
            toasts.Add(new KeyValuePair<Text, float>(t, Time.unscaledTime));
        }

        void OnPlayerHurt() => hurtAlpha = 0.35f;

        void OnDataChanged()
        {
            if (current == Panel.Inventory || current == Panel.Craft || current == Panel.Quests) Refresh();
        }

        void UseBestHeal()
        {
            if (GM == null) return;
            var inv = GM.Inventory;
            if (inv.Count(ItemId.HealthPotion) > 0) inv.Use(ItemId.HealthPotion);
            else if (inv.Count(ItemId.Berry) > 0) inv.Use(ItemId.Berry);
            else GameEvents.RaiseToast("没有可用的恢复道具，去合成生命药水吧");
        }

        // ------------------------------------------------------------------ panels
        void Open(Panel p)
        {
            if (current == Panel.Death && p != Panel.Death) return;
            current = p;
            confirmNewWorld = false;
            modal.SetActive(true);
            Time.timeScale = 0f;
            if (Player != null) Player.InputLocked = true;
            joystick.ResetStick();
            Refresh();
        }

        public void OpenDialog(NPC npc)
        {
            dialogNpc = npc;
            Open(Panel.Dialog);
        }

        void Close()
        {
            if (current == Panel.Death) return;
            current = Panel.None;
            dialogNpc = null;
            modal.SetActive(false);
            Time.timeScale = 1f;
            if (Player != null) Player.InputLocked = false;
        }

        void ClearList()
        {
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                var c = listContent.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
        }

        void Refresh()
        {
            if (GM == null) return;
            ClearList();
            closeBtn.gameObject.SetActive(current != Panel.Death);
            windowHeader.text = "";
            switch (current)
            {
                case Panel.Inventory: BuildInventory(); break;
                case Panel.Craft: BuildCraft(); break;
                case Panel.Quests: BuildQuests(); break;
                case Panel.Dialog: BuildDialog(); break;
                case Panel.Menu: BuildMenu(); break;
                case Panel.Death: BuildDeath(); break;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);
            listContent.anchoredPosition = Vector2.zero;
        }

        Text AddTextRow(string text, int size = 28, float height = 0f, TextAnchor align = TextAnchor.UpperLeft)
        {
            var t = UIFactory.Text(listContent, text, size, Color.white, align);
            var le = t.gameObject.AddComponent<LayoutElement>();
            if (height > 0f) { le.minHeight = height; le.preferredHeight = height; }
            return t;
        }

        RectTransform AddButtonsRow(params (string label, Color color, UnityEngine.Events.UnityAction action)[] buttons)
        {
            var row = UIFactory.Rect("Buttons", listContent);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 90; le.preferredHeight = 90;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 20;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            foreach (var b in buttons)
            {
                var btn = UIFactory.Button(row, b.label, b.color, b.action, 32);
                var ble = btn.gameObject.AddComponent<LayoutElement>();
                ble.preferredWidth = 300; ble.minWidth = 240;
            }
            return row;
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        void BuildInventory()
        {
            windowTitle.text = "背包";
            var inv = GM.Inventory;
            var w = inv.BestWeapon();
            var tool = inv.BestTool();
            windowHeader.text = $"武器：{(w != null ? w.name : "空手")}（攻击 {Stats.AttackDamage:0}）    " +
                                $"工具：{(tool != null ? tool.name : "无")}    护甲：{(inv.Count(ItemId.LeatherArmor) > 0 ? "皮甲（减伤30%）" : "无")}";
            if (inv.IsEmpty)
            {
                AddTextRow("背包是空的。去砍树、挖矿、打怪，探索这片大陆吧！", 30, 120, TextAnchor.MiddleCenter);
                return;
            }
            foreach (var kv in inv.Items)
            {
                var def = ItemDatabase.Get(kv.Key);
                var row = UIFactory.Row(listContent, 110, RowBg);
                var sw = UIFactory.Image("Icon", row, def.color, UIFactory.CircleSprite);
                UIFactory.Place(sw.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(76, 76));
                var name = UIFactory.Text(row, $"{def.name}  <color=#FFD966>×{kv.Value}</color>", 32, Color.white, TextAnchor.MiddleLeft);
                UIFactory.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(120, -8), new Vector2(800, 50));
                var desc = UIFactory.Text(row, def.desc, 22, new Color(0.75f, 0.78f, 0.85f), TextAnchor.MiddleLeft);
                UIFactory.Place(desc.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(120, 8), new Vector2(800, 40));
                if (def.kind == ItemKind.Consumable)
                {
                    ItemId id = kv.Key;
                    var b = UIFactory.Button(row, "使用", BtnGreen, () => inv.Use(id), 30);
                    UIFactory.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(170, 76));
                }
            }
        }

        void BuildCraft()
        {
            windowTitle.text = "合成";
            windowHeader.text = "收集材料，制作更强的装备与道具";
            var inv = GM.Inventory;
            foreach (var r in Crafting.Recipes)
            {
                var def = ItemDatabase.Get(r.result);
                bool can = Crafting.CanCraft(r, inv);
                var row = UIFactory.Row(listContent, 130, RowBg);
                var sw = UIFactory.Image("Icon", row, def.color, UIFactory.CircleSprite);
                UIFactory.Place(sw.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(80, 80));
                int owned = inv.Count(r.result);
                var name = UIFactory.Text(row, $"{def.name}{(owned > 0 ? $"  <color=#9AA>(已有 {owned})</color>" : "")}   <size=22><color=#BBC>{def.desc}</color></size>", 32, Color.white, TextAnchor.MiddleLeft);
                UIFactory.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(124, -10), new Vector2(860, 56));
                var costSb = new System.Text.StringBuilder("需要：");
                foreach (var c in r.cost)
                {
                    int have = inv.Count(c.item);
                    string col = have >= c.count ? "8EE68E" : "FF7B7B";
                    costSb.Append($"<color=#{col}>{ItemDatabase.Name(c.item)} {have}/{c.count}</color>   ");
                }
                var cost = UIFactory.Text(row, costSb.ToString(), 24, Color.white, TextAnchor.MiddleLeft);
                UIFactory.Place(cost.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(124, 12), new Vector2(860, 44));
                Recipe recipe = r;
                var b = UIFactory.Button(row, "制作", can ? BtnGreen : BtnGray, () => Crafting.Craft(recipe, inv), 30);
                b.interactable = can;
                UIFactory.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(170, 80));
            }
        }

        void BuildQuests()
        {
            windowTitle.text = "任务";
            var qs = GM.Quests;
            int active = 0, done = 0;
            foreach (var q in QuestDatabase.All)
            {
                var st = qs.State(q.id);
                if (st == QuestState.Active) active++;
                if (st == QuestState.Completed) done++;
            }
            windowHeader.text = $"进行中 {active}   已完成 {done}/{QuestDatabase.All.Count}";

            bool any = false;
            foreach (var q in QuestDatabase.All)
            {
                var st = qs.State(q.id);
                if (st != QuestState.Active) continue;
                any = true;
                bool ready = qs.IsReady(q);
                var row = UIFactory.Row(listContent, 140, RowBg);
                var title = UIFactory.Text(row, $"<b>{q.title}</b>   <size=22><color=#AAB>委托人：{QuestDatabase.GiverName(q.giver)}</color></size>" +
                                                (ready ? "   <color=#7CFC00>可提交</color>" : ""), 32, Color.white, TextAnchor.MiddleLeft);
                UIFactory.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -10), new Vector2(1150, 50));
                var obj = UIFactory.Text(row, $"目标：{qs.Objective(q)}\n奖励：{qs.RewardText(q)}", 24, new Color(0.85f, 0.88f, 0.95f), TextAnchor.UpperLeft);
                UIFactory.Place(obj.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -62), new Vector2(1150, 70));
            }
            if (!any) AddTextRow("当前没有进行中的任务。\n去和头顶有<color=#FFD700>黄色标记</color>的村民对话来接取任务。", 28, 120, TextAnchor.MiddleCenter);

            if (done > 0)
            {
                AddTextRow("<color=#8EE68E>已完成</color>", 28, 50);
                foreach (var q in QuestDatabase.All)
                    if (qs.State(q.id) == QuestState.Completed)
                        AddTextRow($"  ✔ {q.title}  <color=#99A>（{QuestDatabase.GiverName(q.giver)}）</color>", 24, 36);
            }
        }

        void BuildDialog()
        {
            var npc = dialogNpc;
            if (npc == null) { Close(); return; }
            windowTitle.text = npc.DisplayName;
            var qs = GM.Quests;

            var turnIn = qs.GetTurnIn(npc.NpcId);
            if (turnIn != null)
            {
                windowHeader.text = $"任务：{turnIn.title}";
                AddTextRow(turnIn.completeText + $"\n\n<color=#FFD966>奖励：{qs.RewardText(turnIn)}</color>", 32, 260);
                AddButtonsRow(("提交任务", BtnGreen, () => { qs.TurnIn(turnIn); Refresh(); }), ("离开", BtnGray, Close));
                return;
            }

            var avail = qs.GetAvailable(npc.NpcId);
            if (avail != null)
            {
                windowHeader.text = $"新任务：{avail.title}";
                AddTextRow(avail.offerText + $"\n\n<color=#9FD3FF>目标：{qs.Objective(avail)}</color>\n<color=#FFD966>奖励：{qs.RewardText(avail)}</color>", 32, 340);
                AddButtonsRow(("接受任务", BtnBlue, () => { qs.Accept(avail); Close(); }), ("稍后再说", BtnGray, Close));
                return;
            }

            var activeQ = qs.GetActive(npc.NpcId);
            if (activeQ != null)
            {
                windowHeader.text = $"进行中：{activeQ.title}";
                AddTextRow($"事情办得怎么样了？\n\n<color=#9FD3FF>{qs.Objective(activeQ)}</color>", 32, 220);
                AddButtonsRow(("我这就去", BtnGray, Close));
                return;
            }

            AddTextRow(npc.RandomLine(), 32, 180);
            AddButtonsRow(("再见", BtnGray, Close));
        }

        void BuildMenu()
        {
            windowTitle.text = "菜单";
            var dn = DayNightCycle.Instance;
            windowHeader.text = $"世界种子 {GM.Seed}   {(dn != null ? dn.ClockText : "")}   等级 Lv.{Stats.Level}";
            AddButtonsRow(("继续游戏", BtnBlue, Close), ("保存游戏", BtnGreen, () => { GM.Save(); GameEvents.RaiseToast("游戏已保存"); }));
            AddButtonsRow((confirmNewWorld ? "确认？再点一次" : "开始新世界", BtnRed, () =>
            {
                if (!confirmNewWorld) { confirmNewWorld = true; Refresh(); return; }
                Close();
                GM.NewWorld();
            }));
            AddTextRow(
                "<b>操作说明</b>\n" +
                "· 左侧屏幕任意位置按住拖动：移动\n" +
                "· 右侧屏幕拖动：旋转视角；双指捏合：缩放\n" +
                "· 「攻击」：攻击怪物 / 砍树 / 采矿（按住可连续攻击，会自动瞄准最近目标）\n" +
                "· 「对话」：靠近村民时出现，接取与提交任务\n" +
                "· 「药水」：快速使用生命药水或浆果\n" +
                "· 电脑调试：WASD 移动，空格跳跃，J 攻击，E 对话，滚轮缩放\n\n" +
                "<b>小贴士</b>\n" +
                "· 新手村是安全区，怪物不会进入，并且回血更快\n" +
                "· 夜晚怪物更多更强；山地有铁矿和石巨像，雪山有水晶\n" +
                "· 游戏每 30 秒自动保存，切到后台时也会保存",
                24, 520);
        }

        void BuildDeath()
        {
            windowTitle.text = "你倒下了……";
            windowHeader.text = "背包物品不会丢失";
            AddTextRow("勇者，别灰心。休整之后再次出发吧！", 32, 160, TextAnchor.MiddleCenter);
            AddButtonsRow(("在村庄复活", BtnGreen, () =>
            {
                Stats.Respawn();
                current = Panel.Dialog; // allow Close() to run
                Close();
            }));
        }
    }
}
