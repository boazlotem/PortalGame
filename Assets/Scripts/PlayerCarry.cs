using UnityEngine;

public class PlayerCarry : MonoBehaviour
{
    [SerializeField] LayerMask boxLayer;
    [SerializeField] LayerMask wallLayers;
    [SerializeField] float offset=1.2f;
    [SerializeField] float height=0.3f;
    [SerializeField] float boxCheckRadius=0.5f;
    Rigidbody2D box;
    bool isPressing=false;
    PlayerMovement movement;
    Rigidbody2D rb;
    Collider2D playerCol;
    Collider2D boxCol;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();
        playerCol = GetComponent<Collider2D>();
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.E))
        {
            isPressing=true;
        }
    }

    void FixedUpdate()
    {
        if (isPressing)
        {
            if (box != null) 
            {
                Drop();
            }
            else
            {
                TryPickup();
            }
            isPressing = false;
        }

        if (box != null)
        {
            box.MovePosition(GetHoldPoint());
        }
    }

    void TryPickup()
    {
        Vector2 checkPoint = (Vector2)transform.position + new Vector2(movement.FaceDirection * offset, 0);
        Collider2D hit = Physics2D.OverlapCircle(checkPoint, boxCheckRadius, boxLayer);
        if (hit == null) 
        {
            return;
        }

        box = hit.attachedRigidbody;
        boxCol = hit;
        box.bodyType = RigidbodyType2D.Kinematic;
        Physics2D.IgnoreCollision(playerCol, boxCol, true);
    }

    void Drop()
    {
        box.bodyType = RigidbodyType2D.Dynamic;
        box.linearVelocity = rb.linearVelocity; 
        Physics2D.IgnoreCollision(playerCol, boxCol, false);
        box = null;
        boxCol = null;
    }

    Vector2 GetHoldPoint()
    {
        float dir = movement.FaceDirection;
        Vector2 start = (Vector2)transform.position + new Vector2(0, height);
        float halfBox = boxCol.bounds.extents.x;  

        RaycastHit2D wall = Physics2D.Raycast(start, new Vector2(dir, 0), offset + halfBox, wallLayers);

        if (wall.collider != null)
        {
            return new Vector2(wall.point.x - dir * halfBox, start.y);
        }
        return start + new Vector2(dir * offset, 0);
    }
}
