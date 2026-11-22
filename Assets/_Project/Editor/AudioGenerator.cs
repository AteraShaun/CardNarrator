using System.IO;
using UnityEditor;
using UnityEngine;

namespace CardNarrator.Editor
{
    // 占位音效合成：直接按采样生成 16 位单声道 WAV。
    // shot=噪声枪声 / flip=短噪声 / bell=双频钟声 / chime=三音上行 / drone=低频嗡鸣。
    public static class AudioGenerator
    {
        const int SampleRate = 44100;
        public const string AudioDir = "Assets/_Project/Resources/Generated";

        public static void GenerateAll()
        {
            Directory.CreateDirectory(AudioDir);
            WriteWav("shot", Shot());
            WriteWav("flip", Flip());
            WriteWav("bell", Bell());
            WriteWav("chime", Chime());
            WriteWav("drone", Drone());
        }

        static float[] Shot()
        {
            float dur = 0.35f;
            int n = (int)(SampleRate * dur);
            var s = new float[n];
            var rnd = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                float env = Mathf.Exp(-t * 18f);
                s[i] = noise * env * 0.9f + Mathf.Sin(2f * Mathf.PI * 140f * t) * env * 0.3f;
            }
            return s;
        }

        static float[] Flip()
        {
            int n = SampleRate / 8;
            var s = new float[n];
            var rnd = new System.Random(9);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                s[i] = (float)(rnd.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 40f) * 0.35f;
            }
            return s;
        }

        static float[] Bell()
        {
            float dur = 1.0f;
            int n = (int)(SampleRate * dur);
            var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 4.5f);
                s[i] = (Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 990f * t) * 0.3f) * env;
            }
            return s;
        }

        static float[] Chime()
        {
            var notes = new[] { 523.25f, 659.25f, 783.99f };
            float each = 0.35f;
            int per = (int)(SampleRate * each);
            var s = new float[per * notes.Length];
            for (int k = 0; k < notes.Length; k++)
                for (int i = 0; i < per; i++)
                {
                    float t = i / (float)SampleRate;
                    s[k * per + i] += Mathf.Sin(2f * Mathf.PI * notes[k] * t) * Mathf.Exp(-t * 3f) * 0.5f;
                }
            return s;
        }

        static float[] Drone()
        {
            float dur = 1.6f;
            int n = (int)(SampleRate * dur);
            var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 1.6f);
                float wobble = 1f + 0.25f * Mathf.Sin(2f * Mathf.PI * 3f * t);
                s[i] = Mathf.Sin(2f * Mathf.PI * 110f * wobble * t) * env * 0.5f;
            }
            return s;
        }

        static void WriteWav(string name, float[] samples)
        {
            string path = Path.Combine(AudioDir, name + ".wav");
            File.WriteAllBytes(path, EncodeWav(samples));
        }

        static byte[] EncodeWav(float[] samples)
        {
            // 标准 RIFF/WAVE 头 + PCM 数据
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + samples.Length * 2);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(samples.Length * 2);
            foreach (var s in samples)
                bw.Write((short)Mathf.Clamp(s * 32767f, -32768f, 32767f));
            bw.Flush();
            return ms.ToArray();
        }
    }
}
