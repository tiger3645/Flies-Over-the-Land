using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    public class SceneLoader : MonoBehaviour
    {
        [SerializeField] CanvasGroup faderCanvas;
        [SerializeField] float fadeDuration = 0.35f;

        bool isLoading;

        public void Load(string sceneName)
        {
            if (isLoading) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            isLoading = true;
            yield return Fade(0f, 1f);
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;
            GameEvents.RaiseSceneEntered(sceneName);
            yield return Fade(1f, 0f);
            isLoading = false;
        }

        IEnumerator Fade(float from, float to)
        {
            if (faderCanvas == null)
            {
                yield break;
            }
            float t = 0f;
            faderCanvas.blocksRaycasts = true;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                faderCanvas.alpha = Mathf.Lerp(from, to, t / fadeDuration);
                yield return null;
            }
            faderCanvas.alpha = to;
            faderCanvas.blocksRaycasts = to > 0.01f;
        }
    }
}
