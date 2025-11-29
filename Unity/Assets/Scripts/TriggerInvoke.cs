using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class TriggerInvoke : MonoBehaviour
{
    public UnityEvent eventInvoke;
    public string tagName;
    // Start is called before the first frame update
    void OnTriggerEnter(Collider other) 
    {
        if (other.gameObject.tag == tagName)
        {
            eventInvoke.Invoke();
            this.gameObject.SetActive(false);
        }
    }
}
