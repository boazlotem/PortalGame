using UnityEngine;

public class EnemyPatrol : MonoBehaviour
{
    [SerializeField] float moveSpeed=5f;
    [SerializeField] Transform leftBound;
    [SerializeField] Transform rightBound;
    float leftX;
    float rightX;
    EnemyShooter enemyShooter;
    Rigidbody2D rb;

    void Awake()
    {
        rb=GetComponent<Rigidbody2D>();
        leftX=leftBound.position.x;
        rightX=rightBound.position.x;
        enemyShooter=GetComponent<EnemyShooter>();
    }
    void FixedUpdate()
    {
        float currentX=transform.position.x;
        if(currentX>=rightX)
        {
            Vector3 facingDirection=transform.localScale;
            facingDirection.x=-1;
            transform.localScale=facingDirection;
        }
        if(currentX<=leftX)
        {
            Vector3 facingDirection=transform.localScale;
            facingDirection.x=1;
            transform.localScale=facingDirection;
        }
        
        Vector2 v=rb.linearVelocity;
        v.x=enemyShooter.GetInRange()? 0: transform.localScale.x*moveSpeed;
        rb.linearVelocity=v;
    }

}
