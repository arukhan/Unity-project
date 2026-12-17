using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public partial class PatrolGame : MonoBehaviour
{
    void SetupStyles()
    {
        label = new GUIStyle(GUI.skin.label) { fontSize = 20, normal = { textColor = Color.white } };
        small = new GUIStyle(label) { fontSize = 15 };
        title = new GUIStyle(label) { fontSize = 39, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
        panel = new GUIStyle(GUI.skin.box) { normal = { background = pixel, textColor = Color.white } };
        task = new GUIStyle(small) { fontSize = 16 };
    }

        float uiScale, uiW, uiH;

    // сдвигает начало координат: так "прижимаем" блоки к краю или центру
    void Shift(float x, float y)
    {
        GUI.matrix = Matrix4x4.TRS(new Vector3(x * uiScale, y * uiScale, 0),
            Quaternion.identity, new Vector3(uiScale, uiScale, 1));
    }

    Rect MapRect() { return new Rect(18, 20, uiW - 330, uiH - 60); }

    void OnGUI()
    {
        if (label == null) SetupStyles();
        uiScale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        uiW = Screen.width / uiScale;    // реальная ширина в наших единицах, >= 1280
        uiH = Screen.height / uiScale;   // реальная высота, >= 720
        float cx = (uiW - 1280) / 2, cy = (uiH - 720) / 2;

        Shift(0, 0);
        RectFill(new Rect(0, 0, uiW, uiH), new Color(.09f, .14f, .16f));

        if (mode == Mode.Menu) { Shift(cx, cy); DrawMenu(); return; }
        if (mode == Mode.Settings) { Shift(cx, cy); DrawSettings(); return; }

        DrawWorld();
        Shift(uiW - 1280, cy); DrawHud();      // панель вправо

        if (mode == Mode.Paused || mode == Mode.Won)
        {
            Shift(0, 0);
            RectFill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, .78f));
            Shift(cx, cy); DrawOverlay();
        }
    }

    void DrawMenu()
    {
        Text(new Rect(100,105,1080,90),"DEAD DROP",title);
        Text(new Rect(365,200,600,45),"Search. Survive. Deliver.",label);
        Text(new Rect(390,254,530,30),"Three missions: Hospital / Police Station / Shop",small);
        if(GUI.Button(new Rect(490,335,300,55),"START GAME",button)){PlayButtonClick();StartLevel(1);}
        if(GUI.Button(new Rect(490,400,300,55),"SETTINGS",button)){PlayButtonClick();mode=Mode.Settings;}
        for(int i=1;i<=MaxLevel;i++)
        {
            GUI.enabled=i<=unlocked;
            if(GUI.Button(new Rect(325+(i-1)*215,480,200,48),"LEVEL "+i,button)){PlayButtonClick();StartLevel(i);}
            GUI.enabled=true;
        }
        Text(new Rect(375,590,650,50),"Arrows: Move  |  Shift: Sprint  |  E: Search  |  Space/Enter: Shoot",small);
    }

    void DrawSettings()
    {
        Text(new Rect(350,115,600,70),"SETTINGS",title);

        float nextMaster=DrawVolumeSlider(210,"Master volume",volume);
        float nextMusic=DrawVolumeSlider(285,"Music volume",musicVolume);
        float nextSfx=DrawVolumeSlider(360,"SFX volume",sfxVolume);
        float nextUi=DrawVolumeSlider(435,"UI volume",uiVolume);

        if(!Mathf.Approximately(nextMaster,volume)||!Mathf.Approximately(nextMusic,musicVolume)||
           !Mathf.Approximately(nextSfx,sfxVolume)||!Mathf.Approximately(nextUi,uiVolume))
        {
            volume=nextMaster;
            musicVolume=nextMusic;
            sfxVolume=nextSfx;
            uiVolume=nextUi;
            ApplyAudioSettings();
        }

        if(GUI.Button(new Rect(480,530,320,60),"SAVE & BACK",button)){PlayButtonClick();SaveAudioSettings();mode=Mode.Menu;}
    }

    float DrawVolumeSlider(float y,string labelText,float current)
    {
        Text(new Rect(430,y,450,35),labelText+": "+Mathf.RoundToInt(current*100)+"%",label);
        return GUI.HorizontalSlider(new Rect(430,y+38,420,25),current,0f,1f);
    }

    void DrawOverlay()
    {
        SetupHudStyles();
        RectFill(new Rect(390,142,500,430),new Color(.08f,.105f,.095f));
        RectFill(new Rect(390,142,500,4),hudGold);
        HudLabel(new Rect(420,164,440,26),mode==Mode.Won?"DELIVERY CONFIRMED":"RUN SUSPENDED",hudCaption,hudGold);
        Text(new Rect(405,197,470,62),mode==Mode.Won?"MISSION COMPLETE":"PAUSED",title);
        Text(new Rect(450,260,380,26),"MISSION 0"+level+"  /  "+levelNames[level-1],hudText);
        if(mode==Mode.Won && level<MaxLevel && HudButton(new Rect(450,303,380,52),"NEXT MISSION")){PlayButtonClick();StartLevel(level+1);}
        if(mode==Mode.Won && level==MaxLevel && HudButton(new Rect(450,303,380,52),"ALL DROPS DONE - MAIN MENU"))StopRun();
        if(mode==Mode.Paused && HudButton(new Rect(450,303,380,52),"RESUME MISSION"))ResumeRun();
        if(HudButton(new Rect(450,371,380,52),"RESTART MISSION")){PlayButtonClick();StartLevel(level);}
        if(HudButton(new Rect(450,439,380,52),mode==Mode.Won?"MAIN MENU":"STOP - MAIN MENU",true))StopRun();
        Text(new Rect(420,516,440,30),mode==Mode.Won?"Mission unlocks are saved.":"ESC resumes. Stop ends this run; mission unlocks are kept.",hudCaption);
    }
}
