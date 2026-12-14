using UnityEngine;
public class Turret : MonoBehaviour
{
    [SerializeField] float rotationSpeed = 45f;   
    [SerializeField] bool clockwise = true;       

    EnemyShooter enemyShooter;

    void Awake()
    {
        enemyShooter = GetComponent<EnemyShooter>();
    }

    void Update()
    {
        if (enemyShooter.GetInRange()) 
        {
            return;
        }

        float direction = clockwise ? -1f : 1f;
        transform.Rotate(0f, 0f, direction * rotationSpeed * Time.deltaTime);
    }
}