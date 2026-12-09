using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;


// During a dissolve only the current and outgoing posters are resident.
internal sealed class GouacheLoading : MonoBehaviour
{
    struct Plate
    {
        internal readonly string file, title, englishTitle, tip, englishTip;
        internal Plate(string file, string title, string englishTitle, string tip, string englishTip)
        {
            this.file=file; this.title=title; this.englishTitle=englishTitle;
            this.tip=tip; this.englishTip=englishTip;
        }
    }

    static readonly Plate[] plates = {
        new Plate("oil","НЕФТЬ И БЕНЗИН","OIL AND PETROL","Проведи нефтяную трубу от вышки к НПС. От станции к генератору проложи отдельную бензиновую трубу.","Run an oil pipe from the pumpjack to the refinery. Use a separate petrol pipe from the refinery to the generator."),
        new Plate("power","ЭЛЕКТРОСНАБЖЕНИЕ","ELECTRIC POWER","Подведи бензин к генератору. Если топливо закончится, подключённая сеть потеряет его мощность.","Feed petrol to the generator. When its tank runs dry, the grid loses that generator’s output."),
        new Plate("defense","ОБОРОНА БАЗЫ","BASE DEFENSE","Прикрой раздатчик до начала волны. Оставь себе проход, чтобы добраться до повреждённых укреплений.","Protect the dispenser before the wave starts. Leave a path to reach damaged defenses."),
        new Plate("line","ПРОИЗВОДСТВЕННЫЕ ЛИНИИ","PRODUCTION LINES","Следи за направлением конвейера. Проследи путь металла от источника до раздатчика.","Check the direction of each conveyor. Follow the metal from its source to the dispenser."),
        new Plate("vehicle","ТЕХНИКА И СНАБЖЕНИЕ","VEHICLES AND SUPPLIES","Следи за самолётом снабжения: груз надо подобрать там, где он приземлится.","Watch the supply plane and collect the cargo where it lands."),
        new Plate("zombies","ВИДЫ ЗОМБИ","ZOMBIE TYPES","Осматривай всю группу: быстрый зомби может добраться до укреплений раньше тяжёлого.","Watch the whole group. A fast zombie can reach the defenses ahead of a heavy one."),
        new Plate("coop","СОВМЕСТНОЕ СТРОИТЕЛЬСТВО","BUILDING TOGETHER","Разделите работу на общей базе: один инженер прокладывает снабжение, второй укрепляет периметр.","Split the work at your shared base: one engineer runs supply lines while the other reinforces the perimeter."),
        new Plate("sandbox","БОЛЬШАЯ БАЗА","LARGE BASES","В песочнице сначала проверь короткую производственную линию. Затем повтори её для остальных участков базы.","In the sandbox, test a short production line first. Then repeat it across the rest of the base."),
        new Plate("refinery","ПЕРЕРАБОТКА","REFINING","Подведи к НПС нефть. Бензин со станции забирает отдельная труба.","Bring crude oil to the refinery. A separate pipe carries petrol away."),
        new Plate("petrolpipe","БЕНЗИНОПРОВОД","PETROL PIPE","Нажми СКМ во время протяжки, чтобы поднять трубу над проходом.","Click the middle mouse button while laying a pipe to raise it over a path."),
        new Plate("tank","ЗАПАС ТОПЛИВА","FUEL RESERVES","Подключи бензинохранилище к трубам. Оно вмещает до 8000 бензина.","Connect a petrol tank to the line. It stores up to 8,000 petrol."),
        new Plate("night","НОЧНАЯ СМЕНА","NIGHT SHIFT","Перед волной проверь запас бензина в сети генераторов.","Check the fuel supply for your generators before the next wave."),
        new Plate("drilling","ДОБЫЧА МЕТАЛЛА","METAL EXTRACTION","Проложи конвейер от захваченной шахты до чана для руды.","Run a conveyor from a captured mine to an ore vat."),
        new Plate("metalvat","ПРИЁМ РУДЫ","ORE DELIVERY","Подойди к чану, чтобы забрать металл с подключённых шахт.","Stand near the ore vat to collect metal from the connected mines."),
        new Plate("oreflow","КОНВЕЙЕРНАЯ ЦЕПЬ","CONVEYOR CHAIN","Если металл перестал поступать, пройди вдоль линии и найди разрыв.","If the metal stops arriving, follow the conveyor and look for a gap."),
        new Plate("desertgrid","СЕТЬ ГЕНЕРАТОРОВ","GENERATOR GRID","Соедини генераторы опорами ЛЭП, чтобы сложить их мощность.","Link generators with power poles to combine their output."),
        new Plate("bridge","ПЕРЕПРАВА","CROSSING","Спланируй подъезд с обоих берегов, прежде чем строить мост.","Plan an approach from both banks before building a bridge."),
        new Plate("car","ЗА РУЛЁМ","BEHIND THE WHEEL","Управляй машиной клавишами WASD. Чтобы выйти, нажми F.","Steer with WASD. Press F to leave the vehicle."),
        new Plate("airdrop","СБРОС ГРУЗА","SUPPLY DROP","Запомни место, где опустился парашют, и забери груз.","Watch where the parachute lands and collect the supplies."),
        new Plate("aircraft","ВОЗДУШНАЯ ТРЕВОГА","AIR ALERT","Следи за небом и оставь место для ПВО внутри периметра.","Watch the sky and reserve space for air defense inside your perimeter."),
        new Plate("perimeter","ЛИНИЯ ОБОРОНЫ","DEFENSE LINE","Оставь турели открытый сектор перед укреплениями.","Keep the ground in front of your defenses clear for the turret."),
        new Plate("horde","ОРДА","HORDE","Следи за краями группы: часть зомби может обойти укрепления.","Watch the edges of the horde for zombies moving around your defenses."),
        new Plate("snowwalker","СНЕЖНЫЙ ПАТРУЛЬ","SNOW PATROL","Осмотри дальние подходы к базе перед началом волны.","Scout the distant approaches to your base before the wave starts."),
        new Plate("wall","СТЕНА","WALL","Оставь проход к внешней стене, чтобы чинить её между атаками.","Leave a path to the outer wall so you can repair it between attacks."),
        new Plate("riverbase","БАЗА У РЕКИ","RIVERSIDE BASE","Проверь сухопутные подходы с обеих сторон переправы.","Check the land routes on both sides of the crossing."),
        new Plate("woodland","ЛЕСНАЯ РАЗВЕДКА","WOODLAND RECON","Запомни дорогу от найденных ресурсов обратно к базе.","Trace a route back to base when you find resources in the woods."),
        new Plate("hillside","НА ВЫСОТЕ","HIGH GROUND","Осмотри периметр сверху и найди промежутки между укреплениями.","Survey your perimeter from above to spot gaps between defenses."),
        new Plate("tower","ВНУТРИ БАШНИ","INSIDE THE TOWER","При расширении базы оставь место для прохода между установками.","When expanding, leave room to walk between your installations.")
        ,new Plate("windfarm","ВЕТРОПАРК","WIND FARM","Ветряк даёт сети 30 Вт. Для постройки нужны 300 металла и 150 нефти.","A wind turbine supplies 30 W. It costs 300 metal and 150 oil to build."),
        new Plate("refineryworks","НЕФТЕПЕРЕРАБОТКА","OIL REFINING","Подведи нефтяную трубу к НПС. От станции проложи бензиновую трубу к потребителю.","Run an oil pipe to the refinery. Connect its output to a consumer with a petrol pipe."),
        new Plate("fortwall","ВНЕШНЯЯ СТЕНА","OUTER WALL","Оставь проход вдоль внутренней стороны стены, чтобы добраться до повреждённой секции между волнами.","Leave a path along the inside of the wall to reach damaged sections between waves."),
        new Plate("sentryline","ТУРЕЛИ НА РУБЕЖЕ","SENTRY LINE","Проверь, простреливают ли турели подходы к базе. Особое внимание удели проходам между стенами.","Check that turrets cover the approaches to your base, especially the gaps between walls."),
        new Plate("oilchain","ОТ НЕФТИ ДО БЕНЗИНА","FROM OIL TO PETROL","Подавай нефть с вышки на НПС. Готовый бензин направь по отдельной трубе в хранилище или к генератору.","Pipe crude from the pumpjack to the refinery. Route the petrol through a separate pipe to storage or a generator.")
    };

    internal const float MinimumSeconds = 15f;
    const float SlideSeconds = 5f, DissolveSeconds = .45f, FadeSeconds = .32f;
    internal static int Count => plates.Length;
    sealed class Artwork : IDisposable
    {
        internal Texture2D background, subject;
        internal Rect crop;
        internal float started, direction;
        public void Dispose() { if(background)Destroy(background); if(subject)Destroy(subject); }
    }

    Artwork texture, previous;
    Texture2D captionShade;
    float nextSlideAt, changedAt;
    UnityWebRequest request;
    Coroutine reading;
    int current=-1;
    int cursor=plates.Length;
    readonly int[] deck=new int[plates.Length];
    readonly System.Random random=new System.Random();
    float began, fadeAt=-1, fadeFrom;
    bool showing;
    internal bool Visible { get { return showing; } }
    internal string Theme { get { return plates[current].file; } }
    internal bool ArtReady { get { return texture != null; } }

    GUIStyle headline,body,progress;
    Font font;
    float alpha;
    void Awake()
    {
        font=Resources.Load<Font>("gamefont");
        captionShade=new Texture2D(1,128,TextureFormat.RGBA32,false);
        var colors=new Color[128];
        for(int i=0;i<colors.Length;i++)
            colors[i]=new Color(.025f,.034f,.055f,.94f*(1-Mathf.SmoothStep(0,1,i/127f)));
        captionShade.SetPixels(colors);
        captionShade.wrapMode=TextureWrapMode.Clamp;
        captionShade.Apply(false,true);
        ChooseNext();
    }
    void ChooseNext()
    {
        if(cursor==deck.Length) {
            for(int i=0;i<deck.Length;i++)deck[i]=i;
            for(int i=deck.Length-1;i>0;i--) {
                int j=random.Next(i+1);
                (deck[i],deck[j])=(deck[j],deck[i]);
            }
            if(deck[0]==current && deck.Length>1) {
                int different=random.Next(1,deck.Length);
                (deck[0],deck[different])=(deck[different],deck[0]);
            }
            cursor=0;
        }
        int next=deck[cursor++];
        if(current<0)current=next;
        reading=StartCoroutine(ReadPlate(next));
    }
    IEnumerator ReadPlate(int index)
    {
        string file=Path.Combine(Application.streamingAssetsPath,"LoadingArt",plates[index].file+".layers");
        var transfer=UnityWebRequest.Get(new Uri(file).AbsoluteUri);
        request=transfer;
        yield return transfer.SendWebRequest();
        try {
            if(transfer.result==UnityWebRequest.Result.Success) {
                var art=Decode(transfer.downloadHandler.data);
                art.started=Time.realtimeSinceStartup;
                art.direction=index%2==0?1f:-1f;
                previous?.Dispose();
                previous=texture;
                texture=art;
                current=index;
                changedAt=art.started;
            } else Debug.LogWarning("Loading illustration: "+plates[index].file+" — "+transfer.error);
        } catch(Exception error) { Debug.LogWarning("Loading illustration "+plates[index].file+": "+error.Message);
        } finally {transfer.Dispose();request=null;reading=null;}
    }
    static Artwork Decode(byte[] data)
    {
        if(data.Length<12 || data[0]!='Z' || data[1]!='L' || data[2]!='0' || data[3]!='2')
            throw new InvalidDataException("Invalid layer header");
        int x=BitConverter.ToUInt16(data,4),y=BitConverter.ToUInt16(data,6);
        int w=BitConverter.ToUInt16(data,8),h=BitConverter.ToUInt16(data,10);
        if(w==0 || h==0 || ((x|y|w|h)&3)!=0 || x+w>1024 || y+h>576 || data.Length!=12+1024*576+w*h)
            throw new InvalidDataException("Invalid layer dimensions");
        var art=new Artwork {crop=new Rect(x,y,w,h)};
        try {
            art.background=ReadTexture(data,12,1024,576);
            art.subject=ReadTexture(data,12+1024*576,w,h);
            return art;
        } catch {art.Dispose();throw;}
    }
    static Texture2D ReadTexture(byte[] data,int offset,int w,int h)
    {
        var bytes=new byte[w*h];
        Buffer.BlockCopy(data,offset,bytes,0,bytes.Length);
        var result=new Texture2D(w,h,TextureFormat.DXT5,false);
        try {
            result.LoadRawTextureData(bytes);
            result.wrapMode=TextureWrapMode.Clamp;
            result.filterMode=FilterMode.Bilinear;
            result.Apply(false,true);
            return result;
        } catch {Destroy(result);throw;}
    }
    internal void ReviewTheme(int index)
    {
        CancelRead();
        nextSlideAt=float.PositiveInfinity;
        reading=StartCoroutine(ReadPlate(index));
    }
    internal bool ReviewReady { get { return reading==null && ArtReady; } }
    internal void Begin()
    {
        if(showing && fadeAt<0)return;
        if(showing)Close();
        if(reading==null && texture==null)ChooseNext();
        began=Time.realtimeSinceStartup;nextSlideAt=began+SlideSeconds;fadeAt=-1;showing=true;alpha=.05f;
        if(texture!=null)texture.started=began;
    }
    internal void Finish()
    {
        if(!showing || fadeAt>=0)return;
        fadeAt=Mathf.Max(Time.realtimeSinceStartup,began+MinimumSeconds-FadeSeconds);
        fadeFrom=1f;
    }
    void Update()
    {
        if(!showing)return;
        float now=Time.realtimeSinceStartup;
        if(previous!=null && now-changedAt>=DissolveSeconds) { previous.Dispose();previous=null; }
        if(now>=nextSlideAt && (fadeAt<0 || now<fadeAt-DissolveSeconds) && reading==null) {
            nextSlideAt=now+SlideSeconds;
            ChooseNext();
        }
        if(fadeAt>=0 && now>=fadeAt) {
            alpha=fadeFrom*(1-Mathf.SmoothStep(0,1,(now-fadeAt)/FadeSeconds));
            if(now-fadeAt>=FadeSeconds)Close();
        } else alpha=Mathf.SmoothStep(.05f,1,(now-began)/.23f);
    }
    void Close()
    {
        showing=false;fadeAt=-1;CancelRead();
        texture?.Dispose();texture=null;
        previous?.Dispose();previous=null;
    }
    void CancelRead()
    {
        if(reading!=null)StopCoroutine(reading);
        if(request!=null){request.Abort();request.Dispose();request=null;}
        reading=null;
    }
    void OnDestroy(){Close();if(captionShade)Destroy(captionShade);}

    GUIStyle Style(TextAnchor align,bool bold)
    {
        var style=new GUIStyle(GUI.skin.label);
        if(font)style.font=font;
        style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        style.alignment=align;style.wordWrap=true;style.padding=new RectOffset(0,0,0,0);
        style.normal.textColor=Color.white;return style;
    }
    static void Fill(Rect area,Color color){GUI.color=color;GUI.DrawTexture(area,Texture2D.whiteTexture);}
    static void DrawLayers(Artwork art,float w,float h,float opacity)
    {
        float phase=Mathf.Clamp01((Time.realtimeSinceStartup-art.started)/SlideSeconds);
        float travel=art.direction*Mathf.SmoothStep(-1,1,phase);
        float basis=Mathf.Max(w/1024f,h/576f);
        float back=basis*(1.042f+.008f*phase);
        float bx=(w-1024*back)*.5f-9*basis*travel;
        float by=(h-576*back)*.5f+3*basis*travel;
        GUI.color=new Color(1,1,1,opacity);
        GUI.DrawTexture(new Rect(bx,by,1024*back,576*back),art.background);

        Rect crop=art.crop;
        float front=basis*(1.092f+.018f*phase);
        float fx=(w-1024*front)*.5f+crop.x*front+19*basis*travel;
        float fy=(h-576*front)*.5f+crop.y*front-5*basis*travel;
        GUI.DrawTexture(new Rect(fx,fy,crop.width*front,crop.height*front),art.subject);
    }
    internal void Draw()
    {
        if(!showing || Event.current.type!=EventType.Repaint)return;
        Matrix4x4 oldMatrix=GUI.matrix;Color oldColor=GUI.color;int oldDepth=GUI.depth;
        try {
            GUI.matrix=Matrix4x4.identity;GUI.depth=-30000;
            float w=Screen.width,h=Screen.height,t=Time.realtimeSinceStartup-began;
            float unit=Mathf.Min(w/1600f,h/900f);
            Fill(new Rect(0,0,w,h),new Color(.045f,.055f,.075f,alpha));
            if(texture!=null) {
                float blend=1;
                if(previous!=null) {
                    DrawLayers(previous,w,h,alpha);
                    blend=Mathf.SmoothStep(0,1,(Time.realtimeSinceStartup-changedAt)/DissolveSeconds);
                }
                DrawLayers(texture,w,h,alpha*blend);
            }
            if(headline==null) {
                headline=Style(TextAnchor.UpperLeft,true);
                headline.fontStyle=FontStyle.BoldAndItalic;
                body=Style(TextAnchor.UpperLeft,false);
                progress=Style(TextAnchor.MiddleRight,true);
            }
            headline.fontSize=Mathf.Max(16,Mathf.RoundToInt(52*unit));
            body.fontSize=Mathf.Max(12,Mathf.RoundToInt(22*unit));
            progress.fontSize=Mathf.Max(11,Mathf.RoundToInt(18*unit));
            var plate=plates[current];
            string title=Lang.T(plate.title,plate.englishTitle),tip=Lang.T(plate.tip,plate.englishTip);
            float opacity=alpha*Mathf.SmoothStep(0,1,(t-.04f)/.22f);
            float x=w*.045f,captionWidth=w*.68f,bottom=h*.945f;
            float bodyHeight=body.CalcHeight(new GUIContent(tip),captionWidth);
            float titleHeight=headline.CalcHeight(new GUIContent(title),captionWidth);
            var tipRect=new Rect(x,bottom-bodyHeight,captionWidth,bodyHeight);
            var titleRect=new Rect(x,tipRect.y-titleHeight-5*unit,captionWidth,titleHeight);
            GUI.color=new Color(1,1,1,alpha);
            float shadeTop=Mathf.Min(h*.62f,titleRect.y-titleHeight*1.6f);
            GUI.DrawTexture(new Rect(0,shadeTop,w,h-shadeTop),captionShade);
            GUI.color=new Color(1,.83f,.55f,opacity);
            GUI.Label(titleRect,title,headline);
            GUI.color=new Color(1,.98f,.95f,opacity);
            GUI.Label(tipRect,tip,body);
            float radius=Mathf.Max(6,10*unit),cx=w*.957f,cy=bottom-radius;
            GUI.Label(new Rect(w*.76f,cy-radius*2,cx-w*.76f-radius*2.2f,radius*4),
                Lang.T("Загрузка","Loading"),progress);
            for(int i=0;i<8;i++) {
                float angle=i*Mathf.PI*.25f;
                float lum=1-Mathf.Repeat(t*1.1f-i/8f,1);
                Fill(new Rect(cx+Mathf.Cos(angle)*radius,cy+Mathf.Sin(angle)*radius,
                    radius*.43f,radius*.43f),new Color(1,1,1,opacity*(.18f+.82f*lum)));
            }
        } finally {GUI.matrix=oldMatrix;GUI.depth=oldDepth;GUI.color=oldColor;}
    }
}
