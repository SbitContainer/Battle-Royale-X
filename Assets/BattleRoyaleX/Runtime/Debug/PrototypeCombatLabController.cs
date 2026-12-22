namespace BattleRoyaleX
{
    // Serialized-scene compatibility for the BRX-LAB-001 controller name.
    public sealed class PrototypeCombatLabController : PrototypeLabController
    {
        public static bool ReturnToDuel;

        void Start()
        {
            if (ReturnToDuel) ReturnToDuel = false;
            else if (UnityEngine.Application.isMobilePlatform) StartCoroutine(OpenRoyale());
        }

        System.Collections.IEnumerator OpenRoyale()
        {
            yield return null; // Let the serialized actors, map and touch controls finish Start.
            if (!Royale) StartRoyale(1);
        }

        void Awake()
        {
            if (!GetComponent<ArcaneArena>()) gameObject.AddComponent<ArcaneArena>();
        }
    }
}
