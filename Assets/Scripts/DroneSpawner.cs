using UnityEngine;
using System.Collections;

public class DroneSpawner : MonoBehaviour
{
    [SerializeField] DroneEnemy dronePrefab;
    [SerializeField] int amount=2;
    [SerializeField] GameObject player;
    bool spawned=false;
    
    public void Spawn(GameObject player)
    {
        if(!spawned)
        {
            this.player=player;
            spawned=true;
            StartCoroutine(SpawnOneByOne());        
        }
        
    }
    
    IEnumerator SpawnOneByOne()
    {
        for(int i=0; i<amount; i++)
        {
            DroneEnemy drone=Instantiate(dronePrefab, transform.position, Quaternion.identity);
            drone.Init(player);
            yield return new WaitForSeconds(0.5f); 
            
        }
    }
}
