using System.Collections;
using Unity.VisualScripting;
using UnityEditor.Experimental;
using UnityEngine;
using UnityEngine.InputSystem;

public abstract class PlayerStateBase
{
    protected PlayerMovement player;
    public PlayerStateBase(PlayerMovement _player)
    {
        player = _player;
    }
    public abstract void Enter();
    public abstract void Update();

    public abstract void FixedUpdate();
    public abstract void Exit();

    public virtual void MoveHandler(float horizontalInput, float verticalInput) { }
    public virtual void JumpHandler(InputAction.CallbackContext context) { }
    public virtual void CrouchHandler(InputAction.CallbackContext context) { }
    public virtual void RollHandler(InputAction.CallbackContext context) { }

    public void ChangeState(PlayerStateBase newState)
    {
        player.currentState.Exit();
        player.currentState = newState;
        player.currentState.Enter();
    }
}
public class StandingState : PlayerStateBase
{
    public StandingState(PlayerMovement _player) : base(_player) { }
    public override void Enter() { 
        player.animator.SetFloat("Magnitude", 0);
        player.animator.SetFloat("YVelocity", 0);
        if (player.crouchingStillHeld)
        {
            ChangeState(new CrouchingState(player));
        }
        else if (Mathf.Abs(player.horizontalMovement) > 0.0f)
        {
            ChangeState(new WalkingState(player));
        }
    }
    public override void Exit() { }
    public override void FixedUpdate() { }
    public override void Update()
    {
        if (player.rb.linearVelocity.y < -0.01)
        {
            ChangeState(new FallingState(player));
        }
    }
    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.nearLadder && Mathf.Abs(verticalInput) > 0f)
        {
            ChangeState(new ClimbingState(player));
        }
        if (Mathf.Abs(horizontalInput) > 0f)
        {
            ChangeState(new WalkingState(player));
        }
    }
    public override void JumpHandler(InputAction.CallbackContext context)
    {
        if (player.isGrounded())
        {
            ChangeState(new JumpingState(player));
        }
    }
    public override void CrouchHandler(InputAction.CallbackContext context)
    {
        if (player.isGrounded())
        {
            ChangeState(new CrouchingState(player));
        } 
    }
}
public class WalkingState : PlayerStateBase
{
    public WalkingState(PlayerMovement _player) : base(_player) { }
    public override void Enter() {
        player.animator.SetFloat("YVelocity", 0);
    }
    public override void Exit()
    {
        player.rb.linearVelocity = new Vector2(player.horizontalMovement *
                    player.moveSpeed,
                    player.rb.linearVelocity.y);
    }
    public override void FixedUpdate() { }
    public override void Update() {
        player.rb.linearVelocity = new Vector2(player.horizontalMovement * 
            player.moveSpeed,
            player.rb.linearVelocity.y);
        player.animator.SetFloat("Magnitude", player.rb.linearVelocity.magnitude);
        player.Flip(player.horizontalMovement);
        if (player.rb.linearVelocity.y < -0.1f)
        {
            ChangeState(new FallingState(player));
        }
    }
    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.nearLadder && Mathf.Abs(verticalInput) > 0f)
        {
            ChangeState(new ClimbingState(player));
        }
        if (player.isGrounded() &&
            Mathf.Abs(horizontalInput) <= 0.0f)
        {
            ChangeState(new StandingState(player));
        } 
    }
    public override void JumpHandler(InputAction.CallbackContext context)
    {
        if (player.isGrounded())
        {
            ChangeState(new JumpingState(player));
        }
    }
    public override void CrouchHandler(InputAction.CallbackContext context)
    {
        if (player.isGrounded())
        {
            ChangeState(new CrouchingState(player));
        }
    }
}
public class CrouchingState : PlayerStateBase
{
    public CrouchingState(PlayerMovement _player) : base(_player) { }
    public override void Enter() {
        player.animator.SetFloat("YVelocity", 0);
        player.animator.SetBool("IsCrouching", true); 
        player.crouchingCollider.enabled = true;
        player.standingCollider.enabled = false;
    }
    public override void Exit() { 
        player.animator.SetBool("IsCrouching", false);
        player.crouchingCollider.enabled = false;
        player.standingCollider.enabled = true;
    }
    public override void FixedUpdate() { }
    public override void Update() {
        player.rb.linearVelocity = new Vector2(0, player.rb.linearVelocityY);
    }
    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.nearLadder && Mathf.Abs(verticalInput) > 0f)
        {
            ChangeState(new ClimbingState(player));
        }
    }
    public override void CrouchHandler(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            if (player.canStand())
            {
                ChangeState(new StandingState(player));
            }
        }
    }
    public override void JumpHandler(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (player.isGrounded() && player.canStand())
            {
                ChangeState(new CrouchJumpingState(player));
            }
        }
    }
    public override void RollHandler(InputAction.CallbackContext context)
    {
        if (context.performed) {
            if (player.isGrounded())
            {
                ChangeState(new RollingState(player));
            }
        }
    }
}
public class JumpingState : PlayerStateBase
{
    public JumpingState(PlayerMovement _player) : base(_player) { }
    public override void Enter() {
        player.animator.SetTrigger("Jump");
        player.smoke.Play();
        player.rb.linearVelocity = new Vector2(player.rb.linearVelocityX, 
            player.jumpPower);
    }
    public override void Exit() { }
    public override void FixedUpdate() { }
    public override void Update() {
        player.animator.SetFloat("YVelocity", player.rb.linearVelocity.y);
        player.rb.linearVelocity = new Vector2(player.horizontalMovement *
            player.moveSpeed, player.rb.linearVelocity.y);
        player.Flip(player.horizontalMovement);
        if (player.rb.linearVelocity.y < 0)
        {
            ChangeState(new FallingState(player));
        }
        else if (player.WallCheck() && player.horizontalMovement != 0)
        {
            ChangeState(new WallSlidingState(player));
        }
    }
    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.nearLadder && Mathf.Abs(verticalInput) > 0f)
        {
            ChangeState(new ClimbingState(player));
        }
    }
}
public class CrouchJumpingState : JumpingState
{
    public CrouchJumpingState(PlayerMovement _player) : 
        base(_player) { }
    public override void Enter()
    {
        player.animator.SetTrigger("Jump");
        player.smoke.Play();
        player.rb.linearVelocity = new Vector2(player.rb.linearVelocity.x,
            player.jumpPower + 3);
    }
}
public class RollingState : PlayerStateBase
{
    public RollingState(PlayerMovement _player) : base(_player) { }
    public override void Enter()
    {
        player.Roll();
        player.animator.SetFloat("YVelocity", 0);
        player.animator.SetBool("IsCrouching", true);
        player.animator.SetBool("IsRolling", true);
        player.crouchingCollider.enabled = true;
        player.standingCollider.enabled = false;
    }
    public override void Exit()
    {
        player.animator.SetBool("IsCrouching", false);
        player.animator.SetBool("IsRolling", false);
        player.crouchingCollider.enabled = false;
        player.standingCollider.enabled = true;
    }
    public override void FixedUpdate() { }
    public override void Update()
    {
        if (!player.isRolling)
        {
            if (player.canStand())
            {
                ChangeState(new StandingState(player));
            }
            else
            {
                ChangeState(new CrouchingState(player));
            }
        }
    }
    public override void JumpHandler(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (player.isGrounded() && player.canStand())
            {
                ChangeState(new RollJumpingState(player));
            }
        }
    }
}
public class RollJumpingState : JumpingState
{
    public RollJumpingState(PlayerMovement _player) :
        base(_player)
    { }
    public override void Enter()
    {
        player.animator.SetTrigger("Jump");
        player.smoke.Play();
        player.rb.linearVelocity = new Vector2(player.rb.linearVelocity.x * 1.3f,
            player.jumpPower);
    }
    public override void Update()
    {
        player.animator.SetFloat("YVelocity", player.rb.linearVelocity.y);
        if (player.rb.linearVelocity.y < 0)
        {
            ChangeState(new FallingState(player));
        }
        else if (player.WallCheck() && player.horizontalMovement != 0)
        {
            ChangeState(new WallSlidingState(player));
        }
    }
}
public class FallingState : PlayerStateBase
{
    public FallingState(PlayerMovement _player) : base(_player) { }
    public override void Enter() { }
    public override void Exit() { }
    public override void FixedUpdate() { }
    public override void Update()
    {
        player.animator.SetFloat("YVelocity", player.rb.linearVelocity.y);
        player.rb.linearVelocity = new Vector2(player.horizontalMovement *
            player.moveSpeed, player.rb.linearVelocity.y);
        player.Flip(player.horizontalMovement);
        if (player.isGrounded())
        {
            ChangeState(new StandingState(player));
        }
        else if (player.WallCheck() && player.horizontalMovement != 0)
        {
            ChangeState(new WallSlidingState(player));
        }
    }
    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.nearLadder && Mathf.Abs(verticalInput) > 0f)
        {
            ChangeState(new ClimbingState(player));
        }
    }
}
public class FreeFallingState : FallingState
{
    public FreeFallingState(PlayerMovement _player) : base(_player) { }
    public override void Update()
    {
        player.animator.SetFloat("YVelocity", player.rb.linearVelocity.y);
        player.rb.linearVelocity = new Vector2(player.horizontalMovement *
            player.moveSpeed, player.rb.linearVelocity.y);
        float direction = player.isFacingRight ? 1 : -1;
        player.horizontalMovement *= direction;
        player.Flip(player.horizontalMovement);
        if (player.isGrounded())
        {
            ChangeState(new StandingState(player));
        }
    }
}
public class WallSlidingState : PlayerStateBase
{
    public float wallSlideTime = 1f;
    public float wallSlideTimer;
    public float check;

    public WallSlidingState(PlayerMovement _player) : base(_player) { }
    public override void Enter() { 
        player.animator.SetBool("IsWallSliding", true);
        wallSlideTimer = wallSlideTime;
    }
    public override void Exit() { 
        player.animator.SetBool("IsWallSliding", false);
    }
    public override void FixedUpdate() { }
    public override void Update() {
        player.rb.linearVelocity = new Vector2(player.rb.linearVelocity.x,
                Mathf.Max(player.rb.linearVelocity.y, -player.wallSlideSpeed));

        if (wallSlideTimer < 0.0f || !player.WallCheck())
        {
            ChangeState(new FallingState(player));
        }
        else if (player.isGrounded())
        {
            ChangeState(new StandingState(player));
        }
        else
        {
            wallSlideTimer -= Time.deltaTime;
        }
    }
    public override void JumpHandler(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            float direction = player.isFacingRight ? 1 : -1;
            if (player.horizontalMovement * direction < 0)
            {
                ChangeState(new WallJumpingState(player));
            }
        }
    }

    public override void CrouchHandler(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ChangeState(new FreeFallingState(player));
        }
    }

    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.nearLadder && Mathf.Abs(verticalInput) > 0f)
        {
            ChangeState(new ClimbingState(player));
        }
    }
}
public class WallJumpingState : JumpingState
{
    public WallJumpingState(PlayerMovement _player) : base(_player) { }
    public override void Enter()
    {       
        float wallJumpDirection = -player.transform.localScale.x;
        Vector2 wallJumpPower = new Vector2(5f, player.jumpPower);
        player.animator.SetTrigger("Jump");
        player.smoke.Play();
        player.rb.linearVelocity = new Vector2(wallJumpDirection * wallJumpPower.x, wallJumpPower.y);
        float direction = player.isFacingRight ? 1 : -1;

        if (player.transform.localScale.x != wallJumpDirection)
        {
            player.isFacingRight = !player.isFacingRight;
            Vector3 ls = player.transform.localScale;
            ls.x *= -1f;
            player.transform.localScale = ls;
        }
    }
    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.nearLadder && Mathf.Abs(verticalInput) > 0f)
        {
            ChangeState(new ClimbingState(player));
        }
    }
}
public class ClimbingState : PlayerStateBase
{
    public ClimbingState(PlayerMovement _player) : base(_player) { }
    public override void Enter() { 
        player.animator.SetBool("IsClimbing", true); 
        player.rb.gravityScale = 0f;
    }

    public override void Exit() { 
        player.animator.SetBool("IsClimbing", false);
        player.rb.gravityScale = player.baseGravity;
    }

    public override void FixedUpdate() {
        player.rb.gravityScale = 0f;
        player.rb.linearVelocity = new Vector2(player.horizontalMovement *
            player.moveSpeed, 
            player.verticalMovement * player.moveSpeed);
    }
    public override void Update() {
        if (!player.nearLadder)
        {
            ChangeState(new JumpingState(player));
        }
    }

    public override void MoveHandler(float horizontalInput, float verticalInput)
    {
        if (player.isGrounded() && verticalInput < 0)
        {
            ChangeState(new StandingState(player));
        }
    }
    public override void JumpHandler(InputAction.CallbackContext context)
    {
        ChangeState(new JumpingState(player));
    }
    public override void CrouchHandler(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            float direction = player.isFacingRight ? 1 : -1;
            if (player.horizontalMovement * direction < 0)
            {
                ChangeState(new WallJumpingState(player));
            }
        }
    }
}
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] public float moveSpeed = 5f;

    [Header("Jumping")]
    [SerializeField] public float jumpPower = 10f;

    [Header("Rolling")]
    [SerializeField] public float rollSpeed = 20f;
    [SerializeField] public float rollDuration = 0.1f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheckPos;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.5f, 0.05f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Wall Check")]
    [SerializeField] private Transform wallCheckPos;
    [SerializeField] private Vector2 wallCheckSize = new Vector2(0.5f, 0.05f);
    [SerializeField] private LayerMask wallLayer;

    [Header("Ceiling Check")]
    [SerializeField] private Transform ceilingCheckPos;
    [SerializeField] private Vector2 ceilingCheckSize = new Vector2(0.5f, 0.05f);
    [SerializeField] private LayerMask ceilingLayer;

    [Header("Gravity")]
    [SerializeField] public float baseGravity = 3f;
    [SerializeField] private float maxFallSpeed = 18f;
    [SerializeField] private float fallSpeedMultiplier = 2f;

    [Header("WallMovement")]
    [SerializeField] public float wallSlideSpeed = 2f;

    [Header("Effects")]
    [SerializeField] public ParticleSystem smoke;
    [SerializeField] public TrailRenderer trailRenderer;

    [SerializeField] public Collider2D standingCollider;
    [SerializeField] public Collider2D crouchingCollider;

    public Rigidbody2D rb;
    public float horizontalMovement;
    public float verticalMovement;
    public bool isFacingRight = true;
    public Animator animator;
    public bool isRolling;
    public bool isCrouching;
    public bool crouchingStillHeld = false;
    public bool nearLadder;

    public PlayerStateBase currentState;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        rb.gravityScale = baseGravity;
        currentState = new StandingState(this);
    }

    void Update()
    {
        currentState.Update();
        Gravity();
    }

    private void FixedUpdate()
    {
        currentState.FixedUpdate();
    }

    private void Gravity()
    {
        if (rb.linearVelocity.y < 0)
        {
            rb.gravityScale = baseGravity * fallSpeedMultiplier;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x,
                Mathf.Max(rb.linearVelocity.y, -maxFallSpeed));
        }
        else
        {
            rb.gravityScale = baseGravity;
        }
    }

    public bool WallCheck()
    {
        return Physics2D.OverlapBox(wallCheckPos.position, wallCheckSize, 0, wallLayer);
    }

    public void Move(InputAction.CallbackContext context)
    {
        horizontalMovement = context.ReadValue<Vector2>().x;
        verticalMovement = context.ReadValue<Vector2>().y;
        currentState.MoveHandler(horizontalMovement, verticalMovement);
    }

    public void Jump(InputAction.CallbackContext context)
    {
        currentState.JumpHandler(context);
    }

    public void Crouch(InputAction.CallbackContext context)
    {
        if (context.performed)
            crouchingStillHeld = true;
        if (context.canceled)
            crouchingStillHeld = false;
        currentState.CrouchHandler(context);
    }

    public void Roll(InputAction.CallbackContext context)
    {
        currentState.RollHandler(context);
    }

    public void Roll()
    {
        StartCoroutine(RollCoroutine());
    }

    private IEnumerator RollCoroutine()
    {
        isRolling = true;
        trailRenderer.emitting = true;
        float rollDirection = isFacingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(rollDirection * rollSpeed, rb.linearVelocity.y);

        yield return new WaitForSeconds(rollDuration);

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        isRolling = false;
        trailRenderer.emitting = false;
    }

    public bool isGrounded()
    {
        return Physics2D.OverlapBox(groundCheckPos.position, groundCheckSize, 0, groundLayer);
    }

    public bool canStand()
    {
        return !Physics2D.OverlapBox(ceilingCheckPos.position, ceilingCheckSize, 0, ceilingLayer);
    }

    public void Flip(float horizontalMovement)
    {
        if (isFacingRight && horizontalMovement < 0 || !isFacingRight && horizontalMovement > 0)
        {
            isFacingRight = !isFacingRight;
            Vector3 ls = transform.localScale;
            ls.x *= -1f;
            transform.localScale = ls;

            if (rb.linearVelocity.y == 0f)
            {
                smoke.Play();
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(groundCheckPos.position, groundCheckSize);
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(wallCheckPos.position, wallCheckSize);
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(ceilingCheckPos.position, ceilingCheckSize);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Interactable"))
        {
            nearLadder = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Interactable"))
        {
            nearLadder = false;
        }
    }
}