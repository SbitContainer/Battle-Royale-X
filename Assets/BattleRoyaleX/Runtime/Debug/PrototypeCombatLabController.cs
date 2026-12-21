namespace BattleRoyaleX
{
    // Serialized-scene compatibility for the BRX-LAB-001 controller name.
    public sealed class PrototypeCombatLabController : PrototypeLabController
    {
        void Awake()
        {
            if (!GetComponent<ArcaneArena>()) gameObject.AddComponent<ArcaneArena>();
        }
    }
}
