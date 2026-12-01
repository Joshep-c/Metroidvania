using UnityEngine;

namespace MossyCavern
{
    public class CavernAbilityShrine : CavernInteractable
    {
        [Header("Ability Shrine")]
        public CavernAbility ability = CavernAbility.DoubleJump;
        public string shrineTitle = "Altar Ancestral";

        private CavernAbilitySystem abilitySystem;

        public override string Prompt => Activated
            ? "ALTAR CONSAGRADO  ·  " + CavernAbilitySystem.GetDisplayName(ability)
            : "E / Y  >  DESPERTAR " + CavernAbilitySystem.GetDisplayName(ability);

        private void Start()
        {
            abilitySystem = FindAnyObjectByType<CavernAbilitySystem>();
            if ((CavernWorldState.Instance != null && CavernWorldState.Instance.IsShrineConsecrated(this))
                || (abilitySystem != null && abilitySystem.Has(ability)))
            {
                Activated = true;
            }
            RefreshVisual();
        }

        public override bool Interact(Vector2 position)
        {
            if (Activated || Vector2.Distance(position, transform.position) > interactionRadius)
                return false;

            if (abilitySystem == null)
                abilitySystem = FindAnyObjectByType<CavernAbilitySystem>();

            Activated = true;
            CavernWorldState.Instance?.MarkShrineConsecrated(this);
            abilitySystem?.Unlock(ability);
            RefreshVisual();
            Debug.Log($"MOSSY SHRINE | {shrineTitle}: desbloqueado {CavernAbilitySystem.GetDisplayName(ability)}");
            return true;
        }

        public override void ResetState()
        {
            Activated = false;
            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (rune == null) return;
            rune.color = Activated
                ? new Color(0.35f, 0.95f, 0.85f, 0.55f)
                : new Color(1f, 0.82f, 0.28f, 1f);
        }
    }
}
