using UnityEngine;
using UnityEngine.UI;
using RPG.Gameplay;
using RPG.Rules;

namespace RPG.UI
{
    /// Cechy postaci w rzędach, pod każdą wszystkie jej umiejętności (także te na zero).
    /// Po awansie: plus przy cesze (są punkty cech i cecha nie przekroczy 1/3 puli), a po jej podniesieniu
    /// plusy przy umiejętnościach tej cechy (3 punkty do rozdania za każdy punkt cechy).
    public class TraitPanel : MonoBehaviour
    {
        [SerializeField] private Text pointsText;
        [SerializeField] private Text[] traitValues;
        [SerializeField] private Button[] traitPlus;
        [SerializeField] private Text[] traitSkillPoints;
        /// Umiejętności po kolei, cecha po cesze (kolejność jak w Traits.Skills).
        [SerializeField] private Text[] skillNames;
        [SerializeField] private Text[] skillValues;
        [SerializeField] private Button[] skillPlus;

        private static readonly Color Zero = new Color(0.55f, 0.52f, 0.47f, 1f);
        private static readonly Color Bonus = new Color(0.5f, 0.88f, 0.5f, 1f);

        private UnitStats _stats;
        private string[] _skills;

        private void Awake()
        {
            _skills = new string[Traits.SkillCount];
            int k = 0;
            for (int t = 0; t < Traits.Skills.Length; t++)
            {
                foreach (string skill in Traits.Skills[t])
                {
                    _skills[k] = skill;
                    k++;
                }
            }

            for (int i = 0; i < traitPlus.Length; i++)
            {
                int trait = i;
                traitPlus[i].onClick.AddListener(() => RaiseTrait(trait));
            }
            for (int i = 0; i < skillPlus.Length; i++)
            {
                int index = i;
                skillPlus[i].onClick.AddListener(() => RaiseSkill(index));
            }
        }

        public void Show(UnitStats s)
        {
            _stats = s;
            if (s == null) return;

            int max = Traits.MaxTraitAt(s.Level);
            if (s.TraitPoints > 0)
            {
                pointsText.text = $"<color=#f2cc73><b>Awans!</b> Punkty cech do rozdania: <b>{s.TraitPoints}</b></color>   <color=#a09a8c>(maks. {max} w jednej cesze)</color>";
            }
            else if (s.HasUnspentPoints)
            {
                pointsText.text = "<color=#f2cc73>Rozdaj punkty umiejętności przy podniesionej cesze (+).</color>";
            }
            else
            {
                pointsText.text = $"<color=#a09a8c>Pula cech {Traits.PoolAt(s.Level)}   •   maks. {max} w jednej cesze   •   3 pkt umiejętności za punkt cechy, umiejętność maks. 1/3 z nich</color>";
            }

            for (int t = 0; t < traitValues.Length && t < Traits.Count; t++)
            {
                traitValues[t].text = s.GetTrait(t).ToString();
                SetActive(traitPlus[t].gameObject, s.CanRaiseTrait(t));
                traitSkillPoints[t].text = s.SkillPoints[t] > 0 ? $"<color=#f2cc73>+{s.SkillPoints[t]} pkt</color>" : "";
            }

            for (int k = 0; k < skillValues.Length && k < _skills.Length; k++)
            {
                string skill = _skills[k];
                int value = s.SkillValue(skill);
                int bonus = value - s.BaseSkill(skill);
                skillValues[k].text = $"{value}<size=11><color=#7d776b>/{s.MaxSkill(skill)}</color></size>";
                skillValues[k].color = bonus > 0 ? Bonus : value == 0 ? Zero : UiColors.Text;
                skillNames[k].color = value == 0 ? Zero : UiColors.Text;
                SetActive(skillPlus[k].gameObject, s.CanRaiseSkill(skill));
            }
        }

        private void RaiseTrait(int trait)
        {
            if (_stats == null || !_stats.RaiseTrait(trait)) return;
            Sfx.Play(SfxId.LevelUp, 0.5f);
            GameLog.Add($"{_stats.Name}: {Traits.Names[trait]} {_stats.GetTrait(trait)} (+{Traits.SkillPointsPerTrait} pkt umiejętności)");
            Party.NotifyChanged();
        }

        private void RaiseSkill(int index)
        {
            if (_stats == null || index >= _skills.Length) return;
            string skill = _skills[index];
            if (!_stats.RaiseSkill(skill)) return;
            Sfx.Play(SfxId.Click, 0.5f);
            GameLog.Add($"{_stats.Name}: {skill} {_stats.BaseSkill(skill)}");
            Party.NotifyChanged();
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go.activeSelf != active) go.SetActive(active);
        }
    }
}
