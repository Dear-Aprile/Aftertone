using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aftertone.UI
{
    public class TitleMenuController : MonoBehaviour
    {
        [SerializeField] private string firstGameplayScene = "01_VerticalSlice";

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void StartGame()
        {
            if (Application.CanStreamedLevelBeLoaded(firstGameplayScene))
            {
                SceneManager.LoadScene(firstGameplayScene);
            }
            else
            {
                Debug.LogWarning($"[TitleMenu] '{firstGameplayScene}' 씬이 Build Profiles(Scene List)에 등록되어 있지 않습니다.");
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}