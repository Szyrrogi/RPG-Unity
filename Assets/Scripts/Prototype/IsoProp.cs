using UnityEngine;

namespace RPG.Prototype
{
    /// Rekwizyt w scenie (drzewo, kamień). Jeśli blokuje ruch, jego komórka jest przeszkodą w IsoMap.
    public class IsoProp : MonoBehaviour
    {
        [SerializeField] private bool blocksMovement = true;

        public bool BlocksMovement => blocksMovement;
    }
}
