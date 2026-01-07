using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneReloader : MonoBehaviour
{
    public KeyCode reloadKey = KeyCode.B;

    void Update()
    {
        if (Input.GetKeyDown(reloadKey))
        {
            ReloadScene();
        }
    }

    void ReloadScene()
    {
        Scene current = SceneManager.GetActiveScene();
        SceneManager.LoadScene(current.buildIndex);
    }
}
