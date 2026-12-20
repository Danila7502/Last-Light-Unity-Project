using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class EndingSequence : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] GameObject david;
    [SerializeField] Interactable letter;
    [SerializeField] Camera eye;
    [SerializeField] Transform lantern;
    [SerializeField] BoxCollider pierDeck;
    [Header("Credits")]
    public Texture2D gameLogo;
    public Texture2D teamLogo;
    public Texture2D daryaPhoto;
    public Texture2D danilaPhoto;
    public Texture2D egorPhoto;
    public Texture2D[] helperPhotos = new Texture2D[5];
    public AudioClip creditsMusic;
    public AudioClip finalJournal;
    [Range(0,1)] public float musicVolume = .65f;
    [Range(35,140)] public float scrollSpeed = 78;

    static EndingSequence current;
    public static bool Running { get; private set; }
    Item finalNote;
    bool revealed, noticed, film, credits;
    internal bool DavidFound => noticed;
    internal bool DavidVisible => revealed;
    float black, scroll, end;
    string caption;
    Vector3 hands;
    AudioSource music;
    readonly List<(float top,float height,string text,Texture2D photo,int size)> rows = new();

    void Awake()
    {
        current = this;
        Running = false;
        finalNote = letter.item;
        hands = letter.transform.position;
        david.SetActive(false);
        letter.gameObject.SetActive(false);
    }

    public void Reveal()
    {
        if (revealed) return;
        revealed = true;
        david.SetActive(true);
        letter.gameObject.SetActive(true);
    }

    void Update()
    {
        if (!revealed || noticed || Running || InventoryUI.IsModal) return;
        if (Vector3.Distance(eye.transform.position,hands) > 3.8f) return;
        noticed = true;
        ThoughtsManager.TriggerThought("david_found");
    }

    public static bool NoteClosed(Item item)
    {
        if (!current || !current.revealed || Running || item != current.finalNote) return false;
        Running = true;
        current.StartCoroutine(current.Ending());
        return true;
    }

    public static void ResolveLetter(Ray ray, float range, ref RaycastHit hit)
    {
        if (!current || !current.revealed || Running || !current.letter ||
            !hit.collider.transform.IsChildOf(current.david.transform)) return;
        if (current.letter.TryGetComponent<Collider>(out var paper) &&
            paper.Raycast(ray, out var paperHit, Mathf.Min(range, hit.distance + .35f)))
            hit = paperHit;
    }

    IEnumerator Ending()
    {
        Cursor.visible=false;
        Cursor.lockState=CursorLockMode.Locked;
        var player=eye.GetComponentInParent<PlayerMovement>();
        player.enabled=false;
        player.GetComponent<HammerManager>()?.Stow();
        player.GetComponent<CrowbarManager>()?.Stow();
        player.GetComponent<FlashlightManager>()?.ForceTurnOff();
        var sight=FindFirstObjectByType<CrosshairController>();
        if (sight && sight.crosshairImage) sight.crosshairImage.enabled=false;
        ThoughtsManager.TriggerThought("last_watch");
        while (ThoughtsManager.IsShowing("last_watch")) yield return null;

        film=true;
        Vector3 front=Vector3.ProjectOnPlane(hands-david.transform.position,Vector3.up).normalized;
        Vector3 side=Vector3.Cross(Vector3.up,front);
        Vector3 face=david.transform.position+Vector3.up*1.1f+front*.17f;
        Vector3 lamp=lantern.position;
        Vector3 deck=pierDeck.transform.TransformPoint(pierDeck.center);
        Vector3 inland=Vector3.ProjectOnPlane(lamp-deck,Vector3.up).normalized;
        Vector3 across=Vector3.Cross(Vector3.up,inland);
        var journal = gameObject.AddComponent<AudioSource>();
        journal.playOnAwake = false;
        journal.spatialBlend = 0;
        journal.priority = 32;
        journal.volume = .9f;
        journal.clip = finalJournal;
        bool journalStarted = false;
        float duration = finalJournal ? Mathf.Max(32f,23f+finalJournal.length+2f) : 32f;
        for (float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {
            if (t>.25f && Input.anyKeyDown) break;
            if (t<1) black=t;
            else if (t<9)
            {
                float k=Mathf.SmoothStep(0,1,(t-1)/8);
                eye.fieldOfView=43;
                Vector3 aim=Vector3.Lerp(hands,face,k);
                Vector3 pos=hands+front*(1.15f-.4f*k)+side*.32f+Vector3.up*(.57f+.38f*k);
                eye.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(aim-pos));
                black=Mathf.Clamp01(Mathf.Max(2-t,t-8));
            }
            else if (t<21)
            {
                float k=Mathf.SmoothStep(0,1,(t-9)/12);
                eye.fieldOfView=55;
                Vector3 pos=deck-inland*(10-9*k)+across*(3-4*k)+Vector3.up*(1.55f+6*k*k);
                Vector3 aim=Vector3.Lerp(deck+Vector3.up*.45f,lamp,k*k);
                eye.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(aim-pos));
                black=Mathf.Clamp01(Mathf.Max(10-t,t-20));
            }
            else
            {
                eye.fieldOfView=43;
                float k=Mathf.SmoothStep(0,1,(t-21)/(duration-21));
                Vector3 pos=lamp+Quaternion.Euler(0,Mathf.Lerp(-24,17,k),0)*
                    new Vector3(0,1.8f-4*k,-7-8*k);
                eye.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(lamp-Vector3.up*(.5f+2*k)-pos));
                black=Mathf.Clamp01(Mathf.Max(22-t,(t-duration+2.5f)/2.5f));
                caption=t>23 && t<duration-2 ? "Вахтенный журнал. Первая запись.\nНа рассвете принял смену у сына." : null;
                if (caption!=null && !journalStarted && finalJournal)
                {
                    journalStarted = true;
                    journal.Play();
                }
            }
            yield return null;
        }
        journal.Stop();
        film=false;
        credits=true;
        BuildRoll();
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (source.gameObject.scene==gameObject.scene) source.mute=true;
        music=gameObject.AddComponent<AudioSource>();
        music.clip=creditsMusic;
        music.loop=true;
        music.spatialBlend=0;
        if (creditsMusic) music.Play();
        while (scroll<end+900)
        {
            scroll+=Time.unscaledDeltaTime*scrollSpeed;
            music.volume=musicVolume*Mathf.Clamp01(Mathf.Min(scroll/90,(end+900-scroll)/180));
            yield return null;
        }
        ThoughtsManager.ResetAllThoughts();
        Time.timeScale=1;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        SceneManager.LoadScene("MainMenu");
    }

    void TextRow(string text,int size,float height)
    {
        rows.Add((end,height,text,null,size));
        end+=height;
    }

    void Picture(Texture2D photo,float height)
    {
        if (!photo) return;
        rows.Add((end,height,null,photo,0));
        end+=height;
    }

    void Role(string role,string names)
    {
        TextRow(role+"\n"+names,28,99);
        end+=48;
    }

    void BuildRoll()
    {
        if (gameLogo) Picture(gameLogo,250);
        else TextRow("ПОСЛЕДНИЙ СВЕТ",48,146);
        end+=95;
        TextRow("Команда",37,85);
        Picture(teamLogo,205);
        end+=90;
        TextRow("Разработчики",37,100);
        const string dasha="Дарья Бессонова", dan="Данила Тюхтин", egor="Егор Мягков";
        TextRow(dasha,32,72); Picture(daryaPhoto,405); end+=48;
        TextRow(dan,32,72); Picture(danilaPhoto,405); end+=48;
        TextRow(egor,32,72); Picture(egorPhoto,405); end+=105;
        Role("Идея и режиссура",dasha);
        Role("Сценарист",dasha);
        Role("Программирование",dan);
        Role("3D-дизайнер",dan);
        Role("Окружение и освещение",dan);
        Role("Аниматор",egor);
        Role("Игровые механики",egor);
        Role("Саунд-дизайнер",egor);
        Role("Художественное руководство",dasha);
        end+=90;
        TextRow("Помогали проекту",37,105);
        foreach (var photo in helperPhotos)
        {
            if (!photo) continue;
            Picture(photo,180);
            end+=32;
        }
    }

    void OnGUI()
    {
        if (!film && !credits) return;
        GUI.depth=-2000;
        var color=GUI.color;
        var matrix=GUI.matrix;
        float scale=Screen.height/900f;
        float width=Screen.width/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        var style=new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontSize=26 };
        style.normal.textColor=Color.white;
        if (film)
        {
            GUI.color=Color.black;
            GUI.DrawTexture(new Rect(0,0,width,87),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,813,width,87),Texture2D.whiteTexture);
            GUI.color=Color.white;
            if (caption!=null) GUI.Label(new Rect(0,815,width,80),caption,style);
            style.fontSize=16;
            GUI.Label(new Rect(width-340,22,320,35),"Любая клавиша — пропустить",style);
            GUI.color=new Color(0,0,0,black);
            GUI.DrawTexture(new Rect(0,0,width,900),Texture2D.whiteTexture);
        }
        else
        {
            GUI.color=Color.black;
            GUI.DrawTexture(new Rect(0,0,width,900),Texture2D.whiteTexture);
            foreach (var row in rows)
            {
                float y=900+row.top-scroll;
                if (y>900 || y+row.height<0) continue;
                if (row.photo)
                {
                    GUI.color=Color.white;
                    if (System.Array.IndexOf(helperPhotos,row.photo)>=0)
                    {
                        float panelWidth=Mathf.Min(width*.9f,620);
                        var panel=new Rect((width-panelWidth)*.5f,y,panelWidth,row.height);
                        GUI.DrawTexture(panel,Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(panel.x+28,y+18,panelWidth-56,row.height-36),
                            row.photo,ScaleMode.ScaleToFit);
                        continue;
                    }
                    bool developer=row.photo==daryaPhoto || row.photo==danilaPhoto || row.photo==egorPhoto;
                    float w=Mathf.Min(width*.9f,developer ? 850 : 620);
                    GUI.DrawTexture(new Rect((width-w)*.5f,y,w,row.height),row.photo,ScaleMode.ScaleToFit);
                }
                else
                {
                    style.fontSize=row.size;
                    GUI.color=row.size==24 ? new Color(.83f,.68f,.44f) : Color.white;
                    GUI.Label(new Rect(0,y,width,row.height),row.text,style);
                }
            }
        }
        GUI.matrix=matrix;
        GUI.color=color;
    }

    void OnDestroy()
    {
        if (current!=this) return;
        Running=false;
        current=null;
    }
}
