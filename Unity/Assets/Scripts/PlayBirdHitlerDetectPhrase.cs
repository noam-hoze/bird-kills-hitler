using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
public class PlayBirdHitlerDetectPhrase : MonoBehaviour
{
    public AK.Wwise.Event detectPhrase1;
    public AK.Wwise.Event detectPhrase2;
    private int state = 1;
    
    void Start()
    {
       
    }
    void Update()
    {
        if (Input.GetMouseButtonDown(0)) 
        {
            switch(state) 
            {
                case 1:
                    detectPhrase1.Post(gameObject);
                    break;
                case 2:
                    detectPhrase2.Post(gameObject);
                    break;   
                default:
                   
                    //StartCoroutine(SetVolumeAutomationWithDelay());    
                    break;
            }
            //Advance state so the next bird phrase will be shot 
            state++; 
        }
    }

    private IEnumerator SetVolumeAutomationWithDelay()
    {
        AkSoundEngine.SetRTPCValue("volume_automation", 50);
        yield return new WaitForSeconds(2f);
        AkSoundEngine.SetRTPCValue("volume_automation", 0);
    }
}