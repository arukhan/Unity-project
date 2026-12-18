using UnityEngine;

public partial class PatrolGame : MonoBehaviour
{
    const string HudAssetRoot = "PostApocalypse_AssetPack_v1.1.2/UI/";
    readonly Color hudInk = new Color(.90f, .90f, .81f);
    readonly Color hudMuted = new Color(.60f, .65f, .57f);
    readonly Color hudGold = new Color(.77f, .73f, .48f);
    readonly Color hudGreen = new Color(.46f, .77f, .50f);
    readonly Color hudRed = new Color(.88f, .43f, .34f);
    GUIStyle hudText, hudCaption, hudHeading, hudValue, hudAction, hudStopAction, hudSlot;
    Texture2D hudBullet;

    // Skin the existing IMGUI HUD, preserving the game's rendering and scaling.
    void SetupHudStyles()
    {
        if (hudText != null) return;
        hudText = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
        hudText.normal.textColor = hudInk;
        hudCaption = new GUIStyle(hudText) { fontSize = 13 };
        hudCaption.normal.textColor = hudMuted;
        hudHeading = new GUIStyle(hudText) { fontSize = 23, fontStyle = FontStyle.Bold };
        hudValue = new GUIStyle(hudText) { fontSize = 24, fontStyle = FontStyle.Bold };
        hudAction = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(5, 5, 5, 5),
            padding = new RectOffset(8, 8, 4, 4)
        };
        Texture2D idle = HudTexture("Menu/Main Menu/Blank_Not-Pressed");
        Texture2D pressed = HudTexture("Menu/Main Menu/Blank_Pressed");
        if (idle != null)
        {
            hudAction.normal.background = idle;
            hudAction.hover.background = idle;
            hudAction.focused.background = idle;
            hudAction.active.background = pressed != null ? pressed : idle;
            Color ink = new Color(.13f, .17f, .12f);
            hudAction.normal.textColor = ink;
            hudAction.hover.textColor = Color.black;
            hudAction.focused.textColor = ink;
            hudAction.active.textColor = ink;
        }
        hudStopAction = new GUIStyle(hudAction);
        if (idle != null)
        {
            Color stopInk = new Color(.40f, .15f, .11f);
            hudStopAction.normal.textColor = stopInk;
            hudStopAction.hover.textColor = stopInk;
            hudStopAction.focused.textColor = stopInk;
            hudStopAction.active.textColor = stopInk;
        }
        hudSlot = new GUIStyle(GUI.skin.box) { border = new RectOffset(4, 4, 4, 4) };
        Texture2D slot = HudTexture("Crafting/Crafting-cell");
        if (slot != null) hudSlot.normal.background = slot;
        hudBullet = HudTexture("Bullet Indicators/Pistol-Bullet");
    }

    Texture2D HudTexture(string path)
    {
        Texture2D texture = Resources.Load<Texture2D>(HudAssetRoot + path);
        if (texture != null) texture.filterMode = FilterMode.Point;
        return texture;
    }

    void HudLabel(Rect rect, string text, GUIStyle style, Color color)
    {
        Color previous = style.normal.textColor;
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
        style.normal.textColor = previous;
    }

    bool HudButton(Rect rect, string caption, bool stop = false)
    {
        bool clicked = GUI.Button(rect, caption, stop ? hudStopAction : hudAction);
        if (clicked) GUI.FocusControl(null);
        return clicked;
    }

    void PauseRun()
    {
        if (mode != Mode.Playing) return;
        mode = Mode.Paused;
        PlayPauseResume();
    }

    void ResumeRun()
    {
        if (mode != Mode.Paused) return;
        mode = Mode.Playing;
        PlayPauseResume();
    }

    void StopRun()
    {
        if (mode != Mode.Playing && mode != Mode.Paused && mode != Mode.Won) return;
        PlayButtonClick();
        SaveWorld();
        mode = Mode.Menu;
    }

    void DrawHud()
    {
        SetupHudStyles();
        RectFill(new Rect(980, 20, 285, 660), new Color(.08f, .105f, .095f));
        RectFill(new Rect(980, 20, 285, 4), hudGold);
        RectFill(new Rect(980, 24, 1, 656), new Color(.26f, .29f, .22f));
        HudLabel(new Rect(997, 36, 251, 22), "SURVIVOR FIELD KIT", hudCaption, hudGold);
        Text(new Rect(997, 62, 251, 32), onStreet ? "CITY STREET" : levelNames[level - 1], hudHeading);
        Text(new Rect(997, 98, 251, 20), onStreet ? (completedMask==7 ? "ALL SUPPLIES FOUND - EVACUATE" : "FIND THE HIGHLIGHTED DOOR [E]") : "MISSION 0" + level + "  /  0" + MaxLevel, hudCaption);
        RectFill(new Rect(997, 126, 251, 1), new Color(.25f, .29f, .23f));
        HudLabel(new Rect(997, 137, 251, 24), onStreet ? "CITY OBJECTIVES" : "SUPPLY CHECKLIST", hudText, hudGold);
        if(onStreet) {
            for(int i=0;i<3;i++) Text(new Rect(997,172+i*40,251,32), (i==0?"HOSPITAL":i==1?"POLICE STATION":"MARKET")+"  "+((completedMask&(1<<i))!=0?"DONE":i==0||(completedMask&(1<<(i-1)))!=0?"OPEN":"LOCKED"),hudText);
            Text(new Rect(997,304,251,84),completedMask==7?"SAFE ZONE UNLOCKED!\nFind the green extraction zone\nin the southwest. Press E.":"Approach a door and press E.\nReturn after collecting supplies.",hudCaption);
        }
        else
        {
            int have = 0, need = 0;
            for (int i = 0; i < itemNames.Length; i++)
            {
                int required = requirements[level - 1][i];
                need += required;
                have += Mathf.Min(collected[i], required);
            }
            Text(new Rect(997, 165, 251, 22), have >= need ? "COMPLETE - EXIT [E]" : have + " / " + need + " supplies recovered", hudCaption);
            RectFill(new Rect(997, 193, 251, 4), new Color(.19f, .22f, .17f));
            RectFill(new Rect(997, 193, 251 * (need > 0 ? (float)have / need : 0), 4), hudGold);

            int row = 0;
            for (int i = 0; i < itemNames.Length; i++)
            {
                int required = requirements[level - 1][i];
                if (required == 0) continue;
                bool done = collected[i] >= required;
                float y = 209 + row++ * 44;
                RectFill(new Rect(997, y, 251, 39), done ? new Color(.13f, .20f, .14f) : new Color(.12f, .15f, .13f));
                GUI.Box(new Rect(997, y, 39, 39), GUIContent.none, hudSlot);
                Texture2D icon = frames.Item(i);
                if (icon != null) GUI.DrawTexture(new Rect(1002, y + 5, 29, 29), icon, ScaleMode.ScaleToFit, true);
                HudLabel(new Rect(1044, y + 1, 148, 37), itemNames[i], hudText, done ? hudGreen : hudInk);
                HudLabel(new Rect(1200, y + 1, 48, 37), Mathf.Min(collected[i], required) + "/" + required, hudText, done ? hudGreen : hudGold);
            }
        }

        Text(new Rect(997, 398, 180, 23), "STAMINA", hudCaption);
        HudLabel(new Rect(1200, 398, 48, 23), Mathf.CeilToInt(stamina) + "%", hudCaption, stamina < 25 ? hudRed : hudInk);
        RectFill(new Rect(997, 428, 251, 14), new Color(.19f, .23f, .18f));
        RectFill(new Rect(999, 430, 247 * Mathf.Clamp01(stamina / 100f), 10), stamina < 25 ? hudRed : hudGreen);

        RectFill(new Rect(997, 459, 151, 64), new Color(.12f, .15f, .13f));
        RectFill(new Rect(1156, 459, 92, 64), new Color(.12f, .15f, .13f));
        if (hudBullet != null) GUI.DrawTexture(new Rect(1007, 477, 16, 30), hudBullet, ScaleMode.ScaleToFit, true);
        Text(new Rect(1032, 463, 108, 18), "AMMO", hudCaption);
        HudLabel(new Rect(1032, 485, 108, 32), ammo.ToString("00"), hudValue, ammo == 0 ? hudRed : hudInk);
        Text(new Rect(1168, 463, 75, 18), "KILLS", hudCaption);
        Text(new Rect(1168, 485, 75, 32), kills.ToString("00"), hudValue);

        Text(new Rect(997, 538, 251, 22), "ARROWS  Move     SHIFT  Sprint", hudCaption);
        Text(new Rect(997, 560, 251, 22), "E  Search     SPACE / ENTER  Shoot", hudCaption);
        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && mode == Mode.Playing;
        if (HudButton(new Rect(997, 602, 121, 44), "PAUSE")) PauseRun();
        if (HudButton(new Rect(1127, 602, 121, 44), "STOP", true)) StopRun();
        GUI.enabled = wasEnabled;
        Text(new Rect(997, 651, 251, 20), "ESC  Pause / resume   |   Stop: menu", hudCaption);

        if (mode == Mode.Playing && Time.time - noticeTime < noticeDuration)
        {
            float nx = MapRect().center.x - 325 - (uiW - 1280);
            float ny = uiH - 115 - (uiH - 720) / 2;
            RectFill(new Rect(nx, ny, 650, 48), new Color(.08f, .12f, .09f, .97f));
            RectFill(new Rect(nx, ny, 4, 48), hudGold);
            Text(new Rect(nx + 17, ny + 6, 620, 36), notice, hudText);
        }
    }
    void DrawWeaponUpgradeBanner()
    {
        if (mode != Mode.Playing || !upgradedRevolver || Time.time >= upgradeNoticeUntil) return;
        SetupHudStyles();
        // Screen-space banner is intentionally drawn after the HUD with an unshifted GUI matrix.
        Rect map = MapRect();
        float width = Mathf.Min(530f, map.width - 35f);
        float x = map.x + (map.width - width) * .5f;
        float y = map.y + 22f;
        RectFill(new Rect(x, y, width, 84f), new Color(.07f, .16f, .13f, .97f));
        RectFill(new Rect(x, y, 5f, 84f), hudGreen);
        GUIStyle heading = new GUIStyle(hudText) { fontSize = 19, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
        heading.normal.textColor = hudGreen;
        GUI.Label(new Rect(x + 19, y + 10, width - 36, 26), "WEAPON UPGRADED!", heading);
        HudLabel(new Rect(x + 19, y + 38, width - 36, 22), "POWERFUL REVOLVER FOUND", hudText, hudInk);
        HudLabel(new Rect(x + 19, y + 59, width - 36, 20), "Zombies now go down with ONE SHOT.", hudCaption, hudInk);
    }

}

