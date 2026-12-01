using UnityEngine;

namespace MossyCavern
{
    public class CavernInteractable : MonoBehaviour, ICavernResettable
    {
        public GameObject barrier;
        public SpriteRenderer rune;
        public float interactionRadius = 1.8f;
        public bool Activated { get; protected set; }
        public virtual string Prompt => Activated ? "SELLO ABIERTO" : "E / Y  >  ACTIVAR SELLO";

        public virtual bool Interact(Vector2 position)
        {
            if (Activated || Vector2.Distance(position, transform.position) > interactionRadius) return false;
            Activated = true;
            if (barrier != null) barrier.SetActive(false);
            if (rune != null) rune.color = new Color(0.35f, 1f, 0.75f);
            return true;
        }

        public virtual void ResetState()
        {
            Activated = false;
            if (barrier != null) barrier.SetActive(true);
            if (rune != null) rune.color = new Color(1f, 0.65f, 0.2f);
        }
    }
}
