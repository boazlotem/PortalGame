using UnityEngine;

public class DroneEnemy : MonoBehaviour
{
    [SerializeField] float damage=15f;
    [SerializeField] float flySpeed=10f;
    [SerializeField] float acceleration=15f;
    string enemyTag="Enemy";
    string droneTag="Drone";
    string turretTag="Turret";
    string enemyShieldTag="EnemyShield";
    string playerTag="Player";
    Vector2 flyDirection;
    Rigidbody2D rb;
    GameObject player;
    
    void Awake()
    {
        rb=GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (player == null) 
        {
            return;
        }

        flyDirection=((Vector2)player.transform.position-(Vector2)transform.position).normalized; 
    }

    void FixedUpdate()
    {
        Vector2 v=rb.linearVelocity;
        v=Vector2.MoveTowards(v,flyDirection*flySpeed, acceleration*Time.fixedDeltaTime);
        rb.linearVelocity=v;
    }

    public void Init(GameObject player)
    {
        this.player=player;
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.gameObject.CompareTag(enemyTag) || collision.gameObject.CompareTag(droneTag) || collision.gameObject.CompareTag(turretTag) || collision.gameObject.CompareTag(enemyShieldTag) || collision.gameObject.GetComponent<Bullet>()!=null)
        {
            return;
        }

        if(collision.gameObject.CompareTag(playerTag))
        {
            collision.gameObject.GetComponent<Health>().TakeDamage(damage);
        }
        Destroy(gameObject);
    }

    
}
