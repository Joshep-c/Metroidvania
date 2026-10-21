using UnityEngine;

namespace MossyCavern
{
    public class MossyDoor : MonoBehaviour
    {
        public GameObject organicBarrier;
        public bool IsOpen { get; private set; }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            if (organicBarrier != null) organicBarrier.SetActive(!open);
        }
    }
}
