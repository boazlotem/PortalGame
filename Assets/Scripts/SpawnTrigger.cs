using UnityEngine;

public class SpawnTrigger : MonoBehaviour
{
    [SerializeField] DroneSpawner [] spawners;
    string playerTag="Player";

    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.gameObject.CompareTag(playerTag))
        {
            for(int i=0; i<spawners.Length; i++)
            {
                spawners[i].Spawn(other.gameObject);
            }
        }
    } 
}
