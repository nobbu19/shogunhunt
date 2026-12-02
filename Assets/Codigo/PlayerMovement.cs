using UnityEngine;


[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    // mostrar la municion
    public int ShotsLeft => shotsLeft;
    public int MaxShots => maxShots;

    [Header("Movimiento")]
    // velocidad normal del jugador
    [SerializeField] private float speed = 10f;
    // imagen del jugador 
    [SerializeField] private SpriteRenderer spriteRenderer;
    // controla las animaciones
    [SerializeField] private Animator animator;

    [Header("Dash")]
    // tecla para hacer el dash
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;
    // que tan rapido va durante el dash
    [SerializeField] private float dashSpeed = 30f;
    // cuantos segundos dura el dash
    [SerializeField] private float dashDuration = 0.2f;
    // segundos de espera antes de poder usar otro dash
    [SerializeField] private float dashCooldown = 1f;

    [Header("Efecto del dash")]
    // color de las imagenes fantasma (azul transparente)
    [SerializeField] private Color afterImageColor = new Color(0.4f, 0.6f, 1f, 0.6f);
    // cada cuantos segundos aparece un fantasma
    [SerializeField] private float afterImageInterval = 0.02f;
    // cuanto tarda el fantasma en desaparecer
    [SerializeField] private float afterImageFade = 0.25f;
    // estela que deja el jugador al moverse rapido (prubea con un trail renderer)
    [SerializeField] private TrailRenderer trail;
    //  cuantos segundos dura el efecto de distorsion del dash
    [SerializeField] private float stretch = 1.3f;

    [Header("Disparo")]
    // tecla para disparar
    [SerializeField] private KeyCode shootKey = KeyCode.J;
    // el proyectil que se va a crear 
    [SerializeField] private Projectile projectilePrefab;
    // distancia delante del jugador donde nace para que no choque con el jugador
    [SerializeField] private float spawnOffset = 0.5f;
    // municion maxima
    [SerializeField] private int maxShots = 3;

    
    private Rigidbody2D rb;
    // direccion que marcan las teclas en este momento
    private Vector2 input;
    // hacia donde mira el jugador (empieza mirando abajo) evitar que el jugador dispare hacia arriba si no se mueve 
    private Vector2 facing = Vector2.right;

    // true mientras el dash esta activo
    private bool isDashing;
    // tiempo que le queda al dash actual
    private float dashTimer;
    // tiempo que falta para poder hacer otro dash
    private float cooldownTimer;
    // direccion fija que se usa durante el dash
    private Vector2 dashDirection;

    // tiempo que falta para crear el siguiente fantasma
    private float afterImageTimer;
    // tamaño original del sprite para poder restaurarlo
    private Vector3 baseScale;

    // municion que le queda al jugador
    private int shotsLeft;

    //  se llama al iniciar el juego
    private static readonly int IsDashingHash = Animator.StringToHash("IsDashing");
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int FacingUpHash = Animator.StringToHash("FacingUp");

   
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        // si  busca en los hijos para evitar errores 
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // se guarda el tamaño original y se llena la municion
        baseScale = spriteRenderer.transform.localScale;
        shotsLeft = maxShots;
    }

    // se ejecuta cada frame, aqui se lee el teclado
    void Update()
    {
        // si el juego esta en pausa no se hace nada 
        if (Time.timeScale == 0f) return;

        // el cooldown baja con el tiempo
        cooldownTimer -= Time.deltaTime;

        // mientras dura el dash no se lee input ni se dispara evitar el bug  que comento rodrigo
        if (isDashing)
        {
            dashTimer -= Time.deltaTime;

            // cada cierto tiempo se crea un fantasma
            afterImageTimer -= Time.deltaTime;
            if (afterImageTimer <= 0f)
            {
                SpawnAfterImage();
                afterImageTimer = afterImageInterval;
            }

            // cuando se acaba el tiempo termina el dash
            if (dashTimer <= 0f) EndDash();
            return;
        }

        // lee las teclas (-1, 0 o 1) sin suavizado ayuda en animaciones y evita que el jugador se mueva en diagonal mas rapido
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");

        // 8 direcciones; normalizado para que las diagonales no sean mas rapidas
        input = new Vector2(x, y).normalized;

        // si se esta moviendo se guarda hacia donde mira
        if (input != Vector2.zero) facing = input;

        // voltea el sprite segun la direccion horizontal
        if (x > 0) spriteRenderer.flipX = false;
        else if (x < 0) spriteRenderer.flipX = true;

        UpdateAnimator();

        // dash: tecla presionada y cooldown terminado
        if (Input.GetKeyDown(dashKey) && cooldownTimer <= 0f)
            StartDash();

        // disparo: tecla presionada y con municion
        if (Input.GetKeyDown(shootKey) && shotsLeft > 0)
            Shoot();
    }

    //  aqui se mueve el cuerpo
    void FixedUpdate()
    {
        
        // si esta en dash va rapido en su direccion
        if (isDashing)
        {
            rb.linearVelocity = dashDirection * dashSpeed;
        }
        // si no, se mueve a velocidad normal
        else
        {
            rb.linearVelocity = input * speed;
        }
    }

    // ---------- game over al tocar un enemigo ----------
    void OnCollisionEnter2D(Collision2D collision)
    {
        

        // si choca con un enemigo se muestra la pantalla de game over
        if (collision.gameObject.CompareTag("Enemy") && GameOverManager.Instance != null)
            GameOverManager.Instance.ShowGameOver(); // o .Restart() para reinicio inmediato
    }

    // le avisa al animator que animacion usar
    private void UpdateAnimator()
    {
        if (animator == null) return;

        // true si se esta moviendo
        animator.SetBool(IsMovingHash, input != Vector2.zero);
        // true si mira hacia arriba o en diagonal hacia arriba
        animator.SetBool(FacingUpHash, facing.y > 0f);
    }

    // ---------- dash ----------
    private void StartDash()
    {
        isDashing = true;
        dashTimer = dashDuration;

        // si no se esta moviendo, dashea hacia donde mira
       
        if (input != Vector2.zero)
        {
            dashDirection = input;
        }
        // si esta quieto, dashea hacia donde mira
        else
        {
            dashDirection = facing;
        }

        if (animator != null) animator.SetBool(IsDashingHash, true);

        // primer fantasma al empezar
        SpawnAfterImage();
        afterImageTimer = afterImageInterval;

        // activa la estela, la distorsion de pantalla y el estiramiento
        if (trail != null) trail.emitting = true;
        if (DashDistortion.Instance != null) DashDistortion.Instance.Pulse();
        ApplyStretch(true);
    }

    private void EndDash()
    {
        isDashing = false;

        // empieza la espera para el proximo dash
        cooldownTimer = dashCooldown;

        if (animator != null) animator.SetBool(IsDashingHash, false);

 
    }

    // crea una copia transparente del sprite que se va desvaneciendo
    private void SpawnAfterImage()
    {// Crea un objeto llamado "AfterImage", le agrega el componente AfterImage y lo inicializa para generar una estela del personaje que se desvanece con el tiempo.
        //Init recibe el spriteRenderer del jugador, el color de la estela y el tiempo que tarda en desaparecer.
        GameObject go = new GameObject("AfterImage");
        go.AddComponent<AfterImage>().Init(spriteRenderer, afterImageColor, afterImageFade);
    }

    // estira o restaura el sprite (efecto de velocidad)
    private void ApplyStretch(bool on)
    {
        Transform t = spriteRenderer.transform;

        // no escalar el objeto que tiene el collider
        if (t == transform) return;

        // si se apaga, vuelve al tamaño original ! negacion
        if (!on) { t.localScale = baseScale; return; }

        // Comprueba si el movimiento es más horizontal que vertical.
        // Si es horizontal, estira el objeto a lo ancho; si es vertical, lo estira a lo alto.
        bool horizontal = Mathf.Abs(dashDirection.x) >= Mathf.Abs(dashDirection.y);

        if (horizontal)
        {
            t.localScale = new Vector3(baseScale.x * stretch, baseScale.y / stretch, baseScale.z);
        }
        else
        {
            t.localScale = new Vector3(baseScale.x / stretch, baseScale.y * stretch, baseScale.z);
        }
    }

    // ---------- disparo ----------
    private void Shoot()
    {
        // gasta una bala
        shotsLeft--;

        // el proyectil nace un poco delante del jugador
        Vector3 spawnPos = transform.position + (Vector3)(facing * spawnOffset);
        Projectile p = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);

        // le dice al proyectil hacia donde ir
        p.Init(facing);

        // muestra la municion en la consola
        Debug.Log($"Disparos restantes: {shotsLeft}");

        // activa la animacion de disparo
        if (animator != null) animator.SetTrigger("Shoot");
    }
}