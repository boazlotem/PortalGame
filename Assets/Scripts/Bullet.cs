using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] float initSpeed=10f;
    [SerializeField] float damage;
    [SerializeField] float minSpeed=0.1f;
    [SerializeField] float lifeTime=3f;
    Rigidbody2D rb;
    Collider2D col;
    Vector2 direction;
    string shooterTag;
    string playerTag="Player";
    string enemyTag="Enemy";
    string enemyShieldTag="EnemyShield";
    string playerShieldTag="PlayerShield";
    string turretTag="Turret";
    string droneTag="Drone";
        
    void Awake()
    {
        rb=GetComponent<Rigidbody2D>();
        col=GetComponent<Collider2D>();
    }

    public void Init(Vector2 direction, GameObject shooter, float damage)
    {
        rb.linearVelocity=direction*initSpeed;
        this.direction=direction;
        this.shooterTag=shooter.tag;
        this.damage=damage;
        foreach(Collider2D c in shooter.GetComponentsInChildren<Collider2D>())
        {
            Physics2D.IgnoreCollision(c,col);
        }

        Destroy(gameObject,lifeTime);
    }

    void FixedUpdate()
    {
        if(rb.linearVelocity.magnitude<=minSpeed)
        {
            Destroy(gameObject);
        }
    
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        if((collision.gameObject.CompareTag(enemyTag) && shooterTag==playerTag) || (collision.gameObject.CompareTag(playerTag) && shooterTag==enemyTag))
        {
            collision.gameObject.GetComponent<Health>().TakeDamage(damage);
            if(shooterTag==playerTag)
            {
                ChangeFaceDirection(collision.gameObject);
            }
        }

        if((collision.gameObject.CompareTag(enemyShieldTag) && shooterTag==playerTag) || (collision.gameObject.CompareTag(playerShieldTag) && shooterTag==enemyTag))
        {
            collision.gameObject.GetComponent<Health>().TakeDamage(damage);
        }

        if((collision.gameObject.CompareTag(turretTag) && shooterTag==playerTag) || (collision.gameObject.CompareTag(playerShieldTag) && shooterTag==turretTag) || (collision.gameObject.CompareTag(playerTag) && shooterTag==turretTag))
        {
            collision.gameObject.GetComponent<Health>().TakeDamage(damage);
        }

        if(collision.gameObject.CompareTag(droneTag) && shooterTag==playerTag)
        {
            collision.gameObject.GetComponent<Health>().TakeDamage(damage);
        }

        Destroy(gameObject);
    }


    void ChangeFaceDirection(GameObject obj)
    {
        if(Mathf.Sign(direction.x)==Mathf.Sign(obj.transform.localScale.x))
        {
            Vector3 facingDirection=obj.transform.localScale;
            facingDirection.x*=-1;
            obj.transform.localScale=facingDirection;
        }
    }
}
