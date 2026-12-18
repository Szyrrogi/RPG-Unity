using System.Collections.Generic;
using UnityEngine;
using RPG.Dialogue;

namespace RPG.Prototype
{
    /// Dialogi wioski i karczmy Pod Złamanym Kłem (początek gry).
    public static partial class SampleDialogues
    {
        public static DialogueAsset CreateVillageInnkeeper()
        {
            const string speaker = "Halina, karczmarka";
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = "Karczmarka";
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker,
                    "No proszę, przemoknięci do suchej nitki! Wchodźcie bliżej ognia. W taką noc Pod Złamanym Kłem zawsze jest tłoczno. Czego wam trzeba?",
                    null,
                    new DialogueChoice { text = "Kufel grzanego piwa. (2 zł)", nextNodeId = "beer", requiresGold = 2, takesGold = true, givesItem = "piwo" },
                    new DialogueChoice { text = "Skąd tu tylu ludzi?", nextNodeId = "crowd" },
                    new DialogueChoice { text = "Co to za wioska?", nextNodeId = "village" },
                    new DialogueChoice { text = "Nic, dziękuję.", nextNodeId = "" }),

                Node("beer", speaker,
                    "Proszę, gorące, z miodem i goździkiem. Od razu lepiej, co? Deszcz przejdzie, piwo zostanie.",
                    null,
                    new DialogueChoice { text = "Dzięki.", nextNodeId = "start" }),

                Node("crowd", speaker,
                    "Burza zatrzymała karawanę z południa, a drwale nie poszli dziś do lasu. Mówią, że między drzewami coś łazi po nocy. Ja tam nic nie widziałam, ale stary Wit przy kominku chętnie wam opowie.",
                    null,
                    new DialogueChoice { text = "Porozmawiam z nim.", nextNodeId = "start" }),

                Node("village", speaker,
                    "Dębowa Wola. Kilka chałup, młyn nad rzeką i ta karczma. Dom sołtysa to ten duży, co się świeci po nocy. A ta ciemna chałupa przy drodze stoi pusta od zimy. Lepiej tam nie zaglądać.",
                    null,
                    new DialogueChoice { text = "Dlaczego?", nextNodeId = "dark_house" },
                    new DialogueChoice { text = "Rozumiem.", nextNodeId = "start" }),

                Node("dark_house", speaker,
                    "Mieszkał tam bartnik Jaromir. Pewnej nocy poszedł do lasu i już nie wrócił. Drzwi zostały otwarte na oścież. Więcej nie powiem, bo jeszcze coś wywołam.",
                    "slyszal_o_jaromirze",
                    new DialogueChoice { text = "Wróćmy do rozmowy.", nextNodeId = "start" })
            };
            return d;
        }

        public static DialogueAsset CreateOldWit()
        {
            const string speaker = "Stary Wit";
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = "StaryWit";
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker,
                    "Hm? Obcy... Przyszliście od strony lasu? Nocą? Albo macie dużo odwagi, albo mało rozumu.",
                    null,
                    new DialogueChoice { text = "Co jest nie tak z lasem?", nextNodeId = "forest" },
                    new DialogueChoice { text = "Słyszałem o bartniku Jaromirze.", nextNodeId = "jaromir", requiresFlag = "slyszal_o_jaromirze" },
                    new DialogueChoice { text = "Nie przeszkadzam.", nextNodeId = "" }),

                Node("forest", speaker,
                    "Od jesieni światła tańczą między drzewami. Zielone, zimne. Kto pójdzie za nimi, ten nie wraca. Psy wyją na nie co noc. Pamiętajcie: trzymajcie się ścieżki.",
                    null,
                    new DialogueChoice { text = "Będę pamiętał.", nextNodeId = "start" }),

                Node("jaromir", speaker,
                    "Jaromir... Mówił, że widział w lesie kamienny krąg, którego wcześniej tam nie było. Następnej nocy poszedł go szukać. Znaleźliśmy tylko jego latarnię. Wciąż się paliła.",
                    null,
                    new DialogueChoice { text = "To niepokojące.", nextNodeId = "start" })
            };
            return d;
        }

        public static DialogueAsset CreateNightWatchman()
        {
            const string speaker = "Dobiesław, strażnik";
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = "StraznikNocny";
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker,
                    "Stać! A, podróżni. Nie wyglądacie na zbójów. W taką ulewę nie ma co sterczeć na drodze. Karczma jest tuż za mną, drzwi od tej strony.",
                    null,
                    new DialogueChoice { text = "Spokojna noc?", nextNodeId = "quiet" },
                    new DialogueChoice { text = "Dzięki, idziemy.", nextNodeId = "" }),

                Node("quiet", speaker,
                    "Spokojna, jak deszcz pada. Gorzej, jak przestaje. Wtedy z lasu słychać rzeczy, których nie powinno być słychać. Idźcie się ogrzać.",
                    null,
                    new DialogueChoice { text = "Dobrze.", nextNodeId = "" })
            };
            return d;
        }
    }
}
