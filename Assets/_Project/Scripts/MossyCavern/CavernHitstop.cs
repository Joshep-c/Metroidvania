using System.Collections;
using UnityEngine;

namespace MossyCavern
{
    public class CavernHitstop : MonoBehaviour
    {
        private static CavernHitstop instance;
        private Coroutine activeRoutine;
        private float restoreTimeScale = 1f;

        public static void Trigger(float duration = 0.045f, float timeScale = 0.05f)
        {
            if (duration <= 0f || Time.timeScale <= 0f) return;
            if (instance == null)
            {
                var go = new GameObject("CavernHitstopRunner");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<CavernHitstop>();
            }
            instance.Run(duration, timeScale);
        }

        private void Run(float duration, float timeScale)
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                Time.timeScale = restoreTimeScale;
            }
            restoreTimeScale = Time.timeScale > 0.1f ? Time.timeScale : 1f;
            activeRoutine = StartCoroutine(HitstopRoutine(duration, timeScale));
        }

        private IEnumerator HitstopRoutine(float duration, float timeScale)
        {
            Time.timeScale = Mathf.Clamp(timeScale, 0.01f, 1f);
            yield return new WaitForSecondsRealtime(duration);
            if (Time.timeScale < 0.2f) Time.timeScale = restoreTimeScale;
            activeRoutine = null;
        }
    }
}
