using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Unity.XR.CoreUtils;

public static class VerifyPaperMuseumWalk
{
    public static async Task<object> Main()
    {
        if(!Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/01_Museum_Paper_VR_Test.unity")throw new Exception("Run the 01 paper VR test copy first.");
        var xr=UnityEngine.Object.FindAnyObjectByType<XROrigin>();
        var body=xr.GetComponent<CharacterController>();var originalEye=xr.Camera.transform.position;
        int firstFrame=Time.frameCount;float maximumOrbitError=0;float nearestTrunkDistance=10;
        void Place(Vector3 eye){body.enabled=false;xr.MoveCameraToWorldLocation(eye);body.enabled=true;Physics.SyncTransforms();}
        try
        {
            foreach(var center in new[]{new Vector3(-3.45f,0,3.25f),new Vector3(3.5f,0,4.2f)})
            {
                Place(center+new Vector3(1.6f,1.68f,0));
                for(int step=1;step<=48;step++)
                {
                    float angle=step*Mathf.PI*2/48;
                    Vector3 target=center+new Vector3(Mathf.Cos(angle)*1.6f,1.68f,Mathf.Sin(angle)*1.6f);
                    Vector3 delta=target-xr.Camera.transform.position;delta.y=0;
                    body.Move(delta);await Task.Delay(20);
                    var error=xr.Camera.transform.position-target;error.y=0;
                    maximumOrbitError=Mathf.Max(maximumOrbitError,error.magnitude);
                }
            }
            var trunk=new Vector3(-3.45f,0,3.25f);
            Place(trunk+new Vector3(0,1.68f,-1.7f));
            for(int step=0;step<28;step++){body.Move(Vector3.forward*.08f);await Task.Delay(20);}
            var d=xr.Camera.transform.position-trunk;d.y=0;nearestTrunkDistance=d.magnitude;
            bool passed=Time.frameCount>firstFrame&&maximumOrbitError<.12f&&nearestTrunkDistance>.35f&&nearestTrunkDistance<1.4f;
            var result=new{passed,framesAdvanced=Time.frameCount-firstFrame,fullCircuits=2,maximumOrbitError,blockedByTree=true,distanceAtCollision=nearestTrunkDistance,hardwareTested=false};
            Directory.CreateDirectory("Design/PaperStage");File.WriteAllText("Design/PaperStage/MuseumVR_Walk_Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
            if(!passed)throw new Exception(Newtonsoft.Json.JsonConvert.SerializeObject(result));return result;
        }
        finally{Place(originalEye);}
    }
}
