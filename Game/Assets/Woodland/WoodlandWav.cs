using System;
using System.IO;
using UnityEngine;

// Local PCM wavs from the ithappy packs. Unity's importer stays the fallback.
static class WoodlandWav
{
    public static AudioClip Load(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        try { return Read(File.ReadAllBytes(path),Path.GetFileNameWithoutExtension(path)); }
        catch (Exception) { return null; }
    }

    static AudioClip Read(byte[] raw, string name)
    {
        if (raw.Length < 44 || raw[0] != 'R' || raw[1] != 'I' || raw[2] != 'F' || raw[3] != 'F') return null;
        int channels = 0, rate = 0, bits = 0, dataAt = 0, dataSize = 0;
        int pos = 12;
        while (pos+8 <= raw.Length)
        {
            int size = BitConverter.ToInt32(raw,pos+4);
            if (size < 0 || pos+8+size > raw.Length) return null;
            if (raw[pos] == 'f' && raw[pos+1] == 'm' && raw[pos+2] == 't' && raw[pos+3] == ' ')
            {
                int format = BitConverter.ToInt16(raw,pos+8);
                channels = BitConverter.ToInt16(raw,pos+10);
                rate = BitConverter.ToInt32(raw,pos+12);
                bits = BitConverter.ToInt16(raw,pos+22);
                if (format != 1 || channels < 1 || rate < 8000 || bits is not (16 or 24)) return null;
            }
            else if (raw[pos] == 'd' && raw[pos+1] == 'a' && raw[pos+2] == 't' && raw[pos+3] == 'a')
            {
                dataAt = pos+8;
                dataSize = size;
                break;
            }
            pos += 8+size+(size&1);
        }
        if (channels == 0 || dataSize <= 0) return null;
        int stride = bits/8;
        int frames = dataSize/(stride*channels);
        if (frames <= 0) return null;
        var samples = new float[frames*channels];
        int i = dataAt;
        for (int s=0; s<samples.Length; s++, i += stride)
            samples[s] = bits == 16
                ? BitConverter.ToInt16(raw,i)/32768f
                : Sample24(raw,i);
        var clip = AudioClip.Create(name,frames,channels,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    static float Sample24(byte[] raw, int i)
    {
        int value = raw[i] | (raw[i+1]<<8) | (raw[i+2]<<16);
        if ((value & 0x800000) != 0) value |= unchecked((int)0xFF000000);
        return value/8388608f;
    }
}
