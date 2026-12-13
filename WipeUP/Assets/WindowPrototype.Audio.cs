using System;
using System.Collections.Generic;
using UnityEngine;

namespace WipeUp
{
    public sealed partial class WindowPrototype
    {
        private enum Sound
        {
            Foam, Polish, Lift, Squeegee, Cloth, IndoorStep, OutdoorStep, Tool, Click, Phone, Buy, WindowDone, Payment, Dock
        }

        private const int AudioSampleRate = 24000;
        private readonly Dictionary<Sound, AudioClip> sounds = new();
        private AudioSource effectsAudio;
        private AudioSource sprayAudio;
        private AudioSource liftAudio;
        private float stepTravel;
        private float nextWipeSound;
        private bool alternateStep;

        private void BuildAudio()
        {
            effectsAudio = MakeAudioSource("Actions");
            sprayAudio = MakeAudioSource("Sprayers");
            liftAudio = MakeAudioSource("Work lift");

            AddSound(Sound.Foam, .8f, (t, soft, noise) => .46f * soft + .25f * noise + .06f * Wave(t, 116), true);
            AddSound(Sound.Polish, .8f, (t, soft, noise) => .20f * soft + .53f * (noise - soft), true);
            AddSound(Sound.Lift, .8f, (t, soft, noise) => .41f * Wave(t, 55) + .17f * Wave(t, 110)
                + soft * (.2f + .15f * Wave(t, 15)), true);
            AddSound(Sound.Squeegee, .13f, (t, soft, noise) =>
                .30f * Wave(t, 550 + 3100 * t) * (.7f + .3f * Wave(t, 30)) + soft * .34f + noise * .09f);
            AddSound(Sound.Cloth, .16f, (t, soft, noise) =>
                (.54f * soft + .19f * noise) * (.72f + .28f * Wave(t, 27)));
            AddSound(Sound.IndoorStep, .19f, (t, soft, noise) =>
                .66f * Wave(t, 83 - 130 * t) * Mathf.Exp(-22 * t) + .39f * soft * Mathf.Exp(-19 * t));
            AddSound(Sound.OutdoorStep, .19f, (t, soft, noise) =>
                .32f * Wave(t, 72 - 100 * t) * Mathf.Exp(-16 * t) + (.40f * soft + .19f * noise) * Mathf.Exp(-11 * t));
            AddSound(Sound.Tool, .08f, (t, soft, noise) => .35f * Wave(t, 430 - 2600 * t) + .54f * soft);
            AddSound(Sound.Click, .075f, (t, soft, noise) => .46f * Wave(t, 720) * Mathf.Exp(-35 * t) + .30f * noise);
            AddSound(Sound.Phone, .17f, (t, soft, noise) => .48f * Wave(t, t < .08f ? 630 : 790));
            AddSound(Sound.Buy, .24f, (t, soft, noise) => .37f * Note(t, 0, 660) + .45f * Note(t, .10f, 880));
            AddSound(Sound.WindowDone, .48f, (t, soft, noise) =>
                .34f * Note(t, 0, 784) + .33f * Note(t, .085f, 988) + .43f * Note(t, .17f, 1319));
            AddSound(Sound.Payment, .62f, (t, soft, noise) =>
                .30f * Note(t, 0, 523) + .35f * Note(t, .12f, 659) + .43f * Note(t, .24f, 784));
            AddSound(Sound.Dock, .21f, (t, soft, noise) =>
                .44f * Wave(t, 88 - 170 * t) * Mathf.Exp(-15 * t) + .37f * soft);
        }

        private AudioSource MakeAudioSource(string label)
        {
            GameObject channel = new GameObject(label);
            channel.transform.SetParent(eyes.transform, false);
            AudioSource source = channel.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        private void AddSound(Sound sound, float length, Func<float, float, float, float> sample, bool loop = false)
        {
            int count = Mathf.RoundToInt(length * AudioSampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(101 + (int)sound * 23);
            float soft = 0;
            for (int i = 0; i < count; i++)
            {
                float time = (float)i / AudioSampleRate;
                float noise = (float)random.NextDouble() * 2 - 1;
                soft += (noise - soft) * .19f;
                float envelope = loop ? Mathf.Clamp01(Mathf.Min(time, length - time) / .009f)
                    : Mathf.Clamp01(Mathf.Min(time / .005f, (length - time) / .045f));
                samples[i] = Mathf.Clamp(sample(time, soft, noise) * envelope, -.95f, .95f);
            }

            AudioClip clip = AudioClip.Create(sound.ToString(), count, 1, AudioSampleRate, false);
            clip.SetData(samples, 0);
            sounds.Add(sound, clip);
        }

        private static float Wave(float time, float frequency) => Mathf.Sin(2f * Mathf.PI * time * frequency);

        private static float Note(float time, float start, float frequency)
        {
            float age = time - start;
            return age <= 0 ? 0 : Wave(age, frequency) * Mathf.Exp(-age * 11f) * Mathf.Clamp01(age * 180f);
        }

        private void PlaySound(Sound sound, float volume)
        {
            if (effectsAudio != null && sounds.TryGetValue(sound, out AudioClip clip))
                effectsAudio.PlayOneShot(clip, volume);
        }

        private void SetSoundLoop(AudioSource source, Sound sound, bool playing, float volume)
        {
            if (source == null)
                return;
            if (!playing)
            {
                if (source.isPlaying)
                    source.Stop();
                return;
            }

            AudioClip clip = sounds[sound];
            if (source.isPlaying && source.clip == clip)
                return;

            source.Stop();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.Play();
        }

        private void StopMovementAudio()
        {
            SetSoundLoop(sprayAudio, Sound.Foam, false, 0);
            SetSoundLoop(liftAudio, Sound.Lift, false, 0);
            stepTravel = 0;
        }

        private void UpdateWalkAudio(Vector3 before)
        {
            Vector3 delta = player.transform.localPosition - before;
            if (lift != null && !onHighRiseRoof)
            {
                SetSoundLoop(liftAudio, Sound.Lift, delta.sqrMagnitude > .000001f, .14f);
                return;
            }

            SetSoundLoop(liftAudio, Sound.Lift, false, 0);
            if (!player.isGrounded)
                return;

            delta.y = 0;
            stepTravel += delta.magnitude;
            if (stepTravel < .71f)
                return;

            stepTravel %= .71f;
            alternateStep = !alternateStep;
            PlaySound(activeJob == null || onHighRiseRoof ? Sound.IndoorStep : Sound.OutdoorStep,
                alternateStep ? .32f : .26f);
        }

        private void UpdateWipeAudio(bool changed, bool completedNow)
        {
            if (completedNow)
                PlaySound(Sound.WindowDone, .41f);

            if (!changed || UsingSprayer || Time.time < nextWipeSound)
                return;

            nextWipeSound = Time.time + .11f;
            PlaySound(selectedTool == CleaningTool.Squeegee ? Sound.Squeegee : Sound.Cloth, .27f);
        }
    }
}
