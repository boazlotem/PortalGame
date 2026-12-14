using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;


public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] float restartDelay = 1f;  
    [SerializeField] float nextLevelDelay = 1f; 

    bool isLoading = false;   

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartLevel();
        }
    }

    public void PlayerDied()
    {
        if (isLoading) 
        {
            return;
        }
        StartCoroutine(LoadAfterDelay(CurrentIndex(), restartDelay));
    }

    public void LevelComplete()
    {
        if (isLoading) 
        {
            return;
        }

        int next = CurrentIndex() + 1;
        if (next >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.Log("You won the game!");
            next = 0;
        }
        StartCoroutine(LoadAfterDelay(next, nextLevelDelay));
    }

    public void RestartLevel()
    {
        if (isLoading) 
        {
            return;
        }
        LoadScene(CurrentIndex());
    }

    int CurrentIndex()
    {
        return SceneManager.GetActiveScene().buildIndex;
    }

    IEnumerator LoadAfterDelay(int sceneIndex, float delay)
    {
        isLoading = true;
        yield return new WaitForSecondsRealtime(delay);
        LoadScene(sceneIndex);
    }

    void LoadScene(int sceneIndex)
    {
        isLoading = true;
        Time.timeScale = 1f;   
        SceneManager.LoadScene(sceneIndex);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}