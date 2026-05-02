using UnityEngine;

namespace Game.Core
{
    public class GameManager : MonoBehaviour
    {
        [SerializeField] SceneLoader sceneLoader;
        [SerializeField] string firstSceneAfterBoot = "MainMenu";

        static GameManager instance;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            ServiceLocator.Register(this);
            if (sceneLoader != null) ServiceLocator.Register(sceneLoader);
        }

        void Start()
        {
            if (sceneLoader != null && !string.IsNullOrEmpty(firstSceneAfterBoot))
            {
                sceneLoader.Load(firstSceneAfterBoot);
            }
        }

        void OnDestroy()
        {
            if (instance == this)
            {
                ServiceLocator.Clear();
                GameEvents.ClearAllSubscribers();
                instance = null;
            }
        }
    }
}
