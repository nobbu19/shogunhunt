
using UnityEngine;

public class EnemyGuard : MonoBehaviour
{
    // configura los puntos, la velocidad y el tiempo de espera de la patrulla
    [Header("Patrulla")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float waitTime = 1f;

    // configura la distancia, el ángulo y la dirección del cono de visión
    [Header("Visión")]
    [SerializeField] private Transform lightPivot;
    [SerializeField] private float viewDistance = 5f;
    [SerializeField, Range(10f, 180f)] private float viewAngle = 60f;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private Vector2 startFacing = Vector2.down;
    [SerializeField] private float turnSpeed = 180f; // velocidad de giro del cono en grados por segundo

    // guarda la referencia al jugador
    private Transform player;

    // guarda la dirección actual y la dirección hacia donde debe girar el cono
    private Vector2 facing;
    private Vector2 targetFacing;

    // guarda el punto de patrulla actual y el tiempo de espera
    private int index;
    private float waitTimer;

    void Awake()
    {
        // establece la dirección inicial del cono de visión
        facing = startFacing.normalized;
        targetFacing = facing;

        // busca al jugador mediante su etiqueta y guarda su posición
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        // ejecuta el movimiento de patrulla, gira el cono y actualiza la luz
        Patrol();
        RotateFacing();
        UpdateLight();

        // detiene la comprobación si no se encontró al jugador
        if (player == null) return;

        // comprueba si el enemigo ve al jugador y avisa al administrador de detección
        if (CanSeePlayer() && DetectionMeter.Instance != null)
            DetectionMeter.Instance.ReportSeen();
    }

    private void Patrol()
    {
        // comprueba si existen puntos de patrulla asignados
        if (waypoints == null || waypoints.Length == 0) return;

        // controla el tiempo de espera antes de continuar la patrulla
        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;

            // mientras espera, prepara la dirección hacia el siguiente punto
            Vector2 toNext = (Vector2)waypoints[index].position - (Vector2)transform.position;
            if (toNext.sqrMagnitude > 0.0001f) targetFacing = toNext.normalized;
            return;
        }

        // obtiene la posición del siguiente punto y calcula la dirección hacia él
        Vector2 target = waypoints[index].position;
        Vector2 pos = transform.position;
        Vector2 dir = target - pos;

        // comprueba si todavía falta distancia para llegar al punto
        if (dir.magnitude > 0.05f)
        {
            // actualiza la dirección y mueve al enemigo hacia el punto de patrulla
            targetFacing = dir.normalized;
            transform.position = Vector2.MoveTowards(pos, target, speed * Time.deltaTime);
        }
        else
        {
            // cambia al siguiente punto y activa el tiempo de espera
            index = (index + 1) % waypoints.Length;
            waitTimer = waitTime;
        }
    }

    // gira el cono poco a poco hacia la dirección del siguiente punto
    private void RotateFacing()
    {
        // convierte la dirección actual y la dirección objetivo en ángulos
        float current = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        float target = Mathf.Atan2(targetFacing.y, targetFacing.x) * Mathf.Rad2Deg;

        // calcula el siguiente ángulo según la velocidad de giro
        float next = Mathf.MoveTowardsAngle(current, target, turnSpeed * Time.deltaTime);

        // actualiza la dirección del cono usando el nuevo ángulo
        facing = new Vector2(Mathf.Cos(next * Mathf.Deg2Rad), Mathf.Sin(next * Mathf.Deg2Rad));
    }

    private bool CanSeePlayer()
    {
        // calcula la dirección y distancia entre el enemigo y el jugador
        Vector2 toPlayer = player.position - transform.position;

        // comprueba si el jugador está fuera del alcance de visión
        if (toPlayer.magnitude > viewDistance) return false;

        // comprueba si el jugador está fuera del ángulo del cono de visión
        if (Vector2.Angle(facing, toPlayer) > viewAngle * 0.5f) return false;

        // comprueba si una pared u otro obstáculo bloquea la visión
        if (Physics2D.Raycast(transform.position, toPlayer.normalized, toPlayer.magnitude, obstacleMask))
            return false;

        // devuelve verdadero si el jugador está dentro del cono y no hay obstáculos
        return true;
    }

    private void UpdateLight()
    {
        // comprueba si existe una luz asignada
        if (lightPivot == null) return;

        // calcula el ángulo necesario para orientar la luz hacia la dirección del cono
        float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg - 90f;

        // gira la luz para que coincida con la dirección de visión del enemigo
        lightPivot.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // dibuja en el editor el cono de visión y la ruta de patrulla
    void OnDrawGizmos()
    {
        // obtiene la dirección actual del cono durante el juego o utiliza la dirección inicial
        Vector3 dir = Application.isPlaying ? (Vector3)facing : (Vector3)startFacing.normalized;

        // obtiene la posición del enemigo y la mitad del ángulo de visión
        Vector3 pos = transform.position;
        float half = viewAngle * 0.5f;

        // utiliza el color amarillo para representar el cono de visión
        Gizmos.color = Color.yellow;

        // calcula el primer extremo del cono y dibuja su primera línea
        Vector3 prev = pos + Quaternion.Euler(0, 0, half) * dir * viewDistance;
        Gizmos.DrawLine(pos, prev);

        // divide el cono en varios segmentos para dibujar sus bordes
        int steps = 20;
        for (int i = 1; i <= steps; i++)
        {
            // calcula el ángulo de cada segmento
            float a = Mathf.Lerp(half, -half, i / (float)steps);

            // calcula la posición del siguiente punto y dibuja una línea
            Vector3 p = pos + Quaternion.Euler(0, 0, a) * dir * viewDistance;
            Gizmos.DrawLine(prev, p);
            prev = p;
        }

        // cierra el cono de visión dibujando su última línea
        Gizmos.DrawLine(pos, prev);

        // comprueba si existen puntos de patrulla para dibujar la ruta
        if (waypoints == null) return;

        // utiliza el color celeste para representar la ruta de patrulla
        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            // ignora los puntos que no tienen una posición asignada
            if (waypoints[i] == null) continue;

            // dibuja un círculo en cada punto de patrulla
            Gizmos.DrawWireSphere(waypoints[i].position, 0.15f);

            // obtiene el siguiente punto y dibuja una línea que conecta ambos puntos
            Transform next = waypoints[(i + 1) % waypoints.Length];
            if (next != null) Gizmos.DrawLine(waypoints[i].position, next.position);
        }
    }
}
