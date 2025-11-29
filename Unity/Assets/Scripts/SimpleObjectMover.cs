using UnityEngine;

public class SimpleObjectMover : MonoBehaviour
{
    public Vector3 positionA = new Vector3(154.72f, 0.32f, 19.37f);
    public Vector3 positionB = new Vector3(64.03f, -0.09f, 36.6f);
    public float speed = 0.1f;
    public bool movingToB = true;

    void Update()
    {
        if (movingToB)
        {
            transform.position = Vector3.MoveTowards(transform.position, positionB, speed * Time.deltaTime);
            if (transform.position == positionB)
                movingToB = false;
        }
        else
        {
            transform.position = Vector3.MoveTowards(transform.position, positionA, speed * Time.deltaTime);
            if (transform.position == positionA)
                movingToB = true;
        }
    }
} 