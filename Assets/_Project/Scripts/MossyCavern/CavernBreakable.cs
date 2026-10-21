using UnityEngine;

namespace MossyCavern
{
    [RequireComponent(typeof(CavernHealth))]
    public class CavernBreakable : MonoBehaviour, ICavernResettable
    {
        private CavernHealth health;
        private void Awake()
        {
            health = GetComponent<CavernHealth>();
            health.Died += Break;
        }

        private void Break(CavernHealth _) => gameObject.SetActive(false);
        public void ResetState() { gameObject.SetActive(true); health.Restore(); }
    }
}
