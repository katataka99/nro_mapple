using UnityEngine;

// World units follow the NSO tile grid. Atlas rectangles use top-left pixel coordinates.
public static class ToneArt {
    static Texture2D shade, soil, sky, bg, field, house;
    static bool tried;
    static Texture2D Load(string n){
#if TONE_LOCAL
        return Disk.Image("Tone/"+n);
#else
        return Resources.Load<Texture2D>("Tone/"+n);
#endif
    }
    public static bool Ready(){
        if(!tried){
            tried=true;
            bg=Load("BG");field=Load("Field");house=Load("Building");
            sky=new Texture2D(1,128);
            sky.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<128;y++) sky.SetPixel(0,y,Color.Lerp(new Color(1,.96f,.78f),new Color(.29f,.71f,.96f),y/127f));
            sky.Apply();
            soil=new Texture2D(1,128);
            soil.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<128;y++) soil.SetPixel(0,y,Color.Lerp(new Color(.22f,.13f,.15f),new Color(.54f,.37f,.21f),y/127f));
            soil.Apply();
            shade=new Texture2D(1,32);
            shade.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<32;y++) shade.SetPixel(0,y,new Color(.16f,.08f,.09f,.56f*y/31));
            shade.Apply();
        }
        return bg && field && house;
    }
    static void Stamp(Texture2D tex,int u,int v,int sw,int sh,float x,float y,float w,float h){
        float z=mGraphics.zoomLevel;
        GUI.DrawTextureWithTexCoords(new Rect(x*z,y*z,w*z,h*z),tex,
          new Rect((float)u/tex.width,1f-(float)(v+sh)/tex.height,(float)sw/tex.width,(float)sh/tex.height));
    }
    public static void Landscape(int cx,int cy,int w,int h){
        Color old=GUI.color; GUI.color=Color.white;
        Stamp(sky,0,0,1,128,0,0,w,h);
        for(int i=-1;i<4;i++){
            float x=i*540-(cx*.12f+Time.time*1.4f)%540;
            Stamp(bg,824,696,349,192,x+60,38-cy*.1f,145,80);
            Stamp(bg,1175,704,355,190,x+355,4-cy*.1f,164,88);
            Stamp(bg,2,1492,2044,550,i*540-cx*.19f%540,111-cy*.24f,542,146);
            Stamp(bg,36,32,1500,348,i*540-cx*.36f%540,146-cy*.55f,542,164);
        }
        for(int i=0;i<10;i++){
            float x=155+i*334-cx;
            if(x < -340 || x>w+120)continue;
            Stamp(field,14,1554,298,366,x-99,89-cy,157,193);
            if(i%2==0) Stamp(field,830,712,290,536,x+199,56-cy,134,247);
        }
        for(int i=0;i<4;i++){
            int x=201+i*715-cx;
            if(x < -245 || x>w)continue;
            Stamp(house,200,28,422,88,x+67,29-cy,163,34);
            Stamp(house,26,116,596,531,x,63-cy,230,205);
        }
        Stamp(soil,0,56,1,72,0,288-cy,w,108);
        GUI.color=old;
    }
    public static bool Tile(int id,int i,int j,int cx,int cy){
        int x=i*24-cx,y=j*24-cy;
        int u=763+(i%11)*102;
        switch(id){
        case 1:case 36:case 37:
            Stamp(soil,0,j*16-136,1,72,x,y,24.1f,108);
            Stamp(field,u,12,100,162,x,y-9,24.1f,39);
            Stamp(shade,0,0,1,32,x,y+30,24.1f,13);return true;
        case 6:case 22:case 127:
            return true;
        case 7:case 54:
            Stamp(field,50+(i%7)*85,26,85,70,x,y,24.1f,18);return true;
        case 8:case 9:case 10:case 11:case 33:case 34:case 93:return true;
        case 55:case 76:case 78:case 80:case 81:case 82:case 83:
            return i>=70 && i<=75;
        default:return false;
        }
    }
    static Texture2D mage,residents,castSheet;
    static bool actorsLoaded;
    static void LoadActors(){
        if(actorsLoaded)return;
        actorsLoaded=true;
        mage=Load("Mage");
        castSheet=Load("MageCasts");
        if(castSheet)castSheet.filterMode=FilterMode.Point;
        residents=Load("Residents");
        if(mage)mage.filterMode=FilterMode.Point;
        if(residents)residents.filterMode=FilterMode.Point;
    }

    // Anchor the feet at the original world position, independently of sprite padding.
    static void Actor(mGraphics g,Texture2D sheet,int u,int v,int sw,int sh,
                      int x,int y,int pivot,float height,bool mirror){
        float z=mGraphics.zoomLevel, scale=height/sh;
        float left=x+g.getTranslateX()-(mirror?sw-pivot:pivot)*scale;
        float bottom=y+g.getTranslateY();
        Color before=GUI.color;
        GUI.color=Color.white;
        GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(left*z),Mathf.Round((bottom-height)*z),
           Mathf.Round(sw*scale*z),Mathf.Round(height*z)),sheet,
           new Rect((float)(mirror?u+sw:u)/sheet.width,1f-(float)(v+sh)/sheet.height,
                    (float)(mirror?-sw:sw)/sheet.width,(float)sh/sheet.height));
        GUI.color=before;
    }
        static Texture2D fire, star, leaf;
    static readonly string[] names={"Tinh Cầu","Hỏa Long","Mưa Sao","Genesis","Liên Lôi","Bão Tuyết","Thiên Thạch","Địa Ngục Hỏa","Hắc Ám"};
    static readonly string[] costs={"6 MP","14 MP","24 MP","60 MP","12 MP","18 MP","24 MP","30 MP","40 MP"};
    static readonly float[] periods={1.2f,3.5f,7.5f,60f,5f,10f,15f,20f,30f};
    static readonly Color[] accents={new Color(.35f,.84f,1),new Color(1,.55f,.23f),new Color(.69f,.96f,.34f),new Color(1,.84f,.32f),new Color(.36f,.67f,1),Color.cyan,new Color(1,.7f,.27f),new Color(1,.39f,.24f),new Color(.88f,.55f,1)};
    static readonly string[] errors={"","Đang hồi chiêu","Không đủ MP","Không thể thi triển","Không có mục tiêu trong tầm"};
    static GUIStyle text;
    static void Box(Rect r,Color color){GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);}
    static void Label(Rect r,string value,Color color,int size){
        if(text==null) text=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold,padding=new RectOffset()};
        GUI.color=Color.white;text.normal.textColor=color;text.fontSize=size;GUI.Label(r,value,text);
    }
    public static void Bar(Motion m,int width,int height,int mp){
        LoadFx();
        float z=mGraphics.zoomLevel;
        float scale=Mathf.Min(1,width*z/1620f);
        float y=height*z-106*scale;
        var old=GUI.color;
        for(int i=0;i<9;i++){
            float x=width*z*.5f+(i-4.5f)*152*scale;
            float time=Mathf.Max(0,m.ready[i]-Time.time);
            Color tint=accents[i];
            Box(new Rect(x,y,146*scale,56*scale),new Color(.04f,.06f,.13f,.94f));
            Box(new Rect(x,y+53*scale,146*scale,3*scale),new Color(.15f,.18f,.24f));
            Box(new Rect(x,y+53*scale,146*scale*Mathf.Clamp01(1-time/periods[i]),3*scale),tint);
            GUI.color=time>0?new Color(.55f,.55f,.6f,1):Color.white;
            var icon=i>=4?highMagic:i==0?bolt:i==1?fire:i==2?star:genesis;
            if(icon)GUI.DrawTextureWithTexCoords(new Rect(x+5*scale,y+6*scale,40*scale,40*scale),icon,
                i>=4?new Rect(2/6f,(9-i)/6f,1/6f,1/6f):i==0?new Rect(452/1024f,407/512f,67/1024f,58/512f):
                i==1?new Rect(0,1-272/512f,170/512f,170/512f):i==2?new Rect(0,1-335/512f,206/512f,168/512f):new Rect(815/2048f,1-186/1024f,186/2048f,186/1024f));
            Label(new Rect(x+48*scale,y+3*scale,98*scale,24*scale),names[i],Color.white,(int)((i>=6?13:16)*scale));
            string shortcut=i>=4?"Shift+F"+(i-3):"F"+(i==3?6:8+i);
            string resource=time>0?time.ToString("0.0")+"s":costs[i].Replace(" ","");
            Label(new Rect(x+42*scale,y+26*scale,104*scale,22*scale),shortcut+" "+resource,tint,(int)((i>=4?12:14)*scale));
        }
        if(Time.time<m.until){
            float x=width*z*.5f-200*scale;
            Box(new Rect(x,y-33*scale,400*scale,27*scale),new Color(.04f,.06f,.13f,.88f));
            text.alignment=TextAnchor.MiddleCenter;
            Label(new Rect(x,y-33*scale,400*scale,27*scale),m.notice,Color.white,(int)(15*scale));
            text.alignment=TextAnchor.MiddleLeft;
        }
        GUI.color=old;
    }
    public static void Result(Motion m,int slot,int result,int wait,int tx,int ty,int hits,int x){
        if(slot<0||slot>8)return;
        m.ready[slot]=Time.time+wait*.001f;
        m.until=Time.time+1;
        m.notice=result==0?(slot==3?"Th\u1ea7n Ph\u1ea1t Genesis":names[slot])+"  ·  "+hits+" mục tiêu":errors[Mathf.Clamp(result,0,4)];
        if(result!=0)return;
        m.Begin(tx<x?-1:1,Mathf.Abs(tx-x),true);
        m.kind=slot;m.tx=tx;m.ty=ty-17;
    }
    static void CastFx(mGraphics g,Motion m,float t,int x,int y){
        float a=Mathf.Clamp01(t/.38f);
        int tx=m.tx,ty=m.ty;
        int px=(int)Mathf.Lerp(x+m.face*19,tx,a), py=(int)Mathf.Lerp(y-21,ty,a);
        bool flip=m.face<0;
        if(m.kind==0){
            for(int i=0;i<5;i++){
                float k=Mathf.Clamp01(a-i*.09f);
                Fx(g,bolt,452,48,67,57,(int)Mathf.Lerp(x+m.face*19,tx,k),(int)Mathf.Lerp(y-21,ty,k),30-i*5,flip,(1-i*.16f)*(1-a*a));
            }
            if(t>.24f)Fx(g,bolt,452,103,146,125,tx,ty,42+(int)((t-.24f)*118),flip,Mathf.Sin((t-.24f)*7.85f));
        }else if(m.kind==1){
            if(t<.39f){
                Fx(g,slash,0,110,202,128,px,py-(int)(Mathf.Sin(a*3.14f)*14),52,!flip);
                Fx(g,fire,0,102,170,170,px,py,35,flip);
            }
            if(t>.21f){
                float b=(t-.21f)/.43f;
                Fx(g,fire,0,272,240,240,tx,ty,50+(int)(65*b),flip,Mathf.Sin(b*3.14f));
                for(int i=0;i<5;i++)Fx(g,fire,0,102,170,170,tx+(int)(Mathf.Cos(i*2.5f)*46*b),ty-(int)((20+i*12)*b),15,flip,1-b);
            }
        }else{
            for(int i=0;i<6;i++){
                float b=Mathf.Clamp01((t-.035f*i)/.32f);
                int endX=tx+(i%3-1)*19+i/3*5, endY=ty-(i%3==0?0:22);
                if(b>0 && b<1){
                    var save=GUI.matrix;
                    int bx=endX+(int)(46*(1-b)),by=endY-(int)(145*(1-b));
                    GUIUtility.RotateAroundPivot(-72,new Vector2(bx+g.getTranslateX(),by+g.getTranslateY())*mGraphics.zoomLevel);
                    Fx(g,leaf,0,396,279,116,bx,by,20,false);
                    GUI.matrix=save;
                }
                if(b>.72f)Fx(g,star,0,166,206,168,endX,endY,44+(int)(b*14),flip,(.64f-t)*4);
            }
        }
    }

    static Texture2D jump,slash,spell,bolt,nativeMage,genesis,pillars,rays,highMagic,chainArc;
    static void LoadFx(){
        if(jump)return;
        nativeMage=Load("NativeMage");highMagic=Load("HighMagic");chainArc=Load("ChainArc");
        if(nativeMage)nativeMage.filterMode=FilterMode.Point;
        genesis=Load("Genesis");pillars=Load("Genesis_Tile_01");rays=Load("Genesis_Tile_03");
        fire=Load("RisingRage_Hit");star=Load("DragonsBreath_Hit");leaf=Load("DragonsBreath_Ball");
        jump=Load("CygnusJumpUpward"); slash=Load("Brandish");
        spell=Load("MagicBooster"); bolt=Load("EnergyBolt");
    }
    public sealed class Motion {
        public float strike=-100, airStart=-100, land=-100;
        public bool magic,air;
        public int kind=-1,tx,ty,count;
        public int[] gx=new int[8],gy=new int[8];
        public float[] ready=new float[9];
        public float until;
        public string notice="";
        public int face=1, reach=42;
        public void Begin(int dir,int targetDistance,bool arcane){
            kind=-1;strike=Time.time; face=dir; reach=Mathf.Clamp(targetDistance,24,110);magic=arcane;
        }
    }
    static void Fx(mGraphics g,Texture2D t,int u,int v,int w,int h,int x,int y,int size,bool flip,float alpha=1){
        if(!t)return;
        Color old=GUI.color;
        GUI.color=new Color(1,1,1,Mathf.Clamp01(alpha));
        float z=mGraphics.zoomLevel;
        float width=size*w/(float)h;
        GUI.DrawTextureWithTexCoords(new Rect((x+g.getTranslateX()-width/2)*z,(y+g.getTranslateY()-size/2f)*z,width*z,size*z),t,
           new Rect((float)(flip?u+w:u)/t.width,1f-(float)(v+h)/t.height,(float)(flip?-w:w)/t.width,(float)h/t.height));
        GUI.color=old;
    }
    static void Limb(mGraphics g,int x,int y,int u,int pivot,float angle,bool flip){
        Matrix4x4 saved=GUI.matrix;
        GUIUtility.RotateAroundPivot(angle,new Vector2(x+g.getTranslateX(),y+g.getTranslateY())*mGraphics.zoomLevel);
        Actor(g,mage,u,238,11,14,x,y+8,pivot,8,flip);
        GUI.matrix=saved;
    }
    // All three poses share the same ground contact, including when mirrored.
    static void MagePose(mGraphics g,int x,int y,bool flip,int pose){
        if(pose==2) Actor(g,mage,0,114,105,70,x,y+1,65,37,flip);
        else Actor(g,mage,pose==1?107:0,185,106,71,x,y+1,65,37,flip);
    }

    static float CastDelay(int kind){
        return kind==2?.32f:kind==1?.30f:kind==0?.24f:0f;
    }

    static void NativePose(mGraphics g,int x,int y,int row,int frame,bool flip){
        Actor(g,nativeMage,144*frame,96*row,144,96,x,y+4,72,50,flip);
    }
    // The server supplies the positions even if a monster died on impact.
    static void GenesisFx(mGraphics g,Motion m,float t,int x,int y){
        float glow=Mathf.Clamp01(Mathf.Min(t*7,(1.5f-t)*2.5f));
        int phase=Mathf.Clamp((int)(t*10),0,7);
        int u=phase<2?phase*405:phase<5?(phase-2)*405:(phase-5)*405;
        int v=phase<2?205:phase<5?505:795;
        Fx(g,genesis,u,v,385,phase<5?280:225,x,y-40,92,false,glow*.85f);
        for(int i=0;i<m.count;i++){
            float a=t-.13f-.055f*(i%4);
            if(a<0 || a>1.24f)continue;
            int px=m.gx[i],py=m.gy[i];
            float fade=Mathf.Clamp01((1.24f-a)*3.6f);
            if(a<.26f){
                int col=a<.12f?3:2;
                Fx(g,rays,col*128,219,128,293,px,py-65,142,false,Mathf.Clamp01(a*12));
            }else if(a<.85f){
                int col=Mathf.Min(4,(int)((a-.26f)*9));
                Fx(g,pillars,765-col*190,730,185,294,px,py-83,181,false,.94f);
            }else{
                Fx(g,rays,a<1?0:150,218,143,294,px,py-75,164,false,fade);
            }
        }
    }
    static readonly int[] castFrames={5,3,2,3,3};
    static void SpellFrame(mGraphics g,int row,int col,int x,int y,int size,float alpha){
        Fx(g,highMagic,col*192,row*192,192,192,x,y,size,false,alpha);
    }
    static void AdvancedFx(mGraphics g,Motion m,float t,int x,int y){
        int row=m.kind-4;
        int fromX=x+m.face*13,fromY=y-19;
        if(row==4)SpellFrame(g,5,2,x,y-25,85,Mathf.Sin(t*2.09f));
        if(row==1)SpellFrame(g,5,4,x,y-28,67,Mathf.Clamp01(1.1f-t));
        for(int i=0;i<m.count;i++){
            float dt=t-(row==0?.085f*i:.045f*(i%4));
            int px=m.gx[i],py=m.gy[i]-12;
            if(dt<0)continue;
            float fade=Mathf.Clamp01((1.25f-dt)*3);
            int f=Mathf.Clamp((int)((dt-.25f)*7),0,5);
            if(row==0){
                if(dt<.69f && chainArc){
                    Vector2 delta=new Vector2(px-fromX,py-fromY);
                    var save=GUI.matrix;
                    Vector2 start=new Vector2(fromX+g.getTranslateX(),fromY+g.getTranslateY())*mGraphics.zoomLevel;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,start);
                    GUI.DrawTextureWithTexCoords(new Rect(start.x,start.y-10*mGraphics.zoomLevel,delta.magnitude*mGraphics.zoomLevel,20*mGraphics.zoomLevel),chainArc,new Rect(0,((int)(dt*20)%3)/3f,1,1/3f));
                    GUI.matrix=save;
                }
                SpellFrame(g,0,f,px,py,74,fade);
                fromX=px;fromY=py;
            }else if(row==1){
                for(int j=0;j<4;j++){
                    float p=(dt-j*.09f)/.37f;
                    if(p>=0 && p<1)SpellFrame(g,5,0,px-36+24*j,py-(int)(138*(1-p)),54,1);
                }
                if(dt>.18f)SpellFrame(g,1,f,px,py-38,115,fade);
            }else if(row==2){
                float a=Mathf.Clamp01(dt/.38f);
                if(a<1)SpellFrame(g,5,1,px+(int)(118*(1-a)),py-(int)(170*(1-a*a)),88,1);
                else SpellFrame(g,2,Mathf.Min(5,(int)((dt-.38f)*8)),px,py-11,137,fade);
            }else if(row==3){
                SpellFrame(g,5,5,px,py,100,Mathf.Clamp01(1.3f-dt*2));
                if(dt>.15f)SpellFrame(g,3,f,px,py-38,Mathf.Min(133,60+(int)(dt*160)),fade);
            }else{
                SpellFrame(g,5,3,px,py-55,75,Mathf.Clamp01(1.5f-dt*2));
                if(dt>.22f)SpellFrame(g,4,f,px,py-10,148,fade);
            }
        }
    }
    static void CastPose(mGraphics g,int x,int y,Motion m,float t){
        if(nativeMage && m.kind>=0){
            if(m.kind>=4){
                int n=castFrames[m.kind-4];
                int frameIndex=Mathf.Min(n-1,(int)(t*n/.72f));
                NativePose(g,x,y,m.kind+3,frameIndex,m.face<0);
                return;
            }
            int poseIndex=m.kind==3?(t<.30f?0:t<.60f?1:2):Mathf.Min(2,(int)(t/.155f));
            NativePose(g,x,y,m.kind,poseIndex,m.face<0);
            return;
        }
        if(!castSheet || m.kind<0 || m.kind>2){
            MagePose(g,x,y,m.face<0,t<.15f?2:1);
            return;
        }
        // Rows are bolt, flame and star. Local foot anchor is (72,90).
        int frame=Mathf.Clamp((int)(t*12.5f),0,7);
        Actor(g,castSheet,frame*144,m.kind*96,144,96,x,y+4,72,50,m.face<0);
    }
    public static bool Player(mGraphics g,int x,int y,int direction,int vx,int vy,int status,Motion m){
        LoadActors(); LoadFx();
        if(!mage)return false;
        float time=Time.time, t=time-m.strike;
        bool attacking=t>=0 && t<(m.kind>=3?1.5f:m.magic?.64f:.42f);
        bool air=status==3 || status==4;
        bool run=!air && (status==2 || vx!=0);
        if(air!=m.air){if(air)m.airStart=time;else m.land=time;m.air=air;}
        int dir=attacking?m.face:direction;
        bool flip=dir<0;
        float cycle=Mathf.Sin(time*18);
        float step=run?cycle:0;
        int hop=air?2:Mathf.RoundToInt(Mathf.Abs(step)*2);
        float swing=attacking?Mathf.Sin(Mathf.PI*Mathf.Min(1,t/.34f)):0;
        int dx=Mathf.RoundToInt(dir*swing*(m.magic?2:6));
        if(air && time-m.airStart<.34f){
            float a=(time-m.airStart)/.34f;
            int f=(int)(a*4);
            Fx(g,jump,f==0?122:f==1?9:0,f<2?174:f==2?94:19,f==0?94:f==1?97:92,81,x,y+9+(int)(a*15),32,flip,1-a*.9f);
        }
        if(!air && time-m.land<.18f)Fx(g,jump,0,20,88,21,x,y-2,10,flip,1-(time-m.land)/.18f);
        if(attacking && m.kind>=4)AdvancedFx(g,m,t,x,y);
        else if(attacking && m.kind==3)GenesisFx(g,m,t,x,y);
        else if(attacking && m.magic){
            Fx(g,spell,268,62,81,90,x+dir*10,y-20,48+(int)(t*25),flip,.55f*Mathf.Sin(t*4.9f));
        }
        if(attacking && m.magic){
            if(m.kind>=3 && t>.91f && nativeMage)NativePose(g,x,y,4,0,flip);
            else CastPose(g,x,y,m,t);
        }else if(nativeMage){
            int row=attacking?1:air?6:run?5:4;
            int frame=attacking?Mathf.Min(2,(int)(t*8)):air?0:run?((int)(time*10)%4):((int)(time*4)%3);
            NativePose(g,x,y,row,frame,flip);
        }else if(!air && !run && !attacking && time-m.land>.12f){
            int tick=(int)(time*8);
            MagePose(g,x,y,flip,tick%31==0?2:tick%12<5?1:0);
        }else{
            // Animate the feet independently beneath the skirt. Keep the book and sparkles separate.
            float lean=air?(vy<0?-10:9):run?10:0;
            if(attacking)lean=18*swing;
            int waist=y-7-hop;
            Limb(g,x-3*dir,waist,55,9,dir*(air?55:step*46+12*swing),flip);
            Limb(g,x+3*dir,waist,67,3,dir*(air?-29:-step*46-16*swing),flip);
            Matrix4x4 save=GUI.matrix;
            GUIUtility.RotateAroundPivot(dir*lean,new Vector2(x+g.getTranslateX(),waist+g.getTranslateY())*mGraphics.zoomLevel);
            Actor(g,mage,48,185,58,54,x+dx,waist+1,17,28,flip);
            GUI.matrix=save;
            int bookX=x+dir*(attacking?-28:-20);
            int bookY=y-3-hop+(int)(step*2)-Mathf.RoundToInt(swing*6);
            Actor(g,mage,0,205,47,47,bookX,bookY,26,24,flip);
        }
        if(attacking && m.kind<3){
            int target=x+dir*m.reach;
            if(m.kind>=0){
                float delay=CastDelay(m.kind);
                if(t>=delay) CastFx(g,m,(t-delay)*.64f/(.64f-delay),x,y);
            }
            else if(m.magic){
                if(t<.36f){
                    float progress=Mathf.Clamp01((t-.08f)/.28f);
                    Fx(g,bolt,452,48,67,57,x+dir*(int)Mathf.Lerp(22,m.reach,progress),y-18,30,flip);
                }
                if(t>.26f){
                    float a=(t-.26f)/.38f;
                    Fx(g,bolt,452,103,146,125,target,y-17,36+(int)(a*42),flip,Mathf.Min(1,(1-a)*2));
                    Fx(g,bolt,0,35,62,66,target,y-18,30,flip,1-a);
                }
            }else{
                int f=Mathf.Min(3,(int)(t*11));
                int u=f==0?24:f==1?0:f==2?22:0;
                int v=f==0?0:f==1?110:f==2?239:375;
                int w=f==0?75:f==1?202:f==2?107:152;
                int h=f==0?109:f==1?128:f==2?135:137;
                Fx(g,slash,u,v,w,h,x+dir*23,y-21,49,!flip,Mathf.Min(1,(.42f-t)*9));
                if(t>.13f)Fx(g,bolt,0,35,62,66,target,y-16,26,flip,1-(t-.13f)*3.5f);
            }
        }
        return true;
    }
    public static bool Resident(mGraphics g,int id,int x,int y,int direction){
        LoadActors();
        if(!residents)return false;
        int tick=(int)(Time.time*5)+id;
        bool flip=direction>0;
        switch(id){
        case 12:
            Actor(g,residents,309+86*(tick%8),751,85,67,x,y,53,33,flip);break;
        case 43:
            Actor(g,residents,147+68*(tick%4),819,67,113,x,y,25,40,flip);break;
        case 44: case 3: case 4:
            Actor(g,residents,419+92*(tick%6),855,91,77,x,y,42,35,flip);break;
        case 5:case 6:
            Actor(g,residents,100*(tick%7),934,99,90,x,y,36,36,flip);break;
        default:
            if(id%2==0) Actor(g,residents,214,62+67*(tick%8),61,66,x,y,30,33,flip);
            else Actor(g,residents,300,167+73*(tick%7),54,72,x,y,27,34,flip);
            break;
        }
        return true;
    }
}

