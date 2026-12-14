using UnityEngine;

public class PortalGun : MonoBehaviour
{
    [SerializeField] Transform bluePortal;
    [SerializeField] Transform orangePortal;
    [SerializeField] float maxDistance=30f;
    [SerializeField] LayerMask allowedLayers;
    RaycastHit2D hit;

    string layerName="Portalable";


    public void PlacePortal(Transform portal, Vector2 aimDirection)
    {
        hit=Physics2D.Raycast(transform.position,aimDirection,maxDistance,allowedLayers);
        if(hit.collider==null)
        {
            return;
        }
        if(hit.collider.gameObject.layer!=LayerMask.NameToLayer(layerName))
        {
            return;
        }
        portal.position=hit.point+hit.normal*0.05f;
        portal.right=hit.normal;
        portal.gameObject.SetActive(true);
    }
    public void FireBlue(Vector2 aimDirection)
    {
        PlacePortal(bluePortal, aimDirection);
    }

    public void FireOrange(Vector2 aimDirection)
    {
        PlacePortal(orangePortal, aimDirection);
    }
}
