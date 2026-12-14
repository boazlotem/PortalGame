using UnityEngine;

public class PortalTraveller : MonoBehaviour
{
    [SerializeField] float exitOffset=1.1f;
    [SerializeField] float cooldown=0.1f;
    float lastTeleportTime;
    Rigidbody2D rb;

    void Awake()
    {
        rb=GetComponent<Rigidbody2D>();
    }
    public void Teleport(Portal fromPortal, Portal toPortal)
    {
        if(Time.time-lastTeleportTime<cooldown)
        {
            return;
        }
        float rotation=Vector2.SignedAngle(-fromPortal.Normal, toPortal.Normal);
        rb.linearVelocity=Quaternion.Euler(0,0,rotation)*rb.linearVelocity;
        transform.position=(Vector2)toPortal.transform.position+toPortal.Normal*exitOffset;
        lastTeleportTime=Time.time;
    }

}
