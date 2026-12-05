using UnityEngine;
using UnityEngine.UIElements;
using static GameplayPanels;

public sealed class AnimationReview : WorldInteraction
{
    [System.Serializable]
    public struct Track
    {
        public string label;
        public Animation target;
        public AnimationClip[] clips;
    }

    [SerializeField] Track[] tracks;
    CrewSession viewer;
    int track, index;
    float cursor, speed = 1;
    bool playing, loop = true, visible;
    VisualElement window;
    Label timeline;
    Button playButton;
    Slider rate;
    Toggle repeat;
    AnimationClip Clip => tracks[track].clips[index];

    public override string Prompt(CrewSession crew) => "Revisar clips de gameplay";

    public override void Use(CrewSession crew)
    {
        viewer = crew;
        visible = true;
        if (window == null) CreateWindow();
        Sample();
    }

    void Update()
    {
        if (viewer != null && (viewer.Mode != CrewSession.TravelMode.Foot ||
            (viewer.transform.position - transform.position).sqrMagnitude > 36))
            visible = false;
        if (window != null)
            Display(window, visible && !viewer.DebugInputBlocked && viewer.ScreenMode == CrewSession.InventoryScreen.Closed);
        if (!playing) return;
        cursor += Time.unscaledDeltaTime * speed;
        if (cursor >= Clip.length)
        {
            if (loop) cursor %= Clip.length;
            else { cursor = Clip.length; playing = false; }
        }
        Sample();
    }

    public void ResetReview()
    {
        if (tracks.Length == 0) return;
        foreach (var item in tracks) item.clips[0].SampleAnimation(item.target.gameObject, 0);
        visible = playing = false;
        track = index = 0;
        cursor = 0;
        speed = 1;
        loop = true;
        if (window != null)
        {
            rate.SetValueWithoutNotify(speed);
            repeat.SetValueWithoutNotify(loop);
            Display(window, false);
            Sample();
        }
    }

    void Sample()
    {
        Clip.SampleAnimation(tracks[track].target.gameObject, Mathf.Min(cursor, Clip.length - .001f));
        if (timeline == null) return;
        timeline.text = $"{tracks[track].label} · {Clip.name} · {cursor:F2}/{Clip.length:F2}s";
        playButton.text = playing ? "Pausa" : "Play";
    }

    void CreateWindow()
    {
        window = viewer.Panels.Panel("Visor de clips", 465);
        var header = Row(window);
        Label(header, "VISOR · clips de gameplay", true).style.flexGrow = 1;
        Button(header, "Cerrar", () => visible = false, false);
        var entries = Row(window);
        entries.style.flexWrap = Wrap.Wrap;
        for (int i = 0; i < tracks.Length; i++)
        {
            int selected = i;
            Button(entries, tracks[i].label, () =>
            {
                if (track == selected) return;
                track = selected;
                index = 0;
                cursor = 0;
                Sample();
            });
        }
        var clips = Row(window);
        Button(clips, "‹", () => Select(-1), false);
        timeline = Label(clips);
        timeline.style.flexGrow = 1;
        Button(clips, "›", () => Select(1), false);
        var actions = Row(window);
        playButton = Button(actions, "Play", () =>
        {
            if (!playing && cursor >= Clip.length) cursor = 0;
            playing = !playing;
            Sample();
        });
        Button(actions, "Reiniciar", () => { cursor = 0; Sample(); });
        repeat = Toggle(actions, "Loop", loop, value => loop = value);
        rate = new Slider("Velocidad", .25f, 2) { value = speed, showInputField = true };
        rate.RegisterValueChangedCallback(evt => speed = evt.newValue);
        window.Add(rate);
    }

    void Select(int offset)
    {
        int count = tracks[track].clips.Length;
        index = (index + offset + count) % count;
        cursor = 0;
        Sample();
    }
}
