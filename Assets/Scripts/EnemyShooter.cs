using System;
using Unity.VisualScripting;
using UnityEngine;

public class EnemyShooter : MonoBehaviour
{
    Gun enemyGun;
    bool inRange=false;
    Vector2 aimDirection;
    string playerTag="Player";
    GameObject player;

    void Awake()
    {
        enemyGun=GetComponent<Gun>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag(playerTag))
        {
            inRange=true;
            player=other.gameObject;
        }
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if(collision.CompareTag(playerTag))
        {
            inRange=false;
        }
    }

    void Update()
    {
        if(inRange)
        {
            aimDirection=((Vector2)player.transform.position-(Vector2)transform.position).normalized;
            enemyGun.Fire(aimDirection);
        }
    }
    public bool GetInRange()
    {
        return inRange;
    }
}
