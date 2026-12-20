using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DeadRoute
{
    public partial class DayManager
    {
        GameObject volumePanel;

        void UpdateAudioSettings()
        {
            var audio=AudioManager.Current;
            if(!audio) return;
            if(!player.Paused)
            {
                if(volumePanel && volumePanel.activeSelf)
                {
                    volumePanel.SetActive(false);
                    PlayerPrefs.Save();
                    AudioManager.Play(Cue.Close);
                }
                return;
            }
            if(volumePanel)
            {
                if(!volumePanel.activeSelf)
                {
                    volumePanel.SetActive(true);
                    AudioManager.Play(Cue.Open);
                }
                return;
            }

            AudioManager.Play(Cue.Open);
            var backdrop=Block("Audio settings",transform,new Color(.028f,.068f,.11f,.97f));
            volumePanel=backdrop.gameObject;
            Place(backdrop.rectTransform,.22f,.18f,.56f,.65f);
            var title=Instantiate(status,backdrop.transform);
            title.text="일시정지    /    사운드 설정";
            title.color=new Color(.43f,1,.87f);
            Place(title.rectTransform,0,.82f,1,.14f);
            string[] labels={"전체","배경음악","효과음","인터페이스","환경음"};
            for(int i=0;i<labels.Length;i++)
            {
                var bus=(Bus)i;
                float y=.69f-i*.14f;
                var caption=Instantiate(status,backdrop.transform);
                var valueLabel=Instantiate(status,backdrop.transform);
                Place(caption.rectTransform,.02f,y,.25f,.1f);
                Place(valueLabel.rectTransform,.84f,y,.14f,.1f);
                caption.text=labels[i];
                var track=Block(bus.ToString(),backdrop.transform,new Color(.1f,.19f,.26f));
                Place(track.rectTransform,.29f,y+.02f,.53f,.06f);
                var fill=Block("Level",track.transform,new Color(.13f,.67f,.61f));
                var handle=Block("Handle",track.transform,Color.white);
                Place(fill.rectTransform,0,0,1,1);
                Place(handle.rectTransform,0,0,0,1);
                handle.rectTransform.sizeDelta=new Vector2(12,8);
                var slider=track.gameObject.AddComponent<Slider>();
                slider.targetGraphic=handle;
                slider.fillRect=fill.rectTransform;
                slider.handleRect=handle.rectTransform;
                slider.SetValueWithoutNotify(audio.Volume(bus));
                valueLabel.text=slider.value.ToString("P0");
                slider.onValueChanged.AddListener(v=>{
                    audio.SetVolume(bus,v);
                    valueLabel.text=v.ToString("P0");
                    audio.Preview(bus);
                });
            }
        }

        static Image Block(string title, Transform parent, Color color)
        {
            var image=new GameObject(title,typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent,false);
            image.color=color;
            return image;
        }
    }
}
