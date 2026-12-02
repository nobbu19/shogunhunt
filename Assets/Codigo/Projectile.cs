
using UnityEngine;

public class Projectile : MonoBehaviour
{
    // velocidad a la que se mueve el proyectil
    [SerializeField] private float speed = 12f;

    // tiempo que tarda el proyectil en desaparecer
    [SerializeField] private float lifetime = 2f;

    // dirección en la que se mueve el proyectil
    private Vector2 direction;

    public void Init(Vector2 dir)
    {
        // establece la dirección normalizada del proyectil
        direction = dir.normalized;

        // calcula el ángulo de rotación según la dirección del movimiento
        //calcula el ángulo de esa dirección Mathf.Atan2 y mathf.Rad2Deg para convertirlo a grados
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // gira el proyectil para que apunte hacia su dirección de movimiento  Quaternion.Euler hace que el proyectil rote en el eje Z según el ángulo calculado
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // destruye el proyectil después del tiempo establecido
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        // mueve el proyectil constantemente según su dirección y velocidad
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // ignora las colisiones con el jugador y los objetos que sean triggers
        if (other.CompareTag("Player") || other.isTrigger) return;

        if (other.CompareTag("Enemy"))
        {
            // obtiene los componentes encargados de eliminar al enemigo en EnemyPurge.cs
            EnemyPurge purge = other.GetComponent<EnemyPurge>();
            EnemyDeath death = other.GetComponent<EnemyDeath>();

            // elimina al enemigo si tiene el componente de purga
            if (purge != null) purge.Die();

            // ejecuta el efecto de muerte si tiene el componente correspondiente
            else if (death != null) death.Die();   // aquí sale el efecto de muerte

            // elimina al enemigo directamente si no tiene el componente de muerte
            else Destroy(other.gameObject);        // sin EnemyDeath muere sin efecto
        }

        
        Destroy(gameObject);
    }
}
