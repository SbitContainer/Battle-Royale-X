using UnityEngine;

namespace BattleRoyaleX
{
    public enum Element { None, Fire, Frost, Lightning, Nature }

    // Only instance state lives here. Skill definitions remain shared between all actors.
    public sealed class ElementSet : MonoBehaviour
    {
        readonly Element[] slots = new Element[4];
        CharacterRuntime actor;
        public Element Weapon => slots[0];
        public Element Armor { get; private set; }
        public Element Rune(AbilitySlot slot) => slots[(int)slot];
        public bool Ranged => actor.Definition.characterClass == CharacterClass.Mage ||
            actor.Definition.characterClass == CharacterClass.Archer;
        public AbilitySlot DefenseSlot => Ranged ? AbilitySlot.Skill2 : AbilitySlot.Skill1;
        public AbilitySlot AttackSlot => Ranged ? AbilitySlot.Skill1 : AbilitySlot.Skill2;
        public bool FullAttack => Weapon != Element.None && Rune(AttackSlot)==Weapon && Rune(AbilitySlot.Ultimate)==Weapon;
        public bool FullDefense => Armor != Element.None && Rune(DefenseSlot)==Armor;
        void Awake() => actor = GetComponent<CharacterRuntime>();
        public void ResetSet()
        {
            System.Array.Clear(slots,0,slots.Length);
            Armor = Element.None;
        }

        public void SetRune(AbilitySlot slot, Element element) => slots[(int)slot] = element;

        public bool Equip(ItemDefinition item)
        {
            if (!item || item.element==Element.None) return false;
            if (item.kind==ItemKind.Weapon) slots[0]=item.element;
            else if (item.kind==ItemKind.Armor) Armor=item.element;
            else return false;
            return true;
        }

        public float Bonus(Element element)
        {
            if (Weapon == Element.None || element == Element.None) return 0;
            if (element != Weapon) return .05f;
            return .20f + (Rune(AttackSlot)==Weapon ? .30f : 0) + (Rune(AbilitySlot.Ultimate)==Weapon ? .30f : 0);
        }

        public float Resistance(Element incoming)
        {
            if (Armor == Element.None || incoming==Element.None) return 0;
            return incoming != Armor ? .08f : FullDefense ? .65f : .35f;
        }

        public static Color Tint(Element e) => e switch
        {
            Element.Fire => new Color(1,.22f,.045f),
            Element.Frost => new Color(.12f,.78f,1),
            Element.Lightning => new Color(.77f,.34f,1),
            Element.Nature => new Color(.22f,1,.42f),
            _ => Color.white
        };
        public static string Label(Element e) => e switch
        {
            Element.Fire => "Fogo", Element.Frost => "Gelo", Element.Lightning => "Raio",
            Element.Nature => "Natureza", _ => "—"
        };
        public string Summary => "Arma " + Label(Weapon) + " +" + Mathf.RoundToInt(Bonus(Weapon)*100) +
            "%   |   Armadura " + Label(Armor) + " " + Mathf.RoundToInt(Resistance(Armor)*100) + "%";
    }
}
