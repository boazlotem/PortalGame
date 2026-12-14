using UnityEngine;

public class PlayerShoot : MonoBehaviour
{
    [SerializeField] WeaponWheelUI weaponWheel;
    public enum WeaponType
    {
        BluePortal,
        OrangePortal,
        Gun
    }
    WeaponType currentWeapon=WeaponType.BluePortal;
    PortalGun portalGun;
    Gun gun;
    Vector2 aimDirection;
    Camera cam;

    void Awake()
    {
        portalGun=GetComponent<PortalGun>();
        gun=GetComponent<Gun>();
        cam=Camera.main;
    }

    // Update is called once per frame
    void Update()
    {
        aimDirection=((Vector2)cam.ScreenToWorldPoint(Input.mousePosition)-(Vector2)transform.position).normalized;
        if (weaponWheel.IsOpen) 
            return;
            
        if(Input.GetMouseButtonDown(0))
        {
            switch(currentWeapon)
            {
                case WeaponType.BluePortal:
                    portalGun.FireBlue(aimDirection);
                    break;
                case WeaponType.OrangePortal:
                    portalGun.FireOrange(aimDirection);
                    break;
                case WeaponType.Gun:
                    gun.Fire(aimDirection);
                    break;
            }
        }
        
    }

    public void SetCurrentWeapon(WeaponType weaponType)
    {
        currentWeapon=weaponType;
    }

    public WeaponType GetCurrentWeapon()
    {
        return currentWeapon;
    }
}




