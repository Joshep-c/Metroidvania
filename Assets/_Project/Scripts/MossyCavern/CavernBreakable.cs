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

        private void Start()
        {
            if (CavernWorldState.Instance != null && CavernWorldState.Instance.IsObjectBroken(this))
                gameObject.SetActive(false);
        }

        private void Break(CavernHealth _)
        {
            CavernWorldState.Instance?.MarkObjectBroken(this);
            gameObject.SetActive(false);
        }

        public void ResetState()
        {
            gameObject.SetActive(true);
            health.Restore();
        }
    }
}
