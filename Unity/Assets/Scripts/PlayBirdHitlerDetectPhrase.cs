using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
public class PlayBirdHitlerDetectPhrase : MonoBehaviour
{
    public AK.Wwise.Event detectPhrase1;
    public AK.Wwise.Event detectPhrase2;
    private static int nextState = 1; // alternate phrases across spawned projectiles
    
    void Start()
    {
        // Post as soon as the projectile spawns so attenuation follows the ball
        PostNextPhrase();
    }

    private IEnumerator SetVolumeAutomationWithDelay()
    {
        AkSoundEngine.SetRTPCValue("volume_automation", 50);
        yield return new WaitForSeconds(2f);
        AkSoundEngine.SetRTPCValue("volume_automation", 0);
    }

    private void PostNextPhrase()
    {
        switch (nextState)
        {
            case 1:
                detectPhrase1?.Post(gameObject);
                break;
            case 2:
                detectPhrase2?.Post(gameObject);
                break;
            default:
                detectPhrase1?.Post(gameObject);
                break;
        }

        // advance state for the next projectile
        nextState = nextState == 1 ? 2 : 1;
    }
}
