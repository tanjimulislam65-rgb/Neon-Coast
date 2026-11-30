using UnityEngine;

namespace NeonCoast
{
    /// <summary>
    /// Three original radio stations, generated in code — no audio files.
    /// Each station is an 8-second looping clip built from sine-wave melodies
    /// over a bass line, with a different scale and tempo per station:
    /// "Neon Wave" (synth), "Solana Latin" (latin groove) and "Bay Lo-Fi"
    /// (mellow beats). Plays in the car and on foot via the phone.
    /// </summary>
    public class RadioManager : MonoBehaviour
    {
        public string CurrentStationName = "NEON WAVE";

        string[] stations = { "NEON WAVE", "SOLANA LATIN", "BAY LO-FI" };
        int currentStation = 0;
        AudioSource source;
        AudioClip[] clips;
        bool playing = false;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0.5f;
            clips = new AudioClip[stations.Length];
            // Neon Wave: minor synth, 132 BPM feel, A minor pentatonic.
            clips[0] = MakeLoop(new float[] { 220f, 261.6f, 329.6f, 392f, 440f, 329.6f, 261.6f, 196f }, 110f, 0.5f);
            // Solana Latin: brighter, 150 BPM feel, C major groove.
            clips[1] = MakeLoop(new float[] { 261.6f, 329.6f, 392f, 523.2f, 392f, 440f, 329.6f, 293.7f }, 130f, 0.35f);
            // Bay Lo-Fi: slow and mellow, 90 BPM feel, F major.
            clips[2] = MakeLoop(new float[] { 174.6f, 220f, 261.6f, 349.2f, 293.7f, 261.6f, 220f, 174.6f }, 87.3f, 0.7f);
            source.clip = clips[0];
        }

        AudioClip MakeLoop(float[] melody, float bassFreq, float brightness)
        {
            int rate = 22050;
            int seconds = 8;
            int len = rate * seconds;
            AudioClip clip = AudioClip.Create("Station", len, 1, rate, false);
            float[] data = new float[len];
            int notes = melody.Length;
            float noteLen = (float)seconds / notes;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / rate;
                int n = Mathf.Min(notes - 1, (int)(t / noteLen));
                float noteT = t - n * noteLen;
                float env = Mathf.Min(1f, noteT * 8f) * (1f - noteT / noteLen * 0.4f);
                float mel = melody[n];
                // Melody: sine + a soft harmonic for body.
                float s = Mathf.Sin(2f * Mathf.PI * mel * t) * 0.32f
                        + Mathf.Sin(2f * Mathf.PI * mel * 2f * t) * 0.1f * brightness;
                // Bass: one octave below the station root, pulsing each beat.
                float beat = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (t * 2f));
                float bass = Mathf.Sin(2f * Mathf.PI * bassFreq * t) * 0.22f * (0.6f + 0.4f * beat);
                // Soft "hat": tiny noise burst on off-beats.
                float hat = 0f;
                float beatPos = (t * 4f) % 1f;
                if (beatPos > 0.5f && beatPos < 0.58f)
                {
                    hat = (Mathf.PerlinNoise(i * 0.7f, 3f) - 0.5f) * 0.08f;
                }
                data[i] = (s * env + bass + hat) * 0.8f;
            }
            clip.SetData(data, 0);
            return clip;
        }

        void Update()
        {
            HUD hud = GameManager.Instance != null ? GameManager.Instance.Hud : null;
            if (hud != null && hud.ConsumeRadio())
            {
                NextStation();
            }
        }

        public void NextStation()
        {
            currentStation = (currentStation + 1) % stations.Length;
            ApplyStation();
        }

        public void PrevStation()
        {
            currentStation = (currentStation + stations.Length - 1) % stations.Length;
            ApplyStation();
        }

        void ApplyStation()
        {
            CurrentStationName = stations[currentStation];
            if (source != null)
            {
                bool wasPlaying = source.isPlaying;
                source.clip = clips[currentStation];
                if (wasPlaying || playing) source.Play();
            }
            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.SetRadioStation(CurrentStationName);
                GameManager.Instance.Hud.ShowMessage("Radio: " + CurrentStationName);
            }
        }

        public void SetPlaying(bool play)
        {
            playing = play;
            if (source == null) return;
            if (play && !source.isPlaying) source.Play();
            else if (!play && source.isPlaying) source.Pause();
        }

        public bool IsPlaying()
        {
            return source != null && source.isPlaying;
        }
    }
}
