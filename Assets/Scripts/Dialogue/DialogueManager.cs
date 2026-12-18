using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RPG.Gameplay;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Dialogue
{
    /// Rozmowa w stylu BG3: kamera zbliża się na rozmówcę, HUD znika, na dole ekranu ciemny gradient
    /// z imieniem mówiącego, tekstem pisanym znak po znaku i ponumerowaną listą odpowiedzi (klawisze 1-9).
    /// Testy umiejętności otwierają okno rzutu k20 (DiceRollOverlay).
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._asset != null;

        /// Wywoływane, gdy wybrano opcję z walką. Argument to id grupy wrogów.
        public static event Action<string> CombatRequested;

        [SerializeField] private GameObject panel;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text bodyText;
        [SerializeField] private RectTransform choicesRoot;
        [SerializeField] private Button choiceTemplate;
        [SerializeField] private float cameraSize = 3.4f;

        private const float CharsPerSecond = 70f;

        private static readonly Key[] DigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        private readonly List<Button> _choiceButtons = new List<Button>();

        private DialogueAsset _asset;
        private DialogueNode _node;
        private Coroutine _typing;
        private string _fullText;
        private bool _typingDone;
        private int _typingStartFrame;

        private void Awake()
        {
            Instance = this;
            choiceTemplate.gameObject.SetActive(false);
            panel.SetActive(false);
        }

        private void Update()
        {
            if (_asset == null || DiceRollOverlay.IsOpen) return;

            if (UiInput.TakeEscape())
            {
                Close();
                return;
            }

            bool skip = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                        (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);
            if (!_typingDone && skip && Time.frameCount > _typingStartFrame)
            {
                FinishTyping();
                return;
            }

            Keyboard kb = Keyboard.current;
            if (_typingDone && kb != null)
            {
                for (int i = 0; i < DigitKeys.Length && i < _choiceButtons.Count; i++)
                {
                    Button button = _choiceButtons[i];
                    if (kb[DigitKeys[i]].wasPressedThisFrame && button != null && button.interactable)
                    {
                        button.onClick.Invoke();
                        return;
                    }
                }
            }
        }

        public void Open(DialogueAsset asset, Color accent, Transform speaker)
        {
            if (asset == null || asset.nodes.Count == 0) return;

            _asset = asset;
            speakerText.color = Color.Lerp(UiColors.Gold, accent, 0.15f);
            panel.SetActive(true);
            Sfx.Play(SfxId.Click);
            if (speaker != null && IsometricCamera.Instance != null) IsometricCamera.Instance.Focus(speaker, cameraSize);
            ShowNode(asset.startNodeId);
        }

        public void Close()
        {
            StopAllCoroutines();
            _typing = null;
            _asset = null;
            _node = null;
            ClearChoices();
            panel.SetActive(false);
            if (IsometricCamera.Instance != null) IsometricCamera.Instance.Release();
        }

        private void ShowNode(string nodeId)
        {
            DialogueNode node = _asset.FindNode(nodeId);
            if (node == null)
            {
                Close();
                return;
            }

            _node = node;
            WorldFlags.Set(node.setsFlag);
            speakerText.text = node.speaker;
            ClearChoices();

            if (_typing != null) StopCoroutine(_typing);
            _typing = StartCoroutine(TypeText(node.text));
        }

        private IEnumerator TypeText(string text)
        {
            _fullText = text;
            _typingDone = false;
            _typingStartFrame = Time.frameCount;
            bodyText.text = "";

            for (int i = 1; i <= text.Length; i++)
            {
                bodyText.text = text.Substring(0, i);
                yield return new WaitForSeconds(1f / CharsPerSecond);
            }

            FinishTyping();
        }

        private void FinishTyping()
        {
            if (_typingDone) return;
            if (_typing != null) StopCoroutine(_typing);
            _typing = null;
            _typingDone = true;
            bodyText.text = _fullText;
            BuildChoices();
        }

        private void BuildChoices()
        {
            ClearChoices();
            int number = 1;

            foreach (DialogueChoice choice in _node.choices)
            {
                if (!IsVisible(choice)) continue;
                DialogueChoice captured = choice;
                bool available = RequirementsMet(choice);
                AddChoiceButton($"{number}.  {Label(choice, available)}", available, () => Choose(captured));
                number++;
            }

            if (_choiceButtons.Count == 0) AddChoiceButton("1.  Zakończ rozmowę", true, Close);
        }

        private void Choose(DialogueChoice choice)
        {
            Sfx.Play(SfxId.Click, 0.5f);

            if (!string.IsNullOrEmpty(choice.skill))
            {
                StartSkillCheck(choice);
                return;
            }

            ApplyEffects(choice);

            if (!string.IsNullOrEmpty(choice.startsCombat))
            {
                StartCombat(choice.startsCombat);
                return;
            }
            if (!string.IsNullOrEmpty(choice.opensShop))
            {
                OpenShop(choice.opensShop);
                return;
            }

            Continue(choice.nextNodeId);
        }

        private void OpenShop(string merchantId)
        {
            Close();
            Merchant merchant = Merchant.Find(merchantId);
            if (merchant != null && ShopWindow.Instance != null) ShopWindow.Instance.Open(merchant);
        }

        private void Continue(string nextNodeId)
        {
            if (string.IsNullOrEmpty(nextNodeId)) Close();
            else ShowNode(nextNodeId);
        }

        private void StartCombat(string group)
        {
            Close();
            CombatRequested?.Invoke(group);
        }

        /// Test k20 + umiejętność lidera kontra trudność w oknie rzutu. Efekty wyboru działają tylko przy sukcesie.
        private void StartSkillCheck(DialogueChoice choice)
        {
            ClearChoices();
            PartyMember leader = Party.Leader;
            int bonus = leader != null && leader.Stats != null ? leader.Stats.SkillValue(choice.skill) : 0;
            string who = leader != null && leader.Stats != null ? leader.Stats.Name : "Drużyna";
            DiceRollOverlay.Request($"{who}: test {choice.skill}", choice.skill, bonus, choice.difficulty, success => OnSkillResult(choice, success));
        }

        private void OnSkillResult(DialogueChoice choice, bool success)
        {
            if (_asset == null) return;

            string verdict = success ? "<color=#8fe08f>sukces</color>" : "<color=#ff8070>porażka</color>";
            GameLog.Add($"Test {choice.skill} (trudność {choice.difficulty}): {verdict}");

            if (success)
            {
                ApplyEffects(choice);
                Party.GiveXp(10, false);
                if (!string.IsNullOrEmpty(choice.startsCombat))
                {
                    StartCombat(choice.startsCombat);
                    return;
                }
                Continue(choice.nextNodeId);
                return;
            }

            Continue(choice.failNodeId);
        }

        private static void ApplyEffects(DialogueChoice choice)
        {
            if (choice.takesItems && !string.IsNullOrEmpty(choice.requiresItem))
            {
                Party.RemoveItem(choice.requiresItem, choice.requiresCount);
            }
            if (choice.takesGold && choice.requiresGold > 0) Party.SpendGold(choice.requiresGold);

            if (!string.IsNullOrEmpty(choice.startsQuest)) QuestLog.Start(choice.startsQuest);
            if (!string.IsNullOrEmpty(choice.completesQuest) && QuestLog.Complete(choice.completesQuest))
            {
                Quest quest = QuestLog.Get(choice.completesQuest);
                if (quest != null && quest.XpReward > 0) Party.GiveXp(quest.XpReward, false);
            }

            if (!string.IsNullOrEmpty(choice.givesItem)) Party.GiveItem(ItemDb.Get(choice.givesItem), Mathf.Max(1, choice.givesCount));
            if (choice.givesGold > 0) Party.GiveGold(choice.givesGold);
            if (choice.givesXp > 0) Party.GiveXp(choice.givesXp, false);

            if (!string.IsNullOrEmpty(choice.dismissGroup))
            {
                EncounterGroup group = EncounterGroup.Find(choice.dismissGroup);
                if (group != null) group.Dismiss();
            }
        }

        private static bool IsVisible(DialogueChoice choice)
        {
            if (!string.IsNullOrEmpty(choice.requiresFlag) && !WorldFlags.Has(choice.requiresFlag)) return false;
            if (!string.IsNullOrEmpty(choice.forbidsFlag) && WorldFlags.Has(choice.forbidsFlag)) return false;
            return true;
        }

        private static bool RequirementsMet(DialogueChoice choice)
        {
            if (choice.requiresGold > 0 && Party.Gold < choice.requiresGold) return false;
            if (!string.IsNullOrEmpty(choice.requiresItem) && Party.CountItem(choice.requiresItem) < Mathf.Max(1, choice.requiresCount)) return false;
            return true;
        }

        /// Etykieta jak w BG3: [UMIEJĘTNOŚĆ] na początku, wymagania na końcu.
        private static string Label(DialogueChoice choice, bool available)
        {
            string text = choice.text;
            if (!string.IsNullOrEmpty(choice.startsCombat)) text = "<color=#ff9080>[WALKA]</color> " + text;
            if (!string.IsNullOrEmpty(choice.opensShop)) text = "<color=#f2cc73>[HANDEL]</color> " + text;
            if (!string.IsNullOrEmpty(choice.skill)) text = $"<color=#9fd0ff>[{choice.skill.ToUpperInvariant()}]</color> " + text;
            if (choice.requiresGold > 0) text += $"  <color=#f2cc73>[{choice.requiresGold} zł]</color>";
            if (!string.IsNullOrEmpty(choice.requiresItem))
            {
                ItemDef def = ItemDb.Get(choice.requiresItem);
                string name = def != null ? def.Name : choice.requiresItem;
                int have = Party.CountItem(choice.requiresItem);
                text += $"  <color=#f2cc73>[{name} {Mathf.Min(have, choice.requiresCount)}/{choice.requiresCount}]</color>";
            }
            return available ? text : $"<color=#7a7468>{text}</color>";
        }

        private void ClearChoices()
        {
            foreach (Button button in _choiceButtons)
            {
                if (button != null) Destroy(button.gameObject);
            }
            _choiceButtons.Clear();
        }

        private void AddChoiceButton(string label, bool interactable, Action onClick)
        {
            Button button = Instantiate(choiceTemplate, choicesRoot);
            button.gameObject.SetActive(true);
            Text text = button.GetComponentInChildren<Text>();
            text.supportRichText = true;
            text.text = label;
            button.interactable = interactable;
            button.onClick.AddListener(() => onClick());
            _choiceButtons.Add(button);
        }
    }
}
