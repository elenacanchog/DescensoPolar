using System;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Objetivo a seguir")]
    public Transform target;          // Aquí conectaremos a la Foca

    [Header("Ajustes de Cámara en Partida")]
    public Vector3 offset = new Vector3(0f, 4.6f, -8.5f); // Distancia respecto a la foca
    public float sideSmoothness = 5f; // Suavidad al seguir el giro lateral

    [Header("Plano en Pantalla de Inicio")]
    public Vector3 showcaseOffset = new Vector3(0.95f, 1.85f, 4.90f);
    public float showcaseLookHeight = -0.55f;

    private enum CameraMode { Gameplay, MenuShowcase, TransitionToPlay }
    private CameraMode currentMode = CameraMode.Gameplay;

    private Vector3 gameplayOffset;
    private float gameplayBaseY;
    private Quaternion gameplayRotation;

    private Transform auroraTransform;
    private Vector3 auroraBasePos;
    private Quaternion auroraBaseRot;
    private bool auroraSaved = false;

    private float transitionTimer;
    private float transitionDuration = 0.9f;
    private Vector3 transitionStartPos;
    private Action onTransitionComplete;

    void Awake()
    {
        gameplayOffset = offset;
        gameplayBaseY = transform.position.y;
        gameplayRotation = transform.rotation;

        GameObject auroraObj = GameObject.Find("AurorasBoreales");
        if (auroraObj != null)
        {
            auroraTransform = auroraObj.transform;
        }
    }

    public void EnterMenuShowcase()
    {
        currentMode = CameraMode.MenuShowcase;
        if (target != null)
        {
            Vector3 startPos = target.position + showcaseOffset;
            transform.position = startPos;
            Vector3 lookPoint = target.position + Vector3.up * showcaseLookHeight;
            transform.rotation = Quaternion.LookRotation(lookPoint - startPos);
        }
    }

    public void SnapToGameplay()
    {
        currentMode = CameraMode.Gameplay;
        RestoreAuroraPosition();
        if (target != null)
        {
            transform.position = new Vector3(
                target.position.x + gameplayOffset.x,
                gameplayBaseY,
                target.position.z + gameplayOffset.z
            );
            transform.rotation = gameplayRotation;
        }
    }

    public void StartTransitionToGameplay(float duration, Action onComplete)
    {
        currentMode = CameraMode.TransitionToPlay;
        RestoreAuroraPosition();
        transitionDuration = Mathf.Max(0.1f, duration);
        transitionTimer = 0f;
        transitionStartPos = transform.position;
        onTransitionComplete = onComplete;
    }

    void RestoreAuroraPosition()
    {
        if (auroraTransform != null && auroraSaved)
        {
            auroraTransform.position = auroraBasePos;
            auroraTransform.rotation = auroraBaseRot;
            auroraSaved = false;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (currentMode == CameraMode.MenuShowcase)
        {
            float swayX = Mathf.Sin(Time.unscaledTime * 1.4f) * 0.18f;
            float swayY = Mathf.Cos(Time.unscaledTime * 1.8f) * 0.05f;

            Vector3 camPos = target.position + showcaseOffset + new Vector3(swayX, swayY, 0f);
            Vector3 lookPoint = target.position + Vector3.up * showcaseLookHeight;

            transform.position = camPos;
            transform.rotation = Quaternion.LookRotation(lookPoint - camPos);

            // Coloca las auroras detrás del bosque mientras la cámara enfoca de frente a la foca
            if (auroraTransform != null)
            {
                if (!auroraSaved)
                {
                    auroraBasePos = auroraTransform.position;
                    auroraBaseRot = auroraTransform.rotation;
                    auroraSaved = true;
                }

                float distZ = Mathf.Abs(auroraBasePos.z - target.position.z);
                if (distZ < 40f) distZ = 160f;
                auroraTransform.position = new Vector3(auroraBasePos.x, auroraBasePos.y, target.position.z - distZ);
                auroraTransform.rotation = Quaternion.Euler(0f, 180f, 0f) * auroraBaseRot;
            }
        }
        else if (currentMode == CameraMode.TransitionToPlay)
        {
            transitionTimer += Time.deltaTime;
            float t = Mathf.Clamp01(transitionTimer / transitionDuration);
            float ease = t * t * (3f - 2f * t);

            Vector3 endPos = new Vector3(
                target.position.x + gameplayOffset.x,
                gameplayBaseY,
                target.position.z + gameplayOffset.z
            );

            Vector3 arcPos = Vector3.Lerp(transitionStartPos, endPos, ease);
            arcPos.x += Mathf.Sin(ease * Mathf.PI) * 3.3f;
            transform.position = arcPos;

            Vector3 lookPoint = target.position + Vector3.up * showcaseLookHeight;
            Quaternion lookAtSeal = Quaternion.LookRotation(lookPoint - arcPos);
            transform.rotation = Quaternion.Slerp(lookAtSeal, gameplayRotation, ease);

            if (t >= 1f)
            {
                currentMode = CameraMode.Gameplay;
                transform.position = endPos;
                transform.rotation = gameplayRotation;
                onTransitionComplete?.Invoke();
            }
        }
        else
        {
            float targetX = Mathf.Lerp(transform.position.x, target.position.x + gameplayOffset.x, sideSmoothness * Time.deltaTime);
            float targetY = gameplayBaseY;
            float targetZ = target.position.z + gameplayOffset.z;

            transform.position = new Vector3(targetX, targetY, targetZ);
            transform.rotation = gameplayRotation;
        }
    }
}