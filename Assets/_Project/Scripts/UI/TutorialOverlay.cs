using System;
using System.Collections.Generic;
using BlindProtocol.Core;
using BlindProtocol.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlindProtocol.UI
{
    // Skippable short tutorial. Every step reads a real mission state change, not proximity or text.
    public sealed class TutorialOverlay : MonoBehaviour
    {
        // Built to take about two to three minutes. The card never closes on its own before completion.
        private const float CompleteSeconds = 6f;
        private struct Step
        {
            public Func<string> Text;
            public Func<bool> Done;
        }

        private PrototypeGameManager manager;
        private GameObject canvasObject;
        private GameObject panel;
        private TextMeshProUGUI heading;
        private TextMeshProUGUI taskText;
        private TextMeshProUGUI timerText;
        private TextMeshProUGUI progressText;
        private bool running;
        private float startedAt;
        private float completeUntil;
        private bool completionShown;
        private int stepIndex;
        private readonly List<Step> steps = new();

        public bool Running => running;
        public int CurrentStep => stepIndex;

        public void Initialize(PrototypeGameManager gameManager)
        {
            manager = gameManager != null ? gameManager : throw new ArgumentNullException(nameof(gameManager));
            Build();
            panel.SetActive(false);
            manager.MissionRestarted += HandleMissionRestarted;
        }

        public void Begin()
        {
            BuildSteps();
            running = true;
            completionShown = false;
            stepIndex = 0;
            startedAt = Time.unscaledTime;
            completeUntil = 0f;
            heading.text = "FIELD TRAINING";
            heading.color = new Color(.35f, .9f, 1f);
            panel.SetActive(true);
            RefreshText();
        }

        public void Stop()
        {
            running = false;
            panel.SetActive(false);
            if (manager != null) manager.Announce("Tutorial closed. F1 opens the briefing.");
        }

        private void HandleMissionRestarted()
        {
            if (running) Begin();
        }

        private void Update()
        {
            if (!running) return;
            // Keep the training card off the Hacker controls. Progress still advances in the background.
            bool showPanel = !manager.HackerView;
            if (panel.activeSelf != showPanel) panel.SetActive(showPanel);
            int elapsed = Mathf.FloorToInt(Time.unscaledTime - startedAt);
            if (completionShown)
            {
                timerText.text = "TRAINING COMPLETE";
                if (Time.unscaledTime >= completeUntil) { running = false; panel.SetActive(false); }
                return;
            }
            timerText.text = $"ABOUT 3 MINUTES // {elapsed / 60}:{elapsed % 60:00} // SKIP OR RESTART ANY TIME";
            if (manager == null || manager.EscapeComplete)
            {
                ShowComplete();
                return;
            }
            // BP-05: a failed mission must not keep asking for training steps.
            if (manager.MissionFailed)
            {
                running = false;
                panel.SetActive(false);
                return;
            }
            // Skip every step that the player already finished, even before its instruction appeared.
            for (int guard = 0; guard < 32 && stepIndex < steps.Count && steps[stepIndex].Done(); guard++) stepIndex++;
            if (stepIndex >= steps.Count)
            {
                ShowComplete();
                return;
            }
            RefreshText();
        }

        private void RefreshText()
        {
            if (stepIndex >= steps.Count) return;
            progressText.text = $"STEP {stepIndex + 1} OF {steps.Count}";
            taskText.text = steps[stepIndex].Text();
        }

        private void ShowComplete()
        {
            if (completionShown) return;
            completionShown = true;
            completeUntil = Time.unscaledTime + CompleteSeconds;
            heading.text = "TRAINING COMPLETE";
            heading.color = new Color(.45f, 1f, .6f);
            progressText.text = "MISSION DONE";
            taskText.text = "All training steps are complete. F9 restarts the short mission. F1 opens the briefing.";
        }

        private void BuildSteps()
        {
            steps.Clear();
            if (manager.Plan.Variant == MissionVariant.Full) BuildFullSteps(); else BuildShortSteps();
        }

        private void BuildShortSteps()
        {
            steps.Add(new Step
            {
                Text = () => "REQUEST THE INTAKE HACK // Walk to the Intake terminal and press " +
                    GameplayInput.Label(GameplayControl.Interact) + ". Press Tab to open the Hacker tools.",
                Done = () => manager.GetTerminalPhase(FindComputer("pc-alpha")) != TerminalPhase.Available
            });
            steps.Add(new Step
            {
                Text = () => manager.GetTerminalPhase(FindComputer("pc-alpha")) == TerminalPhase.Processing
                    ? $"INTAKE IS PROCESSING // {manager.ActiveHackProgress * 100f:0}%. Wait for it to finish, then press Tab."
                    : "PROCESS THE INTAKE HACK // Press Tab for Hacker view, press START on Intake, then enter the 3-symbol code with keys 1-4.",
                Done = () => { PrototypeComputer pc = FindComputer("pc-alpha"); return pc != null && pc.Completed; }
            });
            steps.Add(new Step
            {
                Text = () => manager.GetTerminalPhase(FindComputer("pc-beta")) == TerminalPhase.Processing
                    ? $"ARCHIVE IS PROCESSING // {manager.ActiveHackProgress * 100f:0}%. Wait for completion."
                    : manager.GetTerminalPhase(FindComputer("pc-beta")) == TerminalPhase.Requested
                        ? "PROCESS THE ARCHIVE HACK // Press Tab for Hacker view. Press START on Archive and solve its sequence lock."
                        : "REQUEST THE ARCHIVE HACK // Walk to Archive and press " +
                          GameplayInput.Label(GameplayControl.Interact) + ". Process it in Hacker view.",
                Done = () => { PrototypeComputer pc = FindComputer("pc-beta"); return pc != null && pc.Completed; }
            });
            steps.Add(new Step
            {
                Text = () => Station == null ? "SYNTHESIS // station not found."
                    : Station.AwaitingInput
                        ? "ENTER THE REAGENT SEQUENCE // Hacker recipe: " + RecipeText()
                        : Station.WaitingForHacker
                            ? "AUTHORIZE ANALYSIS // Press Tab for Hacker view. Press AUTHORIZE on Analysis."
                            : Station.ReadyToCarry
                                ? "PICK UP THE CONTAINER // Press " + GameplayInput.Label(GameplayControl.Interact) + " at Analysis."
                                : "REQUEST SYNTHESIS AT ANALYSIS // Press " + GameplayInput.Label(GameplayControl.Interact) + " at the Analysis station.",
                Done = () => Station != null && (Station.ReadyToCarry || Station.InTransit || Station.Completed)
            });
            steps.Add(new Step
            {
                Text = () => Station != null && Station.InTransit
                    ? "DELIVER THE CONTAINER // Walk to Dispatch. Sprinting, impacts and " +
                      GameplayInput.Label(GameplayControl.DropContainer) + " break it."
                    : "DELIVER THE CONTAINER // Pick it up at Analysis, walk to Dispatch and press " +
                      GameplayInput.Label(GameplayControl.Interact) + ".",
                Done = () => Station != null && Station.Completed
            });
            steps.Add(new Step
            {
                Text = () => manager.MissionComplete
                    ? "EXTRACT // Red Alert is active. Walk through the open exit airlock beside the Dispatch pad."
                    : "EXTRACT // Finish both hacks and the delivery first.",
                Done = () => manager.EscapeComplete
            });
        }

        private void BuildFullSteps()
        {
            steps.Add(new Step
            {
                Text = () => "REQUEST THE THREE TERMINAL HACKS // Press " + GameplayInput.Label(GameplayControl.Interact) +
                    " at each terminal. The Hacker starts each one by solving a 3-symbol sequence lock.",
                Done = () => manager.CompletedPcs >= manager.RequiredPcs
            });
            steps.Add(new Step
            {
                Text = () => "SYNTHESIZE THE REAGENTS // Request each station as the Field Agent. Authorize and read the recipe in Hacker view.",
                Done = () => manager.CompletedChemicals >= 1
            });
            steps.Add(new Step
            {
                Text = () => $"TWO-AGENT SWITCH // Two distinct Field Agents activate the containment consoles within {manager.Difficulty.synchronizationSeconds:0.#} seconds.",
                Done = () => manager.SwitchComplete
            });
            steps.Add(new Step
            {
                Text = () => "DELIVER EVERY CONTAINER TO DISPATCH // Walk. Sprinting and impacts break the cargo.",
                Done = () => manager.CompletedChemicals >= manager.RequiredChemicals
            });
            steps.Add(new Step
            {
                Text = () => "EXTRACT // When every objective is complete, all Field Agents walk through the Dispatch exit airlock.",
                Done = () => manager.EscapeComplete
            });
        }

        private PrototypeComputer FindComputer(string id) => manager.Computers.Find(item => item.Id == id);
        private PrototypeChemicalStation Station => manager.Stations.Find(item => manager.IsRequiredChemical(item.Id));

        private string RecipeText()
        {
            if (Station == null) return "open the Hacker view";
            IReadOnlyList<ChemicalReagent> recipe = manager.GetRecipeForTraining(Station);
            if (recipe.Count == 0) return (manager.OfflineLocalTools ? "press Tab and read the recipe in Hacker view" : "ask the Hacker for the recipe");
            string text = string.Empty;
            for (int index = 0; index < recipe.Count; index++)
                text += (index == 0 ? string.Empty : " - ") + GameplayInput.Label(recipe[index] switch
                {
                    ChemicalReagent.Alpha => GameplayControl.Alpha,
                    ChemicalReagent.Beta => GameplayControl.Beta,
                    _ => GameplayControl.Gamma
                });
            return string.IsNullOrEmpty(text) ? (manager.OfflineLocalTools ? "press Tab and read the recipe in Hacker view" : "ask the Hacker for the recipe") : text;
        }

        private void Build()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            canvasObject = new GameObject("Tutorial UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.AddComponent<VisualThemeBinder>();
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            panel = new GameObject("Tutorial Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-24, -24);
            rect.sizeDelta = new Vector2(520, 0);
            panel.GetComponent<Image>().color = new Color(.015f, .035f, .05f, .95f);
            VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            heading = CreateText("FIELD TRAINING", 26, 36, font);
            heading.color = new Color(.35f, .9f, 1f);
            progressText = CreateText(string.Empty, 16, 24, font);
            progressText.color = new Color(.72f, .82f, .88f);
            timerText = CreateText(string.Empty, 16, 24, font);
            timerText.color = new Color(.95f, .8f, .4f);
            taskText = CreateText(string.Empty, 19, 130, font);
            Button restart = CreateButton("RESTART TUTORIAL", Begin, font);
            restart.GetComponentInChildren<TextMeshProUGUI>().color = new Color(.9f, .94f, 1f);
            CreateButton("SKIP TUTORIAL", Stop, font);
        }

        private TextMeshProUGUI CreateText(string value, float size, float height, TMP_FontAsset font)
        {
            GameObject go = new("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(panel.transform, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            go.GetComponent<LayoutElement>().preferredHeight = height;
            return text;
        }

        private Button CreateButton(string label, Action action, TMP_FontAsset font)
        {
            GameObject go = new(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(panel.transform, false);
            go.GetComponent<Image>().color = new Color(.08f, .22f, .28f, 1f);
            go.GetComponent<LayoutElement>().preferredHeight = 38;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(() => action());
            GameObject textObject = new("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(go.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 18;
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            return button;
        }

        private void OnDestroy()
        {
            if (manager != null) manager.MissionRestarted -= HandleMissionRestarted;
        }
    }
}
