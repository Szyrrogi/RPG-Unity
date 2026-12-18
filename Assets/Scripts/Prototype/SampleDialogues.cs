using System.Collections.Generic;
using UnityEngine;
using RPG.Dialogue;

namespace RPG.Prototype
{
    /// Dialogi prototypu. Budowniczy sceny zapisuje je jako assety w Assets/Dialogues.
    public static partial class SampleDialogues
    {
        public static DialogueAsset CreateElara()
        {
            const string speaker = "Elara, zielarka";
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = "Elara";
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker,
                    "Witaj, wędrowcze. Rzadko kto zapuszcza się tak głęboko w las. Czego szukasz?",
                    null,
                    new DialogueChoice { text = "Co dzieje się w lesie?", nextNodeId = "lore" },
                    new DialogueChoice { text = "Szukasz pomocy?", nextNodeId = "quest", forbidsFlag = "zlecenie_przyjete" },
                    new DialogueChoice
                    {
                        text = "Mam twoje kwiaty księżycowca.", nextNodeId = "done",
                        requiresFlag = "zlecenie_przyjete", forbidsFlag = "zlecenie_ukonczone",
                        requiresItem = "ksiezycowiec", requiresCount = 3, takesItems = true,
                        givesGold = 50, givesItem = "amulet_ksiezyca", givesCount = 1, completesQuest = "ksiezycowiec"
                    },
                    new DialogueChoice { text = "Wciąż szukam kwiatów.", nextNodeId = "reminder", requiresFlag = "zlecenie_przyjete", forbidsFlag = "zlecenie_ukonczone" },
                    new DialogueChoice { text = "Nic, żegnaj.", nextNodeId = "" }),

                Node("lore", speaker,
                    "Od tygodni z północy dochodzi wycie. Wataha prowadzona przez ogromnego basiora zajęła polanę za starym posągiem. A na zachodnim trakcie banda Gorna łupi podróżnych.",
                    null,
                    new DialogueChoice { text = "Zajmę się wilkami.", nextNodeId = "wolves", startsQuest = "wilki" },
                    new DialogueChoice { text = "Opowiedz o Gornie.", nextNodeId = "gorn", startsQuest = "myto" },
                    new DialogueChoice { text = "Wróćmy do rozmowy.", nextNodeId = "start" }),

                Node("wolves", speaker,
                    "Odważnie. Wilki rzucą się na każdego, kto podejdzie za blisko. Weź mikstury i nie walcz sam.",
                    null,
                    new DialogueChoice { text = "Dzięki za radę.", nextNodeId = "start" }),

                Node("gorn", speaker,
                    "Gorn to stary zabijaka. Chciwy, ale tchórzliwy. Może da się go przestraszyć... albo kupić.",
                    null,
                    new DialogueChoice { text = "Zapamiętam.", nextNodeId = "start" }),

                Node("quest", speaker,
                    "Potrzebuję trzech kwiatów księżycowca do mikstury. Rosną tylko na polanie, gdzie teraz siedzą wilki. Zapłacę uczciwie.",
                    null,
                    new DialogueChoice { text = "Przyjmuję zlecenie.", nextNodeId = "accept", startsQuest = "ksiezycowiec" },
                    new DialogueChoice
                    {
                        text = "Za takie ryzyko chcę zaliczkę.", nextNodeId = "advance",
                        skill = "Perswazja", difficulty = 13, failNodeId = "advance_fail",
                        givesGold = 20, startsQuest = "ksiezycowiec"
                    },
                    new DialogueChoice { text = "Nie teraz.", nextNodeId = "" }),

                Node("accept", speaker,
                    "Dziękuję! Polana jest na północnym wschodzie, za starym posągiem. Uważaj na siebie.",
                    "zlecenie_przyjete",
                    new DialogueChoice { text = "Do zobaczenia.", nextNodeId = "" }),

                Node("advance", speaker,
                    "No dobrze, masz rację. Oto dwadzieścia złotych na start. Resztę dostaniesz za kwiaty.",
                    "zlecenie_przyjete",
                    new DialogueChoice { text = "Umowa stoi.", nextNodeId = "" }),

                Node("advance_fail", speaker,
                    "Zaliczka? Najpierw kwiaty, potem pieniądze. Takie są zasady w tym lesie.",
                    "zlecenie_przyjete",
                    new DialogueChoice { text = "Niech będzie.", nextNodeId = "", startsQuest = "ksiezycowiec" }),

                Node("reminder", speaker,
                    "Trzy kwiaty księżycowca. Polana na północnym wschodzie, za starym posągiem.",
                    null,
                    new DialogueChoice { text = "Już idę.", nextNodeId = "" }),

                Node("done", speaker,
                    "Są piękne! Dokładnie takie, jakich potrzebowałam. Oto zapłata i mój amulet księżyca. Wyostrzy twoje zmysły.",
                    "zlecenie_ukonczone",
                    new DialogueChoice { text = "Miło było pomóc.", nextNodeId = "" }),
            };
            return d;
        }

        public static DialogueAsset CreateGorn()
        {
            const string speaker = "Gorn, herszt bandy";
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = "Gorn";
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker,
                    "Stój! To mój trakt. Kto tędy idzie, ten płaci myto. Dwadzieścia złotych albo zostawicie tu coś więcej niż sakiewkę.",
                    null,
                    new DialogueChoice
                    {
                        text = "Masz, bierz i zejdź z drogi.", nextNodeId = "paid",
                        requiresGold = 20, takesGold = true, dismissGroup = "bandyci", givesXp = 20
                    },
                    new DialogueChoice
                    {
                        text = "Odejdź, póki masz jeszcze obie ręce.", nextNodeId = "fled",
                        skill = "Zastraszanie", difficulty = 12, failNodeId = "angry",
                        dismissGroup = "bandyci", givesXp = 60
                    },
                    new DialogueChoice { text = "Nie dostaniesz ani grosza.", nextNodeId = "", startsCombat = "bandyci" },
                    new DialogueChoice { text = "Muszę się zastanowić.", nextNodeId = "" }),

                Node("paid", speaker,
                    "Mądry wybór. Chłopaki, przepuścić ich!",
                    null,
                    new DialogueChoice { text = "Odejdź.", nextNodeId = "" }),

                Node("fled", speaker,
                    "Dobra, dobra... Nie ma co się gorączkować. Odchodzimy!",
                    null,
                    new DialogueChoice { text = "Mądrze.", nextNodeId = "" }),

                Node("angry", speaker,
                    "Ha! Grozisz mi? Chłopaki, brać ich!",
                    null,
                    new DialogueChoice { text = "Do broni!", nextNodeId = "", startsCombat = "bandyci" }),
            };
            return d;
        }

        public static DialogueAsset CreateMerchant()
        {
            const string speaker = "Tobiasz, kupiec wędrowny";
            const string shop = "kupiec";
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = "Kupiec";
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker,
                    "Witajcie, witajcie! Tobiasz, kupiec wędrowny. Rozłożyłem kram na targu przy karczmie. Mikstury, oręż, błyskotki. W tym lesie wszystko się przyda, a ceny mam uczciwe... prawie zawsze.",
                    null,
                    new DialogueChoice { text = "Pokaż mi swoje towary.", opensShop = shop },
                    new DialogueChoice { text = "Co słychać na trakcie?", nextNodeId = "news" },
                    new DialogueChoice { text = "Skupujesz coś?", nextNodeId = "buying" },
                    new DialogueChoice { text = "Do zobaczenia.", nextNodeId = "" }),

                Node("news", speaker,
                    "Na zachodzie banda Gorna pobiera myto od każdego, kto przejeżdża. Płacę, bo taniej niż pogrzeb. A z północy, od polany, dochodzi wycie. Tam bym nie chodził bez miecza.",
                    null,
                    new DialogueChoice { text = "Pokaż mi swoje towary.", opensShop = shop },
                    new DialogueChoice { text = "Wróćmy do rozmowy.", nextNodeId = "start" }),

                Node("buying", speaker,
                    "Wszystko, co ma wartość: skóry, kamienie, broń, pancerze. Płacę połowę ceny. Kto zna się na handlu, wytarguje więcej, a i u mnie kupi taniej.",
                    null,
                    new DialogueChoice { text = "Pokaż mi swoje towary.", opensShop = shop },
                    new DialogueChoice { text = "Wróćmy do rozmowy.", nextNodeId = "start" })
            };
            return d;
        }

        /// Bartosz, karczmarz: plotki, piwo i zlecenie na niedźwiedzia (nagroda po powrocie).
        public static DialogueAsset CreateInnkeeper()
        {
            const string speaker = "Bartosz, karczmarz";
            const string accepted = "niedzwiedz_zlecenie";
            const string killed = "niedzwiedz_ubity";
            const string paid = "niedzwiedz_nagroda";
            const string bonus = "niedzwiedz_premia";
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = "Karczmarz";
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker,
                    "Witajcie w karczmie Pod Złotym Kuflem! Ciepły kąt, zimne piwo i najlepszy gulasz po tej stronie lasu. Czym mogę służyć?",
                    null,
                    new DialogueChoice { text = "Poproszę kufel piwa. (2 zł)", nextNodeId = "beer", requiresGold = 2, takesGold = true, givesItem = "piwo" },
                    new DialogueChoice { text = "Co słychać w okolicy?", nextNodeId = "rumors" },
                    new DialogueChoice { text = "Wyglądasz na zmartwionego. Coś się stało?", nextNodeId = "bear", forbidsFlag = accepted },
                    new DialogueChoice { text = "Niedźwiedź nie żyje.", nextNodeId = "reward", requiresFlag = killed, forbidsFlag = paid },
                    new DialogueChoice { text = "Wciąż poluję na niedźwiedzia.", nextNodeId = "reminder", requiresFlag = accepted, forbidsFlag = killed },
                    new DialogueChoice { text = "Nic, dzięki. Bywaj.", nextNodeId = "" }),

                Node("beer", speaker,
                    "Proszę bardzo, prosto z beczki! Na zdrowie. Kto pije, ten się nie boi... przynajmniej do rana.",
                    null,
                    new DialogueChoice { text = "Na zdrowie.", nextNodeId = "start" }),

                Node("rumors", speaker,
                    "Na targu za progiem znajdziecie Bogumiła kowala, alchemiczkę Wiesławę i Tobiasza, co handluje wszystkim. Na zachodnim trakcie siedzi banda Gorna, a na północnej polanie wyją wilki. Ale najgorszy jest niedźwiedź.",
                    null,
                    new DialogueChoice { text = "Opowiedz o niedźwiedziu.", nextNodeId = "bear", forbidsFlag = accepted },
                    new DialogueChoice { text = "Wróćmy do rozmowy.", nextNodeId = "start" }),

                Node("bear", speaker,
                    "Od miesiąca w lesie na północ od targu grasuje niedźwiedź. Wielki jak wóz z sianem. Rozszarpał dwie krowy, a tydzień temu dopadł drwala Jaśka. Ludzie boją się chodzić po drewno. Ma legowisko w jaskini, ścieżka prowadzi tam prosto od targu. Zapłacę sto złotych temu, kto go ubije.",
                    null,
                    new DialogueChoice { text = "Zajmę się tym niedźwiedziem.", nextNodeId = "accept", startsQuest = "niedzwiedz" },
                    new DialogueChoice
                    {
                        text = "Sto złotych za taką bestię? To mało.", nextNodeId = "haggle",
                        skill = "Perswazja", difficulty = 14, failNodeId = "haggle_fail", startsQuest = "niedzwiedz"
                    },
                    new DialogueChoice { text = "Muszę to przemyśleć.", nextNodeId = "start" }),

                Node("accept", speaker,
                    "Niech was bogowie prowadzą! Idźcie ścieżką od targu na północ, aż do jaskini w skałach. I nie dajcie mu się objąć. Ten uścisk łamie żebra.",
                    accepted,
                    new DialogueChoice { text = "Wrócę z dobrymi wieściami.", nextNodeId = "" }),

                Node("haggle", speaker,
                    "Ech... niech wam będzie. Sto pięćdziesiąt i kolacja na koszt karczmy. Ale bestia ma zginąć!",
                    accepted,
                    new DialogueChoice { text = "Umowa stoi.", nextNodeId = "bonus" }),

                Node("bonus", speaker,
                    "Ścieżka od targu na północ prowadzi prosto do jaskini. Powodzenia.",
                    bonus,
                    new DialogueChoice { text = "Do zobaczenia.", nextNodeId = "" }),

                Node("haggle_fail", speaker,
                    "Sto złotych to cały mój utarg z dwóch tygodni. Więcej nie mam, choćbyście mnie na rożnie piekli.",
                    accepted,
                    new DialogueChoice { text = "Niech będzie sto.", nextNodeId = "", startsQuest = "niedzwiedz" }),

                Node("reminder", speaker,
                    "Jaskinia jest w lesie, ścieżką od targu na północ. Uważajcie na siebie. Jasiek też myślał, że da radę.",
                    null,
                    new DialogueChoice { text = "Już idę.", nextNodeId = "" }),

                Node("reward", speaker,
                    "Naprawdę?! Niedźwiedź nie żyje? Ha! Ludzie znowu pójdą do lasu bez strachu. Zasłużyliście na każdy grosz!",
                    null,
                    new DialogueChoice { text = "Odbieram umówione sto pięćdziesiąt złotych.", nextNodeId = "thanks", requiresFlag = bonus, givesGold = 150, completesQuest = "niedzwiedz" },
                    new DialogueChoice { text = "Odbieram nagrodę.", nextNodeId = "thanks", forbidsFlag = bonus, givesGold = 100, completesQuest = "niedzwiedz" }),

                Node("thanks", speaker,
                    "Proszę, wasze złoto. A piwo macie u mnie zawsze w dobrej cenie. Gdyby ktoś pytał, to opowiem o was każdemu podróżnemu!",
                    paid,
                    new DialogueChoice { text = "Dziękujemy, Bartoszu.", nextNodeId = "" })
            };
            return d;
        }

        /// Prosty sprzedawca z targu: powitanie, plotka i handel.
        public static DialogueAsset CreateShopkeeper(string assetName, string speaker, string shopId, string greeting, string rumor)
        {
            var d = ScriptableObject.CreateInstance<DialogueAsset>();
            d.name = assetName;
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>
            {
                Node("start", speaker, greeting, null,
                    new DialogueChoice { text = "Pokaż, co masz na sprzedaż.", opensShop = shopId },
                    new DialogueChoice { text = "Co słychać na targu?", nextNodeId = "rumor" },
                    new DialogueChoice { text = "Do zobaczenia.", nextNodeId = "" }),

                Node("rumor", speaker, rumor, null,
                    new DialogueChoice { text = "Pokaż, co masz na sprzedaż.", opensShop = shopId },
                    new DialogueChoice { text = "Wróćmy do rozmowy.", nextNodeId = "start" })
            };
            return d;
        }

        public static DialogueAsset CreateSmith()
        {
            return CreateShopkeeper("Kowal", "Bogumił, kowal", "kowal",
                "Hej! Bogumił, kowal. Miecze, topory, kolczugi, wszystko z mojej kuźni. Dobra stal to dłuższe życie, a w tych lasach życie trzeba sobie cenić.",
                "Ostatnio wszyscy pytają o włócznie i topory. Przez niedźwiedzia. Karczmarz Bartosz szuka śmiałków, co go ubiją. Jak idziecie, weźcie porządną tarczę.");
        }

        public static DialogueAsset CreateAlchemist()
        {
            return CreateShopkeeper("Alchemiczka", "Wiesława, alchemiczka", "alchemiczka",
                "Witajcie, kochaneczki. Wiesława, alchemiczka. Mikstury lecznicze, wywary na manę i kilka błyskotek z mocą. Wszystko sprawdzone na sobie... prawie wszystko.",
                "Niedźwiedzia lepiej nie lekceważyć. Weźcie kilka mikstur leczenia, a jak przyniesiecie jego skórę, Tobiasz zapłaci za nią całkiem nieźle.");
        }

        private static DialogueNode Node(string id, string speaker, string text, string setsFlag, params DialogueChoice[] choices)
        {
            return new DialogueNode
            {
                id = id,
                speaker = speaker,
                text = text,
                setsFlag = setsFlag,
                choices = new List<DialogueChoice>(choices)
            };
        }
    }
}
