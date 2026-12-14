using UnityEngine;

public class PressureButton : MonoBehaviour
{
    [SerializeField] Door door;
    int counter=0;
    string playerTag="Player";
    string layerName="Box";
    

    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag(playerTag) || other.gameObject.layer==LayerMask.NameToLayer(layerName))
        {
            counter++;
            if(counter==1 && door!=null)
            {
                door.Open();
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag(playerTag) || other.gameObject.layer==LayerMask.NameToLayer(layerName))
        {
            counter--;
            if(counter==0 && door!=null)
            {
                door.Close();
            }
        }
    }
}
