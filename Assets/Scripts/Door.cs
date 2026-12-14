using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] float openOffset=3f;
    [SerializeField] float movementSpeed=1f;
    Vector2 closePos;
    Vector2 openPos;
    bool isClose=true;
    Rigidbody2D rb;

    void Awake()
    {
        rb=GetComponent<Rigidbody2D>();
        closePos=transform.position;
        openPos=closePos;
        openPos.y+=openOffset;
    }
    
    void FixedUpdate()
    {
        Vector2 target = isClose ? closePos : openPos;
        rb.MovePosition(Vector2.MoveTowards(rb.position, target, movementSpeed * Time.fixedDeltaTime));
    }

    public void Open()
    {
        isClose=false;
    }

    public void Close()
    {
        isClose=true;
    }
}
