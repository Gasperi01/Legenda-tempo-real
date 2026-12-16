using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Android;

public class CameraAoVivo : MonoBehaviour
{
     public RawImage background;
    WebCamTexture webcam;

    void Start()
    {
    if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
    Permission.RequestUserPermission(Permission.Camera);

        webcam = new WebCamTexture();
        background.texture = webcam;
        webcam.Play();
        
    }

    void Update()
    {
        
    }
}
