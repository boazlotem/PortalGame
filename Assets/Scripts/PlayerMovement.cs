using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float moveSpeed = 8f;
    [SerializeField] float groundAcceleration = 80f;
    [SerializeField] float airAcceleration = 25f;
    [SerializeField] float jumpForce = 15f;
    [SerializeField] float shortJumpForce = 0.5f;
    [SerializeField] float lastGroundedTime=0.1f;
    [SerializeField] float lastJumpPressedTime=0.1f;
    [SerializeField] Transform groundCheck;
    [SerializeField] float groundCheckRadius=0.2f;
    [SerializeField] LayerMask groundLayer;
    Rigidbody2D rb;
    float moveInput;
    float lastGroundedTimeCounter;
    float lastJumpPressedTimeCounter;
    bool jumpReleased;
    bool isJumping;
    

    public bool isGrounded { get; private set; }
    public float FaceDirection { get; private set; } = 1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // Update is called once per frame
    void Update()
    {
        moveInput=Input.GetAxisRaw("Horizontal");
        if(moveInput!=0)
        {
            FaceDirection=Mathf.Sign(moveInput);
        }
        if(Input.GetButtonDown("Jump"))
        {
            lastJumpPressedTimeCounter=lastJumpPressedTime;
        }
        else
        {
            lastJumpPressedTimeCounter-=Time.deltaTime;
        }
        if(Input.GetButtonUp("Jump"))
        {
            jumpReleased=true;
        }
    }

    void FixedUpdate()
    {
        isGrounded=Physics2D.OverlapCircle(groundCheck.position,groundCheckRadius,groundLayer);
        if(isGrounded)
        {
            lastGroundedTimeCounter=lastGroundedTime;
        }
        else
        {
            lastGroundedTimeCounter-=Time.fixedDeltaTime;
        }
        Vector2 v=rb.linearVelocity;
        float targetSpeed=moveInput*moveSpeed;
        float acceleration= isGrounded ? groundAcceleration : airAcceleration;

        bool momentum= !isGrounded && Mathf.Abs(v.x)>moveSpeed && (moveInput==0 || Mathf.Sign(moveInput)==Mathf.Sign(v.x));
        
        if(!momentum)
        {
            v.x=Mathf.MoveTowards(v.x,targetSpeed,acceleration*Time.fixedDeltaTime);
        }

        if(lastJumpPressedTimeCounter>0 && lastGroundedTimeCounter>0)
        {
            v.y=jumpForce;
            isJumping=true;
            lastJumpPressedTimeCounter=0;
            lastGroundedTimeCounter=0;
        }
        if(jumpReleased)
        {
            jumpReleased=false;
            if(isJumping && v.y>0)
            {
                v.y*=shortJumpForce;
            }
        }
        if(v.y<=0 || isGrounded)
        {
            isJumping=false;
        }

        rb.linearVelocity=v;
    }
}
