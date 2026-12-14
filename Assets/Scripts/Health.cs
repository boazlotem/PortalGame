using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] float maxHealth=100f;
    float currentHealth;
    bool isDead=false;
    string playerTag="Player";
    string enemyTag="Enemy";
    string enemyShieldTag="EnemyShield";
    string playerShieldTag="PlayerShield";
    string turretTag="Turret";
    string droneTag="Drone";

    void Awake()
    {
        currentHealth=maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if(isDead)
        {
            return;
        }
        currentHealth-=damage;
        if(currentHealth<=0)
        {
            currentHealth=0;
            isDead=true;
            Die();
        }
    }

    void Die()
    {
        if(gameObject.CompareTag(playerTag))
        {
            Debug.Log("Player Died");
            GameManager.Instance.PlayerDied();
        }
        else if(gameObject.CompareTag(enemyTag))
        {
            Debug.Log("Enemy Died");
            Destroy(gameObject);
        }
        else if(gameObject.CompareTag(enemyShieldTag))
        {
            Debug.Log("Enemy shield destroyed");
            Destroy(gameObject);   
        }
        else if(gameObject.CompareTag(playerShieldTag))
        {
            Debug.Log("Player shield destroyed");
            Destroy(gameObject); 
        }
        else if(gameObject.CompareTag(turretTag))
        {
            Debug.Log("Turret destroyed");
            Destroy(gameObject); 
        }
        else if(gameObject.CompareTag(droneTag))
        {
            Debug.Log("Drone destroyed");
            Destroy(gameObject); 
        }
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }
    public float GetCurrentHealth()
    {
        return currentHealth;
    }
}
