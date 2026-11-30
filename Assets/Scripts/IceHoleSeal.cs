using UnityEngine;

public class IceHoleSeal : MonoBehaviour
{
    [Header("Referencias")]
    public Transform sealContainer;       // El objeto hijo "FocaEmergente"
    public Transform playerTransform;     // Se busca automáticamente

    [Header("Activación al Acercarse")]
    public float triggerDistance = 16f;   // Distancia en metros a la que asoma la foca (menos antelación)
    public float hiddenLocalY = -1.6f;    // Altura oculta bajo el hielo
    public float emergedLocalY = 0.25f;   // Altura erguida asomando del agujero
    public float emergeSpeed = 8.5f;      // Velocidad al salir del agua

    [Header("Movimiento en el Agujero")]
    public float bobSpeed = 3.5f;         // Ritmo del balanceo en el agua
    public float bobAmount = 0.05f;       // Amplitud vertical del balanceo

    private bool hasEmerged = false;
    private float currentLocalY;
    private float bobTimer = 0f;
    private Vector3 containerBaseLocalPos;

    void Start()
    {
        if (playerTransform == null)
        {
            SealController player = FindAnyObjectByType<SealController>();
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        if (sealContainer != null)
        {
            containerBaseLocalPos = sealContainer.localPosition;
            currentLocalY = hiddenLocalY;
            sealContainer.localPosition = new Vector3(
                containerBaseLocalPos.x,
                currentLocalY,
                containerBaseLocalPos.z
            );
        }

        // Ajustamos la altura Y del agujero exactamente a la superficie superior de la nieve
        SnapToTrackSurface();
    }

    void SnapToTrackSurface()
    {
        float surfaceY = 0.5f;

        if (transform.parent != null)
        {
            Transform suelo = transform.parent.Find("Suelo");
            if (suelo != null)
            {
                surfaceY = suelo.position.y + (suelo.lossyScale.y * 0.5f);
            }
            else
            {
                surfaceY = transform.parent.position.y + 0.5f;
            }
        }

        transform.position = new Vector3(
            transform.position.x,
            surfaceY + 0.005f,
            transform.position.z
        );
    }

    void Update()
    {
        if (sealContainer == null || playerTransform == null) return;

        float distanceZ = transform.position.z - playerTransform.position.z;

        // Solo empieza a subir cuando la foca jugadora está a menos de triggerDistance metros
        if (!hasEmerged && distanceZ <= triggerDistance && distanceZ > -2f)
        {
            hasEmerged = true;
        }

        if (hasEmerged)
        {
            // Sube recta desde debajo del agujero hasta su altura final
            currentLocalY = Mathf.Lerp(currentLocalY, emergedLocalY, Time.deltaTime * emergeSpeed);

            // Una vez arriba, hace un leve balanceo flotando en el agua
            float bobOffset = 0f;
            if (Mathf.Abs(currentLocalY - emergedLocalY) < 0.15f)
            {
                bobTimer += Time.deltaTime * bobSpeed;
                bobOffset = Mathf.Sin(bobTimer) * bobAmount;
            }

            sealContainer.localPosition = new Vector3(
                containerBaseLocalPos.x,
                currentLocalY + bobOffset,
                containerBaseLocalPos.z
            );
        }
    }
}