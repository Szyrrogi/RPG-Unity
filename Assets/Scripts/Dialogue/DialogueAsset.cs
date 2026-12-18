using System.Collections.Generic;
using UnityEngine;

namespace RPG.Dialogue
{
    /// Rozmowa: lista węzłów. Każdy węzeł ma tekst i wybory prowadzące do innych węzłów.
    [CreateAssetMenu(menuName = "RPG/Dialogue", fileName = "NowyDialog")]
    public class DialogueAsset : ScriptableObject
    {
        public string startNodeId = "start";
        public List<DialogueNode> nodes = new List<DialogueNode>();

        public DialogueNode FindNode(string id)
        {
            foreach (DialogueNode node in nodes)
            {
                if (node.id == id) return node;
            }
            return null;
        }
    }

    [System.Serializable]
    public class DialogueNode
    {
        public string id;
        public string speaker;
        [TextArea(2, 6)] public string text;
        /// Flaga ustawiana, gdy węzeł się pojawi.
        public string setsFlag;
        public List<DialogueChoice> choices = new List<DialogueChoice>();
    }

    /// Wybór w dialogu. Warunki decydują, czy jest widoczny/dostępny; efekty działają po wybraniu
    /// (przy teście umiejętności tylko po sukcesie).
    [System.Serializable]
    public class DialogueChoice
    {
        public string text;
        /// Id następnego węzła. Puste = koniec rozmowy.
        public string nextNodeId;

        [Header("Widoczność (flagi)")]
        public string requiresFlag;
        public string forbidsFlag;

        [Header("Wymagania (wybór nieaktywny, gdy niespełnione)")]
        public string requiresItem;
        public int requiresCount = 1;
        public int requiresGold;

        [Header("Test umiejętności: k20 + umiejętność kontra trudność")]
        public string skill;
        public int difficulty = 15;
        public string failNodeId;

        [Header("Efekty")]
        public bool takesItems;
        public bool takesGold;
        public string givesItem;
        public int givesCount = 1;
        public int givesGold;
        public int givesXp;
        public string startsQuest;
        public string completesQuest;
        /// Grupa wrogów, która odchodzi bez walki (np. po zapłacie).
        public string dismissGroup;
        /// Grupa wrogów, z którą zaczyna się walka.
        public string startsCombat;
        /// Id kupca (Merchant), którego okno handlu się otwiera (rozmowa się kończy).
        public string opensShop;
    }
}
