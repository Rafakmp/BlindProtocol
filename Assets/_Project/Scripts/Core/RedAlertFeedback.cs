using UnityEngine;

namespace BlindProtocol.Core
{
    public sealed class RedAlertFeedback : MonoBehaviour
    {
        private Light[] warningLights;
        private AudioSource alarm;

        public bool Active { get; private set; }

        public void Initialize()
        {
            var rooms = PrototypeGameManager.Instance.Layout.Rooms;
            warningLights = new Light[rooms.Count];
            for(int index=0;index<rooms.Count;index++) warningLights[index]=CreateLight(rooms[index].Name+" warning",rooms[index].Center+Vector3.up*4.2f);
            alarm = gameObject.AddComponent<AudioSource>();
            alarm.loop = true;
            alarm.playOnAwake = false;
            alarm.volume = .12f;
            alarm.clip = CreateAlarmClip();
        }

        public void Activate()
        {
            if (Active) return;
            Active = true;
            foreach (Light warningLight in warningLights) warningLight.enabled = true;
            alarm.Play();
        }

        public void ResetFeedback()
        {
            Active = false;
            foreach (Light light in warningLights) light.enabled = false;
            alarm.Stop();
        }

        private void Update()
        {
            if (!Active) return;
            float intensity = 8f + Mathf.PingPong(Time.time * 18f, 18f);
            foreach (Light warningLight in warningLights) warningLight.intensity = intensity;
        }

        private Light CreateLight(string objectName, Vector3 position)
        {
            GameObject lightObject = new(objectName);
            lightObject.transform.SetParent(transform);
            lightObject.transform.position = position;
            Light warningLight = lightObject.AddComponent<Light>();
            warningLight.type = LightType.Point;
            warningLight.color = Color.red;
            warningLight.range = 14f;
            warningLight.enabled = false;
            return warningLight;
        }

        private static AudioClip CreateAlarmClip()
        {
            const int sampleRate = 22050;
            float[] samples = new float[sampleRate];
            for (int index = 0; index < samples.Length; index++)
            {
                float frequency = index < sampleRate / 2 ? 520f : 680f;
                samples[index] = Mathf.Sin(2f * Mathf.PI * frequency * index / sampleRate) * .2f;
            }
            AudioClip clip = AudioClip.Create("Greybox Alarm", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy() { if (alarm != null && alarm.clip != null) Destroy(alarm.clip); }
    }

    public sealed class PrototypeFeedback : MonoBehaviour
    {
        private PrototypeGameManager manager;
        private AudioSource source;
        private AudioClip confirmation;
        private AudioClip warning;
        public void Initialize(PrototypeGameManager gameManager)
        {
            manager=gameManager;
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.volume=.14f;
            confirmation=Tone("Greybox confirmation",660,.09f);
            warning=Tone("Greybox warning",180,.18f);
            manager.Feedback+=Play;
        }
        private void Play(string text)
        {
            if(!Application.isPlaying)return;
            bool failed=text.Contains("broke")||text.Contains("failed")||text.Contains("rejected")||text.Contains("INTERCEPTED");
            source.PlayOneShot(failed?warning:confirmation);
        }
        private static AudioClip Tone(string name,float frequency,float duration)
        {
            const int rate=22050;
            float[] samples=new float[(int)(rate*duration)];
            for(int i=0;i<samples.Length;i++) samples[i]=Mathf.Sin(i*frequency*2*Mathf.PI/rate)*.15f*Mathf.Sin(Mathf.PI*i/samples.Length);
            AudioClip clip=AudioClip.Create(name,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        private void OnDestroy()
        {
            if(manager!=null)manager.Feedback-=Play;
            if(confirmation!=null)Destroy(confirmation);
            if(warning!=null)Destroy(warning);
        }
    }
}
