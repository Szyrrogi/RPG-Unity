using UnityEngine;
using RPG.Rules;

namespace RPG.Prototype
{
    /// Postać na siatce (drużyna albo wróg). Statystyki bierze z Roster po `statsId` (albo po nazwie obiektu).
    /// Korzeń stoi dokładnie w środku pola; sprite (ciało) może być dzieckiem przesuniętym tak, by stopy były na środku.
    public class Unit : GridWalker
    {
        public const string BodyName = "Cialo";

        [SerializeField] private string statsId;
        [SerializeField] private bool hostile;

        public UnitStats Stats { get; private set; }
        public bool IsEnemy { get; private set; }
        public UnitVisuals Visuals { get; private set; }

        /// Pasek inicjatywy (0-100) i akcje w bieżącej turze.
        public int Progress;
        public int ActionsLeft;
        public int AttacksThisTurn;

        // Efekty w walce (liczone w turach tej postaci; schodzą na końcu jej tury)
        public int RageTurns;
        public int ShieldTurns;
        public int BlessTurns;
        public int SlowTurns;
        public int RootTurns;
        /// Regeneracja: leczenie na początku tury postaci.
        public int RegenTurns;
        public int RegenAmount;
        /// Łowca, który oznaczył tę postać jako zwierzynę.
        public Unit MarkedBy;
        /// Skupienie maga: następne zaklęcie za pół ceny.
        public bool FocusReady;
        /// Riposta użyta od początku ostatniej tury tej postaci.
        public bool RiposteUsed;
        /// Czy postać już atakowała w tej walce (Cios w plecy z ukrycia).
        public bool HasAttacked;

        public void ResetCombatEffects()
        {
            RageTurns = ShieldTurns = BlessTurns = SlowTurns = RootTurns = RegenTurns = RegenAmount = 0;
            MarkedBy = null;
            FocusReady = RiposteUsed = HasAttacked = false;
        }

        /// Zmiana pancerza od efektów (Tarcza arkany +3, Szał −2).
        public int ArmorFromEffects => (ShieldTurns > 0 ? 3 : 0) - (RageTurns > 0 ? 2 : 0);

        /// Zasięg ruchu w walce po spowolnieniu i unieruchomieniu.
        public int CombatMoveRange => RootTurns > 0 ? 0 : SlowTurns > 0 ? Stats.MoveRange / 2 : Stats.MoveRange;

        /// Efekty schodzą o 1 na końcu tury postaci.
        public void TickEffects()
        {
            if (RageTurns > 0) RageTurns--;
            if (ShieldTurns > 0) ShieldTurns--;
            if (BlessTurns > 0) BlessTurns--;
            if (SlowTurns > 0) SlowTurns--;
            if (RootTurns > 0) RootTurns--;
        }

        private PawnAnimator _anim;
        private SpriteRenderer _body;

        public EncounterGroup Group => GetComponentInParent<EncounterGroup>();

        /// Sprite ciała postaci (dziecko "Cialo" albo sprite na korzeniu).
        public SpriteRenderer Body
        {
            get
            {
                if (_body == null) _body = FindBody(transform);
                return _body;
            }
        }

        public static SpriteRenderer FindBody(Transform root)
        {
            Transform child = root.Find(BodyName);
            if (child != null)
            {
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null) return sr;
            }
            return root.GetComponent<SpriteRenderer>();
        }

        private void Awake()
        {
            _anim = GetComponentInChildren<PawnAnimator>();
        }

        /// Statystyki przeniesione z poprzedniej sceny (drużyna z kreatora); null = z Roster.
        protected virtual UnitStats CarriedStats => null;

        protected override void Start()
        {
            base.Start();

            if (Stats == null && CarriedStats != null)
            {
                Setup(CarriedStats, hostile);
            }

            if (Stats == null)
            {
                bool fromId = !string.IsNullOrEmpty(statsId);
                UnitStats stats = Roster.Create(fromId ? statsId : name);
                if (fromId) stats.Name = name;
                Setup(stats, hostile);
            }

            if (GetComponent<Collider2D>() == null)
            {
                // Klatka elfa ma 0.5 jednostki wysokości i stoi stopami na korzeniu
                var box = gameObject.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.4f, 0.48f);
                box.offset = new Vector2(0f, 0.24f);
            }

            Visuals = GetComponent<UnitVisuals>();
            if (Visuals == null) Visuals = gameObject.AddComponent<UnitVisuals>();
            if (GetComponent<UnitRing>() == null) gameObject.AddComponent<UnitRing>();
            if (GetComponent<HoverOutline>() == null) gameObject.AddComponent<HoverOutline>();
            UnitHealthBar.Attach(this);
        }

        public void Setup(UnitStats stats, bool isEnemy)
        {
            Stats = stats;
            IsEnemy = isEnemy;
        }

        public void PlayTrigger(string trigger)
        {
            if (_anim != null) _anim.Trigger(trigger);
        }

        /// Po walce albo odpoczynku: postać wstaje z podanym HP.
        public void Revive(int hp)
        {
            Stats.Hp = Mathf.Clamp(hp, 1, Stats.MaxHp);
            if (Visuals != null) Visuals.Revive();
            if (_anim != null) _anim.Revive();
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;
        }

        public void Kill()
        {
            Stats.Hp = 0;
            PlayTrigger("Dead");
            if (Visuals != null) Visuals.Die();
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }

        /// Ciało postaci: korzeń (pozycja = środek pola) i dziecko "Cialo" ze sprite'em przesuniętym o `bodyOffsetY`
        /// (dla sprite'ów z pivotem na środku: połowa wysokości klatki, żeby stopy stały na środku pola).
        /// Malowana postać: rysunek przodu i tyłu, opcjonalne klatki animacji chodu (PawnAnimator), miękki cień pod stopami.
        public static GameObject CreatePaintedBody(string displayName, Sprite front, Sprite back, Sprite shadow, float shadowWidth,
            bool flipped = false, Sprite[] walkFront = null, Sprite[] walkBack = null)
        {
            var root = new GameObject(displayName);
            root.AddComponent<DepthSort>();

            // Ciało jako pierwsze dziecko: GetComponentInChildren<SpriteRenderer>() ma trafiać w postać, nie w cień
            var body = new GameObject(BodyName);
            body.transform.SetParent(root.transform, false);
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = front;
            sr.sortingOrder = 1;
            sr.flipX = flipped;
            PawnAnimator anim = body.AddComponent<PawnAnimator>();
            SetField(anim, "front", front);
            SetField(anim, "back", back != null ? back : front);
            if (walkFront != null && walkFront.Length > 0) SetField(anim, "walkFront", walkFront);
            if (walkBack != null && walkBack.Length > 0) SetField(anim, "walkBack", walkBack);

            if (shadow != null)
            {
                var shadowGo = new GameObject("Cien");
                shadowGo.transform.SetParent(root.transform, false);
                shadowGo.transform.localScale = new Vector3(shadowWidth, shadowWidth, 1f);
                var ssr = shadowGo.AddComponent<SpriteRenderer>();
                ssr.sprite = shadow;
                ssr.color = new Color(0f, 0f, 0f, 0.55f);
                ssr.sortingOrder = 0;
            }
            return root;
        }

        /// Pola serializowane ustawiane w edytorze (bez zależności od UnityEditor w kodzie gry).
        private static void SetField(PawnAnimator anim, string field, object value)
        {
            System.Reflection.FieldInfo info = typeof(PawnAnimator).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            info?.SetValue(anim, value);
        }

        public static GameObject CreateBody(string displayName, Color tint, Color clothing, RuntimeAnimatorController controller, float bodyOffsetY)
        {
            var root = new GameObject(displayName);
            root.AddComponent<DepthSort>();

            var body = new GameObject(BodyName);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, controller != null ? bodyOffsetY : 0f, 0f);

            var sr = body.AddComponent<SpriteRenderer>();
            sr.color = tint;

            if (controller != null)
            {
                Animator anim = body.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
                body.AddComponent<PawnAnimator>();
            }
            else
            {
                sr.sprite = ProceduralSprites.Character(clothing);
            }
            return root;
        }
    }
}
