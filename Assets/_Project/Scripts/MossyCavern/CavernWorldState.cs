using System.Collections.Generic;
using UnityEngine;

namespace MossyCavern
{
    public class CavernWorldState : MonoBehaviour
    {
        public static CavernWorldState Instance { get; private set; }

        private readonly HashSet<string> activatedSwitches = new HashSet<string>();
        private readonly HashSet<string> defeatedEnemies = new HashSet<string>();
        private readonly HashSet<string> brokenObjects = new HashSet<string>();
        private readonly HashSet<string> consecratedShrines = new HashSet<string>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static string GetKey(Component c)
        {
            if (c == null) return string.Empty;
            string path = c.gameObject.name;
            Transform cur = c.transform.parent;
            while (cur != null)
            {
                path = cur.name + "/" + path;
                cur = cur.parent;
            }
            return c.gameObject.scene.name + ":" + path;
        }

        public bool IsSwitchActivated(Component c) => activatedSwitches.Contains(GetKey(c));
        public void MarkSwitchActivated(Component c) => activatedSwitches.Add(GetKey(c));

        public bool IsEnemyDefeated(Component c) => defeatedEnemies.Contains(GetKey(c));
        public void MarkEnemyDefeated(Component c) => defeatedEnemies.Add(GetKey(c));

        public bool IsObjectBroken(Component c) => brokenObjects.Contains(GetKey(c));
        public void MarkObjectBroken(Component c) => brokenObjects.Add(GetKey(c));

        public bool IsShrineConsecrated(Component c) => consecratedShrines.Contains(GetKey(c));
        public void MarkShrineConsecrated(Component c) => consecratedShrines.Add(GetKey(c));

        public void ClearAll()
        {
            activatedSwitches.Clear();
            defeatedEnemies.Clear();
            brokenObjects.Clear();
            consecratedShrines.Clear();
        }
    }
}
