using UnityEngine;

public class Portal : MonoBehaviour
{
    [SerializeField] Portal linkedPortal;
    public Vector2 Normal => transform.right;

    void OnTriggerEnter2D(Collider2D other)
    {
        if(!linkedPortal.gameObject.activeSelf)
        {
            return;
        }
        PortalTraveller traveller=other.GetComponent<PortalTraveller>();
        if(traveller==null)
        {
            return;
        }   
        
        traveller.Teleport(this,linkedPortal);
    }
}
