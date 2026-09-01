using System;
using System.IO;
using UnityEngine;

public static class WavUtility
{
    public static byte[] FromAudioClip(float[] samples, int sampleRate)
    {
        MemoryStream stream = new MemoryStream();

        int sampleCount = samples.Length;
        int byteCount = sampleCount * 2;

        // HEADER WAV
        WriteString(stream, "RIFF");
        WriteInt(stream, 36 + byteCount);
        WriteString(stream, "WAVE");

        WriteString(stream, "fmt ");
        WriteInt(stream, 16);
        WriteShort(stream, 1); // PCM
        WriteShort(stream, 1); // Mono
        WriteInt(stream, sampleRate);
        WriteInt(stream, sampleRate * 2);
        WriteShort(stream, 2);
        WriteShort(stream, 16);

        WriteString(stream, "data");
        WriteInt(stream, byteCount);

        // DADOS
        foreach (var sample in samples)
        {
            short intSample = (short)(sample * short.MaxValue);
            byte[] bytes = BitConverter.GetBytes(intSample);
            stream.Write(bytes, 0, bytes.Length);
        }

        return stream.ToArray();
    }

    static void WriteString(Stream stream, string value)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
    }

    static void WriteInt(Stream stream, int value)
    {
        byte[] bytes = BitConverter.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
    }

    static void WriteShort(Stream stream, short value)
    {
        byte[] bytes = BitConverter.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
    }
}