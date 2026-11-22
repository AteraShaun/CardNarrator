using System.IO;
using UnityEngine;

namespace CardNarrator.UI
{
    // 音效服务：从 Resources/Generated 加载启动时合成的占位音效，可整体替换
    [RequireComponent(typeof(AudioSource))]
    public class AudioService : MonoBehaviour
    {
        AudioSource _source;

        void Awake() => _source = GetComponent<AudioSource>();

        public void Play(string file)
        {
            if (string.IsNullOrWhiteSpace(file)) return;
            var name = Path.GetFileNameWithoutExtension(file);
            var clip = Resources.Load<AudioClip>("Generated/" + name);
            if (clip != null) _source.PlayOneShot(clip);
            else Debug.LogWarning($"[AudioService] 找不到音效 Generated/{name}");
        }
    }
}
