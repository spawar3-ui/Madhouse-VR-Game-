using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on the Start Screen canvas. The Play button's On Click calls LoadGame().
public class StartMenu : MonoBehaviour
{
    [Tooltip("Exact name of the scene to open when Play is pressed.")]
    public string gameScene = "Alice in wonderland";

    void Start()
    {
        // make sure the mouse can click the menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
    }

    public void LoadGame()
    {
        SceneManager.LoadScene(gameScene);
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
