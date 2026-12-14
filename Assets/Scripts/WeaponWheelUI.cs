using UnityEngine;
using UnityEngine.UI;

public class WeaponWheelUI : MonoBehaviour
{
    [SerializeField] PlayerShoot shoot;
    [SerializeField] RectTransform wheel;
    [SerializeField] Image bluePortal;
    [SerializeField] Image orangePortal;
    [SerializeField] Image gun;

    [SerializeField] float slowMotion=0.2f;
    [SerializeField] float openSpeed=8f;
    [SerializeField] float deadZone=40f;
    [SerializeField] float highlightScale=1.25f;
    public bool IsOpen{get; private set;}
    PlayerShoot.WeaponType selected;
    Vector2 mouseAtOpen;
    float openAmount;
    float defaultFixedDeltaTime; 

    void Awake()
    {
        defaultFixedDeltaTime=Time.fixedDeltaTime;
        wheel.localScale=Vector3.zero;
        wheel.gameObject.SetActive(false);
    }
   
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q)) Open();

        if (IsOpen) UpdateSelection();

        if (Input.GetKeyUp(KeyCode.Q) && IsOpen) Close();

        AnimateWheel();
        if (wheel.gameObject.activeSelf) UpdateHighlights();
    }

    void Open()
    {
        IsOpen = true;
        selected = shoot.GetCurrentWeapon();   // מתחילים מהנשק הנוכחי
        mouseAtOpen = Input.mousePosition;
        wheel.gameObject.SetActive(true);
        SetTimeScale(slowMotion);
    }

    void Close()
    {
        IsOpen = false;
        shoot.SetCurrentWeapon(selected);
        SetTimeScale(1f);
    }

    // משנים גם את קצב הפיזיקה, כדי שהתנועה בהילוך איטי תהיה חלקה
    void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = defaultFixedDeltaTime * scale;
    }

    void UpdateSelection()
    {
        // הכיוון נמדד מהמקום שבו העכבר היה כשנפתח הגלגל,
        // כך שהבחירה לא "קופצת" מיד אם העכבר היה רחוק ממרכז המסך
        Vector2 offset = (Vector2)Input.mousePosition - mouseAtOpen;
        if (offset.magnitude < deadZone) return;

        // זווית במעלות: 0 = ימינה, 90 = למעלה
        float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360f;   // מעבירים לטווח 0 עד 360

        // כל אפשרות מקבלת 120 מעלות סביב הכיוון שלה
        if (angle >= 30f && angle < 150f)
            selected = PlayerShoot.WeaponType.BluePortal;     // סביב 90 (למעלה)
        else if (angle >= 150f && angle < 270f)
            selected = PlayerShoot.WeaponType.OrangePortal;   // סביב 210 (למטה משמאל)
        else
            selected = PlayerShoot.WeaponType.Gun;            // סביב 330 (למטה מימין)
    }

    // הגלגל גדל כשנפתח וקטן כשנסגר.
    // unscaledDeltaTime: האנימציה רצה בזמן אמיתי גם כשהמשחק מואט
    void AnimateWheel()
    {
        float target = IsOpen ? 1f : 0f;
        openAmount = Mathf.MoveTowards(openAmount, target, openSpeed * Time.unscaledDeltaTime);
        wheel.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, openAmount);

        if (!IsOpen && openAmount <= 0f)
            wheel.gameObject.SetActive(false);
    }

    void UpdateHighlights()
    {
        SetHighlight(bluePortal, selected == PlayerShoot.WeaponType.BluePortal);
        SetHighlight(orangePortal, selected == PlayerShoot.WeaponType.OrangePortal);
        SetHighlight(gun, selected == PlayerShoot.WeaponType.Gun);
    }

    // האפשרות הנבחרת גדלה ומוארת, האחרות קטנות ושקופות למחצה
    void SetHighlight(Image option, bool isSelected)
    {
        float targetScale = isSelected ? highlightScale : 1f;
        option.rectTransform.localScale = Vector3.Lerp(
            option.rectTransform.localScale,
            Vector3.one * targetScale,
            15f * Time.unscaledDeltaTime);

        Color c = option.color;
        c.a = isSelected ? 1f : 0.5f;
        option.color = c;
    }

    // ביטחון: אם האובייקט נכבה באמצע, לא להשאיר את המשחק בהילוך איטי
    void OnDisable()
    {
        if (IsOpen) SetTimeScale(1f);
    }
}
