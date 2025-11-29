using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjectileScript : MonoBehaviour
{
    public ParticleSystem particle;

    // Start is called before the first frame update
    void Start()
    {
        particle.transform.parent = null;
    }

    // Update is called once per frame
    void Update()
    {
        particle.transform.position = transform.position;
    }

    void OnCollisionEnter(Collision other)
    {
        Destroy(this.gameObject);
        particle.Stop();
        Destroy(particle.gameObject, 1f);
    }
}
