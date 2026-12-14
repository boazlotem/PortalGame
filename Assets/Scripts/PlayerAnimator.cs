using UnityEngine;

// מחבר בין התנועה של השחקן לאנימציות:
// מעביר ל-Animator את המהירות, את המהירות האנכית ואם השחקן על הקרקע,
// הופך את הדמות לפי הכיוון, ומפעיל אנימציה של פגיעה ושל מוות.
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;              // על האובייקט Visual
    [SerializeField] SpriteRenderer spriteRenderer;  // על האובייקט Visual
    [SerializeField] bool spritesFaceRight = true;   // לאן הדמות מסתכלת בציורים המקוריים

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int VelYId = Animator.StringToHash("VelY");
    static readonly int GroundedId = Animator.StringToHash("Grounded");
    static readonly int HurtId = Animator.StringToHash("Hurt");
    static readonly int DeadId = Animator.StringToHash("Dead");

    Rigidbody2D rb;
    PlayerMovement movement;
    Health health;
    float lastHealth;
    bool dead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<Health>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        // ב-Start ולא ב-Awake, כי Health מאתחלת את החיים שלה ב-Awake
        if (health != null) lastHealth = health.GetCurrentHealth();
    }

    void Update()
    {
        if (dead) return;

        animator.SetFloat(SpeedId, Mathf.Abs(rb.linearVelocity.x));
        animator.SetFloat(VelYId, rb.linearVelocity.y);
        animator.SetBool(GroundedId, movement.isGrounded);

        // הופכים את הציור כשהשחקן פונה לצד ההפוך מהציור המקורי
        bool facingRight = movement.FaceDirection > 0;
        spriteRenderer.flipX = spritesFaceRight ? !facingRight : facingRight;

        CheckHealth();
    }

    void CheckHealth()
    {
        if (health == null) return;
        float current = health.GetCurrentHealth();

        if (current < lastHealth)
        {
            if (current <= 0) Die();
            else animator.SetTrigger(HurtId);
        }
        lastHealth = current;
    }

    void Die()
    {
        dead = true;
        animator.SetTrigger(DeadId);

        // השחקן לא זז ולא יורה בזמן אנימציית המוות
        movement.enabled = false;
        rb.linearVelocity = Vector2.zero;
        var shoot = GetComponent<PlayerShoot>();
        if (shoot != null) shoot.enabled = false;
    }
}
