using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Camera : MonoBehaviour
{
     public RawImage background;
    WebCamTexture webcam;

    // Start is called before the first frame update
    void Start()
    {
           webcam = new WebCamTexture();
        background.texture = webcam;
        webcam.Play();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
