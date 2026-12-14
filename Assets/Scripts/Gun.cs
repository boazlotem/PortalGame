using UnityEngine;

public class Gun : MonoBehaviour
{
    [SerializeField] float fireRate=0.5f;
    [SerializeField] Bullet bulletPrefab;
    [SerializeField] float damage=10f;
    float lastFireTime=0f;
   
    public void Fire(Vector2 aimDirection)
    {
        if(Time.time-lastFireTime<fireRate)
        {
            return;
        }
        Bullet bullet=Instantiate(bulletPrefab,transform.position,Quaternion.identity);
        bullet.Init(aimDirection,gameObject,damage);
        lastFireTime=Time.time;
    }
    
}
