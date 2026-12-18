using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class PatrolGame
{
    string activeWorldScene = "";
    WorldSave loadedSave;
    string SavePath { get { return Path.Combine(Application.persistentDataPath, "dead-drop-save.json"); } }

    // Starts a clean campaign while preserving sound preferences.
    void NewGame()
    {
        try { if (File.Exists(SavePath)) File.Delete(SavePath); }
        catch (Exception ex) { Debug.LogWarning("Could not delete save: " + ex.Message); }
        PlayerPrefs.DeleteKey("TLP_Unlocked");
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        loadedSave = null;
        completedMask = 0;
        unlocked = 1;
        level = 1;
        survived = false;
        upgradedRevolver = false;
        upgradeNoticeUntil = 0f;
        kills = 0;
        ammo = 12;
        stamina = 100f;
        spawnClock = 0f;
        gunCooldown = 0f;
        opening = 0f;
        selectedCrate = -1;
        notice = "";
        noticeTime = 0f;
        Array.Clear(collected, 0, collected.Length);
        Array.Clear(buildingItems, 0, buildingItems.Length);
        Array.Clear(buildingOpened, 0, buildingOpened.Length);
        crates.Clear();
        zombies.Clear();
        // EnterStreet writes the new, clean save immediately.
        EnterStreet(true);
    }

    void StartWorld()
    {
        if (transitioning) return;
        LoadWorldSave();
        if (loadedSave != null && !loadedSave.street && (completedMask & (1<<(level-1)))==0)
        {
            int savedLevel=level; start=new Vector2(1.5f,1.5f); onStreet=false; StartLevel(savedLevel);
            player=new Vector2(loadedSave.x,loadedSave.y); ammo=loadedSave.ammo; stamina=loadedSave.stamina;
            if(loadedSave.items!=null) Array.Copy(loadedSave.items,collected,Math.Min(collected.Length,loadedSave.items.Length));
            RestoreBuildingProgress();
            // Legacy v2 saves had room for only 18 building item counters.
            // The current-building snapshot still contains the correct counts.
            if (loadedSave.buildingItems != null && loadedSave.buildingItems.Length < buildingItems.Length && loadedSave.items != null)
            {
                Array.Copy(loadedSave.items, collected, Math.Min(collected.Length, loadedSave.items.Length));
                if (collected[8] > 0) upgradedRevolver = true;
            }
            if(loadedSave.opened!=null) foreach(int idx in loadedSave.opened) if(idx>=0 && idx<crates.Count) crates[idx].opened=true;
            ChangeScene(savedLevel==1?"Hospital":savedLevel==2?"PoliceStation":"Store");
        }
        else
        {
            bool restore = loadedSave != null && loadedSave.street;
            Vector2? savedPosition = restore ? new Vector2(loadedSave.x, loadedSave.y) : (Vector2?)null;
            EnterStreet(true, savedPosition);
        }
    }

    void EnterStreet(bool fresh, Vector2? savedPosition = null)
    {
        if (transitioning) return;
        loadedSave=null;
        onStreet=true; mode=Mode.Playing; location=LocationMap.CreateStreet();
        obstacles.Clear(); obstacles.AddRange(location.collisions); crates.Clear(); zombies.Clear();
        opening=0; selectedCrate=-1; spawnClock=0; nextSpawnDelay=22f;
        player = savedPosition.HasValue
            ? new Vector2(Mathf.Clamp(savedPosition.Value.x, .7f, 15.3f), Mathf.Clamp(savedPosition.Value.y, .7f, 9.3f))
            : (fresh ? new Vector2(7.9f, 2.5f) : StreetSpawn(level));
        streetGraceUntil = Time.time + 5f; // allow player to orient after scene change
        // Street encounters are intentionally lighter than indoor encounters.
        for(int i=0;i<2;i++) { var pos=new Vector2(3.6f+i*8.4f,4.6f); zombies.Add(new Zombie{pos=pos,anchor=pos,waypoint=pos,hp=2,facing=Vector2.down}); }
        EnsureFreeStreetPosition(ref player, .27f);
        start=player;
        ChangeScene("Street"); SaveWorld();
        Say("STREET: approach the highlighted building door and press E");
    }

    void UpdateStreetInteraction()
    {
        if (transitioning) return;
        if(completedMask==7 && Vector2.Distance(player, extractionPoint)<1.05f && Press(KeyCode.E))
        {
            survived=true;
            SaveWorld();
            mode=Mode.Won;
            PlayWin();
            return;
        }

        for(int i=0;i<3;i++)
        {
            if(Vector2.Distance(player,streetDoors[i])>1.25f) continue;
            if(Press(KeyCode.E))
            {
                if(i>0 && (completedMask & (1 << (i-1)))==0) { Say("LOCKED: finish the previous mission first!"); return; }
                if((completedMask & (1<<i))!=0) { Say("MISSION ALREADY COMPLETED"); return; }
                level=i+1; onStreet=false; start=new Vector2(1.5f,1.5f);
                StartLevel(level); RestoreBuildingProgress(); ChangeScene(level==1?"Hospital":level==2?"PoliceStation":"Store");
                SaveWorld(); return;
            }
        }
    }

    Vector2 StreetSpawn(int mission)
    {
        Vector2 door=streetDoors[Mathf.Clamp(mission-1,0,2)];
        return mission==3?door+Vector2.up*1.2f:door+Vector2.down*1.2f;
    }

    void SaveBuildingProgress()
    {
        if(onStreet || level<1 || level>3)return;
        int offset=(level-1)*itemNames.Length;
        for(int i=0;i<itemNames.Length;i++)buildingItems[offset+i]=collected[i];
        int mask=0;
        for(int i=0;i<crates.Count && i<30;i++)if(crates[i].opened)mask|=1<<i;
        buildingOpened[level-1]=mask;
    }

    void RestoreBuildingProgress()
    {
        int offset=(level-1)*itemNames.Length;
        for(int i=0;i<itemNames.Length;i++)collected[i]=buildingItems[offset+i];
        int mask=buildingOpened[level-1];
        for(int i=0;i<crates.Count && i<30;i++)crates[i].opened=(mask&(1<<i))!=0;
    }

    void ExitBuilding()
    {
        if (transitioning) return;
        SaveBuildingProgress();
        EnterStreet(false);
        Say("BACK ON STREET - FIND THE NEXT OPEN DOOR");
    }

    void CompleteBuilding()
    {
        if ((completedMask & (1<<(level-1)))!=0) return;
        completedMask |= 1<<(level-1);
        unlocked=Mathf.Min(3,level+1);
        PlayerPrefs.SetInt("TLP_Unlocked",unlocked); PlayerPrefs.Save();
        PlayWin();
        EnterStreet(false);
        Say(completedMask==7?"ALL MISSIONS COMPLETE!":"DELIVERED! Next building is unlocked.");
    }

    void ChangeScene(string next)
    {
        if(!gameObject.activeInHierarchy) return;
        StartCoroutine(SwapWorldScene(next));
    }

    IEnumerator SwapWorldScene(string next)
    {
        transitioning=true;
        string previous=activeWorldScene;
        // Loading is additive: bootstrap, camera, audio and PatrolGame stay alive.
        if(!SceneManager.GetSceneByName(next).isLoaded)
        {
            var op=SceneManager.LoadSceneAsync(next,LoadSceneMode.Additive);
            if(op==null) { Debug.LogError("Scene missing from Build Settings: "+next); transitioning=false; yield break; }
            yield return op;
        }
        Scene scene=SceneManager.GetSceneByName(next);
        if(scene.IsValid()) SceneManager.SetActiveScene(scene);
        activeWorldScene=next;
        if(!string.IsNullOrEmpty(previous) && previous!=next && SceneManager.GetSceneByName(previous).isLoaded)
            yield return SceneManager.UnloadSceneAsync(previous);
        transitioning=false;
    }

    void SaveWorld()
    {
        SaveBuildingProgress();
        var save=new WorldSave{completed=completedMask,unlocked=unlocked,level=level,street=onStreet,x=player.x,y=player.y,ammo=ammo,stamina=stamina,upgradedRevolver=upgradedRevolver,survived=survived,items=(int[])collected.Clone(),buildingItems=(int[])buildingItems.Clone(),buildingOpened=(int[])buildingOpened.Clone()};
        var opened=new System.Collections.Generic.List<int>();
        for(int i=0;i<crates.Count;i++) if(crates[i].opened) opened.Add(i);
        save.opened=opened.ToArray();
        try { File.WriteAllText(SavePath,JsonUtility.ToJson(save,true)); }
        catch(Exception ex) { Debug.LogWarning("Save failed: "+ex.Message); }
    }

    void LoadWorldSave()
    {
        try { if(!File.Exists(SavePath)) return; var save=JsonUtility.FromJson<WorldSave>(File.ReadAllText(SavePath));
            if(save==null)return; loadedSave=save; if(save.buildingItems!=null)Array.Copy(save.buildingItems,buildingItems,Math.Min(buildingItems.Length,save.buildingItems.Length)); if(save.buildingOpened!=null)Array.Copy(save.buildingOpened,buildingOpened,Math.Min(buildingOpened.Length,save.buildingOpened.Length)); completedMask=save.completed&7; survived=save.survived; upgradedRevolver=save.upgradedRevolver || (save.buildingItems!=null && save.buildingItems.Length>24 && save.buildingItems[24]>0); unlocked=Mathf.Clamp(save.unlocked,1,3); level=Mathf.Clamp(save.level,1,3); ammo=Mathf.Max(0,save.ammo); stamina=Mathf.Clamp(save.stamina,0,100);
        } catch(Exception ex) { Debug.LogWarning("Save read failed: "+ex.Message); }
    }

    void OnApplicationPause(bool paused) { if(paused && mode==Mode.Playing) SaveWorld(); }
    void OnApplicationQuit() { if(mode==Mode.Playing || mode==Mode.Paused) SaveWorld(); }
}
