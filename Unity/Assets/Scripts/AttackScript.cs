using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using Unity.VisualScripting;
using UnityEngine;

public class AttackScript : MonoBehaviour
{
    public Transform leftHandPos, rightHandPos, leftHandTarget, rightHandTarget, saxTransform;
    public FirstPersonController fpsController;
    float idleRotClamp, playRotClamp;
    Vector3 saxIdlePosition, saxPlayPosition;
    Quaternion saxIdleRot, saxPlayRot;
    public GameObject projectile;
    public Transform shootPos;
    public float coolDownTime = 3f, saxMoveSpeed = 2.6f;
    float coolDown;

    public Animator anim;
    float speed;
    Vector3 previousPos;
    
    // Start is called before the first frame update
    void Start()
    {

        previousPos = transform.position;

        saxIdlePosition = saxTransform.localPosition;
        saxIdleRot = saxTransform.localRotation;

        saxPlayPosition = new Vector3(-0.106f, 1.08f, 0.91f);
        saxPlayRot = Quaternion.Euler(1.89f, 83.5f, -211.2f);

        idleRotClamp = fpsController.TopClamp;
        playRotClamp = 40;
    }

    // Update is called once per frame
    void Update()
    {
        leftHandTarget.position = leftHandPos.position;
        leftHandTarget.rotation = leftHandPos.rotation;
        rightHandTarget.position = rightHandPos.position;
        rightHandTarget.rotation = rightHandPos.rotation;

        coolDown -= Time.deltaTime;

        if (Input.GetMouseButtonDown(0))
        {
            coolDown = coolDownTime;
            GameObject projectilePrefab = Instantiate(projectile, shootPos.position, shootPos.rotation);

            Rigidbody rb = projectilePrefab.GetComponent<Rigidbody>();
            rb.AddForce(projectilePrefab.transform.forward * 18f, ForceMode.Impulse);

            // Update phrase spatialization to track this new projectile
            CombatMusicController controller = FindObjectOfType<CombatMusicController>();
            if (controller != null)
            {
                controller.UpdatePhraseProjectile(projectilePrefab);
            }

            StartCoroutine(LerpSaxAnim());
        }

        speed = Vector3.Distance(transform.position, previousPos) / Time.deltaTime;
        anim.SetFloat("Speed", speed);

        previousPos = transform.position;
    }

    IEnumerator LerpSaxAnim()
    {
        float lerp = 0;

        fpsController.TopClamp = playRotClamp;

        while (lerp < 1)
        {
            lerp += saxMoveSpeed * Time.deltaTime;

            saxTransform.localPosition = Vector3.Lerp(saxIdlePosition, saxPlayPosition, lerp);
            saxTransform.localRotation = Quaternion.Lerp(saxIdleRot, saxPlayRot, lerp);

            yield return null;
        }

        
        yield return new WaitForSeconds (2f);
        lerp = 0;

        while (lerp < 1)
        {
            lerp += saxMoveSpeed * Time.deltaTime;

            saxTransform.localPosition = Vector3.Lerp(saxPlayPosition, saxIdlePosition, lerp);
            saxTransform.localRotation = Quaternion.Lerp(saxPlayRot, saxIdleRot, lerp);

            yield return null;
        }

        fpsController.TopClamp = idleRotClamp;
    }
}

