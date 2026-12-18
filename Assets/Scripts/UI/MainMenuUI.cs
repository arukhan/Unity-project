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
        Shift(0, 0); DrawWeaponUpgradeBanner();

        if (mode == Mode.Paused || mode == Mode.Won)
        {
            Shift(0, 0);
            RectFill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, .78f));
            Shift(cx, cy); DrawOverlay();
        }
    }

    bool confirmNewGame;
    bool confirmSettingsReset;

    void DrawMenu()
    {
        Text(new Rect(100,105,1080,90),"DEAD DROP",title);
        Text(new Rect(365,200,600,45),"Search. Survive. Deliver.",label);
        Text(new Rect(390,254,530,30),"One city. Three buildings. Return to the street after each mission.",small);
        if (!confirmNewGame)
        {
            if(GUI.Button(new Rect(490,325,300,55),"CONTINUE",button)) { PlayButtonClick(); StartWorld(); }
            if(GUI.Button(new Rect(490,391,300,55),"NEW GAME",button)) { PlayButtonClick(); confirmNewGame=true; }
            if(GUI.Button(new Rect(490,457,300,55),"SETTINGS",button)) { PlayButtonClick(); mode=Mode.Settings; }
            if(GUI.Button(new Rect(490,523,300,55),"EXIT",button)) { PlayButtonClick(); QuitGame(); }
        }
        else
        {
            Text(new Rect(355,315,590,38),"START A NEW GAME?",label);
            Text(new Rect(335,352,650,34),"All mission progress and weapon upgrades will be reset.",small);
            if(GUI.Button(new Rect(340,414,285,55),"YES - RESET",button)) { PlayButtonClick(); confirmNewGame=false; NewGame(); }
            if(GUI.Button(new Rect(655,414,285,55),"CANCEL",button)) { PlayButtonClick(); confirmNewGame=false; }
        }
        Text(new Rect(375,590,650,50),"Arrows: Move  |  Shift: Sprint  |  E: Search  |  Space/Enter: Shoot",small);
    }
    void QuitGame()
        {
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;   // в редакторе просто останавливает Play
    #else
            Application.Quit();                                 // в собранной игре закрывает окно
    #endif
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

        if (!confirmSettingsReset)
        {
            if(GUI.Button(new Rect(480,520,320,50),"SAVE & BACK",button)){PlayButtonClick();SaveAudioSettings();mode=Mode.Menu;}
            if(GUI.Button(new Rect(480,581,320,46),"RESET PROGRESS",button)){PlayButtonClick();confirmSettingsReset=true;}
        }
        else
        {
            Text(new Rect(360,515,580,34),"Delete campaign progress?",label);
            if(GUI.Button(new Rect(355,562,275,52),"YES - NEW GAME",button)){PlayButtonClick();SaveAudioSettings();confirmSettingsReset=false;NewGame();}
            if(GUI.Button(new Rect(650,562,275,52),"CANCEL",button)){PlayButtonClick();confirmSettingsReset=false;}
        }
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
        HudLabel(new Rect(420,164,440,26),mode==Mode.Won?"EXTRACTION SUCCESSFUL":"RUN SUSPENDED",hudCaption,hudGold);
        Text(new Rect(405,197,470,62),mode==Mode.Won?"YOU SURVIVED!":"PAUSED",title);
        Text(new Rect(420,260,440,46),mode==Mode.Won?"All 3 missions completed.\nAll required supplies recovered.":(onStreet?"CITY STREET":"MISSION 0"+level+"  /  "+levelNames[level-1]),hudText);
        
        if(mode==Mode.Won && HudButton(new Rect(450,340,380,52),"RETURN TO MAIN MENU"))StopRun();
        if(mode==Mode.Paused && HudButton(new Rect(450,303,380,52),"RESUME MISSION"))ResumeRun();
        if(mode==Mode.Paused && HudButton(new Rect(450,371,380,52),"RESTART MISSION")){PlayButtonClick();StartWorld();}
        if(mode==Mode.Paused && HudButton(new Rect(450,439,380,52),"STOP - MAIN MENU",true))StopRun();
        Text(new Rect(420,516,440,30),mode==Mode.Won?"Mission unlocks are saved.":"ESC resumes. Stop ends this run; mission unlocks are kept.",hudCaption);
    }
}

