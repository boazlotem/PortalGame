using UnityEngine;

public class LevelExit : MonoBehaviour
{
    string playerTag = "Player";

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) 
        {
            return;
        }
        GameManager.Instance.LevelComplete();
    }
}