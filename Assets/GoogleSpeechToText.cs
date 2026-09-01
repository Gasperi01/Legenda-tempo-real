using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class GoogleSpeechTest : MonoBehaviour
{
    [Header("Google API")]
    public string apiKey = "AIzaSyAwxIcQO7xKMHp3ipaOgJRzo_5F5GHSLnQ";

    private void Start()
    {
        StartCoroutine(SendAudio());
    }

    IEnumerator SendAudio()
    {
        string path = Path.Combine(Application.streamingAssetsPath, "test.wav");

        byte[] audioBytes = File.ReadAllBytes(path);

        byte[] audioData = new byte[audioBytes.Length - 44];
        Array.Copy(audioBytes, 44, audioData, 0, audioData.Length);

        string base64Audio = Convert.ToBase64String(audioData);

        string json = @"
        {
          ""config"": {
            ""encoding"": ""LINEAR16"",
            ""sampleRateHertz"": 16000,
            ""languageCode"": ""pt-BR""
          },
          ""audio"": {
            ""content"": """ + base64Audio + @"""
          }
        }";

        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(
            "https://speech.googleapis.com/v1/speech:recognize?key=" + apiKey,
            "POST"
        );

        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        Debug.Log(request.downloadHandler.text);

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);
        }
    }
}