using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Android;

public class CameraAoVivo : MonoBehaviour
{
     public RawImage background;
    WebCamTexture webcam;

    // Start is called before the first frame update
    void Start()
    {
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
    Permission.RequestUserPermission(Permission.Camera);

           webcam = new WebCamTexture();
        background.texture = webcam;
        webcam.Play();
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
