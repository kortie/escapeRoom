using System;
using System.Collections.Generic;
using System.Text;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.UI
{
    /// <summary>플레이 화면과 메뉴. 게임 상태를 읽어 보여주고, 버튼 입력은 이벤트로 알린다.</summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = Vector2.one, BottomLeft = Vector2.zero,
            Bottom = new Vector2(0.5f, 0f), Right = new Vector2(1f, 0.5f), Center = new Vector2(0.5f, 0.5f);

        [SerializeField] Font font;

        readonly Queue<string> messages = new Queue<string>();
        MapDefinition map;
        InteractionController control;
        GameContext game;
        HintSelector hints;
        FocusStation boundFocus;

        RectTransform safe, play, bag, actions, message, toast, joystickRect;
        RectTransform title, menu, notebook, ending;
        Text messageText, toastText, notebookText, moveLabel, sensitivityLabel, voiceLabel, musicLabel, newGameLabel;
        Button backButton, continueButton;
        VirtualJoystick joystick;
        string shown;
        float messageTime, toastTime;
        bool endPending, confirmNew;

        /// <summary>글을 소리 내어 읽고 걸리는 시간을 돌려준다. null이면 읽던 것을 멈춘다.</summary>
        public Func<string, float> Speak { get; set; } = _ => 0f;

        /// <summary>0에서 1 사이의 소리 크기. 바뀌면 SettingsChanged로 알린다.</summary>
        public float VoiceVolume { get; set; } = 1f;
        public float MusicVolume { get; set; } = 0.7f;

        public event Action NewGame, ContinueGame, ToTitle, SettingsChanged;

        /// <summary>테스트에서 카메라 구멍을 흉내 낼 때만 쓴다. 화면에 대한 비율이다.</summary>
        public static Rect? SafeAreaOverride;

        public string CurrentMessage => shown;
        public bool EndingShown => ending.gameObject.activeSelf;

        public void Build(MapDefinition definition, InteractionController controller)
        {
            map = definition;
            control = controller;
            safe = UiFactory.Fill("SafeArea", transform);
            BuildPlay();
            BuildTitle();
            BuildMenu();
            BuildNotebook();
            BuildEnding();
            ApplySafeArea();
        }

        public void Bind(GameContext context)
        {
            game = context;
            hints = new HintSelector(map, game.Facts);
            game.Said += ShowMessage;
            game.Narrated += Enqueue;
            game.ClueFound += _ => Toast("수첩에 기록했다");
            game.ItemGained += id => { RefreshBag(); Toast("얻음: " + map.FindItem(id)?.title); };
            game.Facts.Added += OnFact;
            control.FocusChanged += OnFocus;
            RefreshBag();
            OnFocus(null);
        }

        void OnDestroy()
        {
            if (control) control.FocusChanged -= OnFocus;
        }

        // ---- 화면 구성 ----

        void BuildPlay()
        {
            play = UiFactory.Fill("Play", safe);

            joystickRect = UiFactory.Rect("Joystick", play, BottomLeft, BottomLeft, BottomLeft, new Vector2(40f, 190f), new Vector2(280f, 280f));
            UiFactory.Background(joystickRect, new Color(1f, 1f, 1f, 0.14f));
            joystick = joystickRect.gameObject.AddComponent<VirtualJoystick>();
            joystick.knob = UiFactory.Rect("Knob", joystickRect, Center, Center, Center, Vector2.zero, new Vector2(110f, 110f));
            UiFactory.Background(joystick.knob, new Color(1f, 1f, 1f, 0.45f)).raycastTarget = false;

            UiFactory.Place(UiFactory.Button("Menu", play, font, "메뉴", OpenMenu), TopLeft, new Vector2(24f, -24f), new Vector2(150f, 88f));
            UiFactory.Place(UiFactory.Button("Hint", play, font, "힌트", ShowHint), TopRight, new Vector2(-24f, -24f), new Vector2(150f, 88f));
            UiFactory.Place(UiFactory.Button("Notebook", play, font, "수첩", OpenNotebook), TopRight, new Vector2(-190f, -24f), new Vector2(150f, 88f));
            backButton = UiFactory.Button("Back", play, font, "뒤로", () => control.LeaveFocus(), UiFactory.Accent);
            UiFactory.Place(backButton, BottomLeft, new Vector2(24f, 24f), new Vector2(180f, 110f));

            bag = UiFactory.Rect("Bag", play, Right, Right, Right, new Vector2(-24f, 0f), new Vector2(210f, 560f));
            UiFactory.Stack<VerticalLayoutGroup>(bag, 14f, TextAnchor.MiddleRight);

            // 화면 너비에 맞춰 늘어나되 왼쪽의 뒤로 버튼과 겹치지 않는다.
            message = UiFactory.Rect("Message", play, BottomLeft, new Vector2(1f, 0f), Bottom, new Vector2(0f, 24f), new Vector2(-2f * 228f, 150f));
            Image background = UiFactory.Background(message, UiFactory.Panel);
            var next = message.gameObject.AddComponent<Button>();
            next.targetGraphic = background;
            next.onClick.AddListener(NextMessage);
            messageText = UiFactory.Label("Text", message, font, 36, TextAnchor.MiddleCenter);
            UiFactory.Pad(messageText, 32f, 12f);
            message.gameObject.SetActive(false);

            actions = UiFactory.Rect("Actions", play, Bottom, Bottom, Bottom, new Vector2(0f, 190f), new Vector2(1000f, 100f));
            UiFactory.Stack<HorizontalLayoutGroup>(actions, 20f, TextAnchor.MiddleCenter);

            toast = UiFactory.Rect("Toast", play, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(560f, 80f));
            UiFactory.Background(toast, UiFactory.Accent).raycastTarget = false;
            toastText = UiFactory.Label("Text", toast, font, 32, TextAnchor.MiddleCenter);
            toast.gameObject.SetActive(false);
        }

        RectTransform Modal(string name, string heading, out RectTransform column)
        {
            RectTransform root = UiFactory.Fill(name, safe);
            // 카메라 구멍 때문에 비워 둔 가장자리까지 덮는다.
            RectTransform backdrop = UiFactory.Fill("Backdrop", root);
            UiFactory.Background(backdrop, UiFactory.Backdrop);
            backdrop.offsetMin = Vector2.one * -600f;
            backdrop.offsetMax = Vector2.one * 600f;
            Text header = UiFactory.Label("Heading", root, font, 56, TextAnchor.MiddleCenter, heading);
            UiFactory.Place(header, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1400f, 100f));
            column = UiFactory.Rect("Column", root, Center, Center, Center, new Vector2(0f, -60f), new Vector2(620f, 620f));
            UiFactory.Stack<VerticalLayoutGroup>(column, 22f, TextAnchor.MiddleCenter);
            root.gameObject.SetActive(false);
            return root;
        }

        Button Row(RectTransform column, string text, Action click, Color? color = null)
        {
            Button b = UiFactory.Button(text, column, font, text, click, color);
            b.GetComponent<LayoutElement>().preferredWidth = 620f;
            return b;
        }

        static Text LabelOf(Button b) => b.GetComponentInChildren<Text>(true);

        void BuildTitle()
        {
            title = Modal("Title", map.title, out RectTransform column);
            Text summary = UiFactory.Label("Summary", column, font, 32, TextAnchor.MiddleCenter, map.summary);
            summary.gameObject.AddComponent<LayoutElement>().preferredHeight = 170f;
            continueButton = Row(column, "이어하기", () => { Hide(title); ContinueGame?.Invoke(); }, UiFactory.Accent);
            newGameLabel = LabelOf(Row(column, "새로 시작", RequestNewGame));
        }

        void BuildMenu()
        {
            menu = Modal("Pause", "잠시 멈춤", out RectTransform column);
            Row(column, "계속하기", () => Hide(menu), UiFactory.Accent);
            moveLabel = LabelOf(Row(column, "이동", () => { control.TapToMove = !control.TapToMove; ApplySettings(); }));
            sensitivityLabel = LabelOf(Row(column, "감도", () =>
            {
                control.Sensitivity = control.Sensitivity >= 1.9f ? 0.5f : control.Sensitivity + 0.5f;
                ApplySettings();
            }));
            voiceLabel = LabelOf(Row(column, "음성", () => { VoiceVolume = NextVolume(VoiceVolume); ApplySettings(); }));
            musicLabel = LabelOf(Row(column, "음악", () => { MusicVolume = NextVolume(MusicVolume); ApplySettings(); }));
            Row(column, "처음 화면으로", () => ToTitle?.Invoke());
            foreach (LayoutElement e in column.GetComponentsInChildren<LayoutElement>()) e.preferredHeight = 84f;
            column.GetComponent<VerticalLayoutGroup>().spacing = 14f;
            Text notice = UiFactory.Label("Notice", menu, font, 24, TextAnchor.MiddleCenter, "음성은 AI로 합성한 목소리입니다 (Supertonic 3)");
            notice.color = new Color(1f, 1f, 1f, 0.6f);
            UiFactory.Place(notice, Bottom, new Vector2(0f, 24f), new Vector2(1200f, 40f));
        }

        static readonly (float value, string label)[] Volumes = { (0f, "끔"), (0.35f, "작게"), (0.7f, "보통"), (1f, "크게") };
        static int VolumeStep(float v) => Array.FindLastIndex(Volumes, x => v >= x.value - 0.01f);
        static float NextVolume(float v) => Volumes[(VolumeStep(v) + 1) % Volumes.Length].value;

        void BuildNotebook()
        {
            notebook = Modal("NotebookPanel", "수첩", out RectTransform column);
            column.sizeDelta = new Vector2(1300f, 640f);
            notebookText = UiFactory.Label("Clues", column, font, 34, TextAnchor.UpperLeft);
            var layout = notebookText.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 1300f;
            layout.preferredHeight = 500f;
            Row(column, "닫기", () => Hide(notebook), UiFactory.Accent);
        }

        void BuildEnding()
        {
            ending = Modal("Ending", map.endTitle, out RectTransform column);
            column.sizeDelta = new Vector2(1200f, 600f);
            Text text = UiFactory.Label("Text", column, font, 36, TextAnchor.MiddleCenter, map.endText);
            var layout = text.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 1200f;
            layout.preferredHeight = 320f;
            Row(column, "처음 화면으로", () => ToTitle?.Invoke(), UiFactory.Accent);
            Row(column, "더 둘러보기", () => Hide(ending));
        }

        // ---- 화면 전환 ----

        public void ShowTitle(bool canContinue)
        {
            confirmNew = false;
            newGameLabel.text = "새로 시작";
            continueButton.gameObject.SetActive(canContinue);
            Show(title);
        }

        void RequestNewGame()
        {
            if (continueButton.gameObject.activeSelf && !confirmNew)
            {
                confirmNew = true;
                newGameLabel.text = "저장된 진행이 지워져요. 새로 시작할까요?";
                return;
            }
            Hide(title);
            NewGame?.Invoke();
        }

        void Show(RectTransform panel)
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            play.gameObject.SetActive(false);
            control.MoveInput = Vector2.zero;
            control.Paused = true;
        }

        void Hide(RectTransform panel)
        {
            panel.gameObject.SetActive(false);
            play.gameObject.SetActive(true);
            control.Paused = false;
        }

        void OpenMenu() { ApplySettings(); Show(menu); }

        void OpenNotebook()
        {
            var text = new StringBuilder();
            foreach (ClueEntry c in map.clues)
                if (game.Facts.Has(FactId.ClueFound(c.id))) text.Append("■ ").Append(c.title).Append('\n').Append(c.text).Append("\n\n");
            notebookText.text = text.Length > 0 ? text.ToString() : "아직 발견한 단서가 없다. 눈에 띄는 물건을 가까이서 살펴보자.";
            Show(notebook);
        }

        /// <summary>Android 뒤로 가기. 가장 위에 열린 것부터 닫는다.</summary>
        public void Back()
        {
            if (title.gameObject.activeSelf) Application.Quit();
            else if (ending.gameObject.activeSelf) Hide(ending);
            else if (notebook.gameObject.activeSelf) Hide(notebook);
            else if (menu.gameObject.activeSelf) Hide(menu);
            else if (control.Focus) control.LeaveFocus();
            else OpenMenu();
        }

        /// <summary>앱이 뒤로 갔다가 돌아왔을 때 멈춘 상태로 시작한다.</summary>
        public void PauseIfPlaying()
        {
            if (!control.Paused) OpenMenu();
        }

        void ApplySettings()
        {
            RefreshSettings();
            SettingsChanged?.Invoke();
        }

        public void RefreshSettings()
        {
            moveLabel.text = control.TapToMove ? "이동: 눌러서 이동" : "이동: 조이스틱";
            voiceLabel.text = "음성: " + Volumes[VolumeStep(VoiceVolume)].label;
            musicLabel.text = "음악과 빗소리: " + Volumes[VolumeStep(MusicVolume)].label;
            sensitivityLabel.text = $"시점 감도: {control.Sensitivity:0.0}";
            joystickRect.gameObject.SetActive(!control.TapToMove && !control.Focus);
        }

        // ---- 플레이 표시 ----

        void OnFact(string fact)
        {
            RefreshBag();
            if (fact == map.endFact) endPending = true;
        }

        void RefreshBag()
        {
            UiFactory.Clear(bag);
            foreach (ItemEntry item in map.items)
            {
                if (!game.Owns(item.id)) continue;
                ItemEntry captured = item;
                UiFactory.Button("Item " + item.id, bag, font, item.title, () =>
                {
                    if (control.Focus) control.UseItem(captured.id);
                    else game.Say(captured.description);
                });
            }
        }

        void OnFocus(FocusStation station)
        {
            if (boundFocus) boundFocus.ActionsChanged -= RefreshActions;
            boundFocus = station;
            if (boundFocus) boundFocus.ActionsChanged += RefreshActions;
            backButton.gameObject.SetActive(station);
            RefreshSettings();
            RefreshActions();
        }

        void RefreshActions()
        {
            UiFactory.Clear(actions);
            if (!boundFocus) return;
            foreach (FocusAction a in boundFocus.Actions) UiFactory.Button("Action " + a.Label, actions, font, a.Label, a.Run);
        }

        void ShowHint()
        {
            string hint = hints.Next(out int level, out int count);
            if (hint == null) ShowMessage(CommonLines.NoHint);
            else ShowMessage($"힌트 {level}/{count}. {hint}", hint);
        }

        void Enqueue(string text)
        {
            if (text == shown || messages.Contains(text)) return;
            messages.Enqueue(text);
            if (shown == null) NextMessage();
        }

        void NextMessage()
        {
            ShowMessage(messages.Count > 0 ? messages.Dequeue() : null);
        }

        void ShowMessage(string text) => ShowMessage(text, text);

        void ShowMessage(string text, string spoken)
        {
            shown = text;
            message.gameObject.SetActive(shown != null);
            float speech = Speak(spoken);
            if (shown == null) return;
            messageText.text = shown;
            messageTime = Mathf.Max(2.5f + shown.Length * 0.09f, speech + 0.6f); // 말이 끝나기 전에 자막이 사라지지 않게
        }

        void Toast(string text)
        {
            toastText.text = text;
            toastTime = 2.2f;
            toast.gameObject.SetActive(true);
        }

        void Update()
        {
            ApplySafeArea();
            if (game == null || control.Paused) return;
            control.MoveInput = control.TapToMove || control.Focus ? Vector2.zero : joystick.Value;
            if (toastTime > 0f && (toastTime -= Time.deltaTime) <= 0f) toast.gameObject.SetActive(false);
            if (shown != null && (messageTime -= Time.deltaTime) <= 0f) NextMessage();
            if (endPending && shown == null)
            {
                endPending = false;
                control.LeaveFocus();
                Show(ending);
            }
        }

        void ApplySafeArea()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            if (SafeAreaOverride is Rect fixedArea)
            {
                safe.anchorMin = fixedArea.min;
                safe.anchorMax = fixedArea.max;
                return;
            }
            Rect area = Screen.safeArea;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        }
    }
}
