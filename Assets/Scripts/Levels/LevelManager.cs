using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public partial class PatrolGame : MonoBehaviour
{
    void StartLevel(int next)
    {
        level = next; mode = Mode.Playing; player = start; stamina = 100; opening = 0; selectedCrate = -1; ammo = 12; kills=0; shootTimer=0; spawnClock=0; nextSpawnDelay = 10f; facing=Vector2.down; isMoving=false; zombieGroanTimer = 2f;
        Array.Clear(collected, 0, collected.Length); crates.Clear(); zombies.Clear(); obstacles.Clear();

        location = LocationMap.Create(level);
        obstacles.AddRange(location.collisions);
        boxSearchCount = 0;
        var rng = new System.Random(1847 + level * 997);
        var pool = new List<int>();
        for (int i = 0; i < itemNames.Length; i++) for (int j = 0; j < requirements[level-1][i]; j++) pool.Add(i);
        for (int i = pool.Count; i < 17; i++) pool.Add(i%3==0 ? (level==1?4:level==2?2:0) : -1);
        for (int i = pool.Count-1; i > 0; i--) { int j = rng.Next(i+1); int temp=pool[i];pool[i]=pool[j];pool[j]=temp; }

        var candidates = new List<Vector2>();
        for (float y=1.15f; y<=8.85f; y+=.85f)
            for (float x=1.15f; x<=14.85f; x+=.85f)
            {
                Vector2 p = new Vector2(x,y);
                if (Blocked(p,.55f) || Vector2.Distance(p,start)<1.25f) continue;
                candidates.Add(p);
            }
        for (int i=candidates.Count-1;i>0;i--)
        {
            int j=rng.Next(i+1);
            Vector2 tmp=candidates[i]; candidates[i]=candidates[j]; candidates[j]=tmp;
        }

        var regions = new List<Vector2>[4];
        for(int i=0;i<4;i++) regions[i]=new List<Vector2>();
        foreach(Vector2 p in candidates)
            regions[(p.x>=8f?1:0)+(p.y>=5f?2:0)].Add(p);
        int placed=0;
        while(placed<pool.Count)
        {
            bool any=false;
            for(int region=0;region<4 && placed<pool.Count;region++)
            {
                var options=regions[region];
                for(int j=options.Count-1;j>=0;j--)
                {
                    Vector2 pos=options[j];
                    bool near=false;
                    foreach(Crate c in crates)
                        if(Vector2.Distance(c.pos,pos)<1.45f){near=true;break;}
                    if(near)options.RemoveAt(j);
                }
                if(options.Count==0)continue;
                Vector2 chosen=options[options.Count-1];
                options.RemoveAt(options.Count-1);
                crates.Add(new Crate {pos=chosen,item=pool[placed++]});
                any=true;
            }
            if(!any)break;
        }
        // Keep the former SAFE corner useful: guarantee a searchable crate there.
        // This is an ordinary crate and participates in the same deterministic save order.
        if (level == 1)
        {
            Vector2 oldSafeCorner = new Vector2(13.7f, 8.4f);
            if (!Blocked(oldSafeCorner, .48f, false))
            {
                int nearestIndex = -1;
                float nearestDistance = float.MaxValue;
                for (int i = 0; i < crates.Count; i++)
                {
                    float distance = Vector2.Distance(crates[i].pos, oldSafeCorner);
                    if (distance < nearestDistance) { nearestDistance = distance; nearestIndex = i; }
                }
                if (nearestIndex >= 0 && nearestDistance > .7f)
                {
                    // Relocate a crate rather than creating a new item or changing its index.
                    // No overlap with other crates or furniture is permitted.
                    bool clear = true;
                    for (int i = 0; i < crates.Count; i++)
                        if (i != nearestIndex && Vector2.Distance(crates[i].pos, oldSafeCorner) < 1.1f) clear = false;
                    if (clear) crates[nearestIndex].pos = oldSafeCorner;
                }
            }
        }
        var emptyCrates = new List<int>();

        for (int i = 0; i < crates.Count; i++)
        {
            if (crates[i].item == -1)
                emptyCrates.Add(i);
        }

        if (emptyCrates.Count > 0)
        {
            int randomIndex = rng.Next(emptyCrates.Count);
            crates[emptyCrates[randomIndex]].item = -2;
        }

        SpawnInitialZombies();
        Say("Search crates, avoid zombies, collect all supplies to unlock the next building!");
    }

    bool Blocked(Vector2 p, float radius, bool checkCrates = true)
{
    if (p.x < .5f + radius ||
        p.x > 15.5f - radius ||
        p.y < .5f + radius ||
        p.y > 9.5f - radius)
        return true;

    foreach (var r in obstacles)
    {
        if (p.x > r.xMin - radius &&
            p.x < r.xMax + radius &&
            p.y > r.yMin - radius &&
            p.y < r.yMax + radius)
            return true;
    }

    if (checkCrates)
    {
        foreach (var c in crates)
        {
            float crateHalfSize = .30f;

            if (Mathf.Abs(p.x - c.pos.x) < crateHalfSize + radius &&
                Mathf.Abs(p.y - c.pos.y) < crateHalfSize + radius)
                return true;
        }
    }

    return false;
}

    // Recover a street actor from overlapping scenery (e.g. old saved positions).
    void EnsureFreeStreetPosition(ref Vector2 position, float radius)
    {
        if (!onStreet || !Blocked(position, radius, false)) return;
        Vector2 origin = position;
        for (float r = .15f; r <= 4f; r += .15f)
        {
            for (int k = 0; k < 32; k++)
            {
                float angle = k * Mathf.PI * 2f / 32f;
                Vector2 candidate = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                if (!Blocked(candidate, radius, false)) { position = candidate; return; }
            }
        }
    }

    void CheckMissionCompletion()
    {
        if ((completedMask & (1 << (level-1))) != 0) return;
        for(int i=0;i<itemNames.Length;i++)
            if(collected[i]<requirements[level-1][i]) return;
        // Unlock immediately; player can leave through the normal exit door.
        completedMask |= 1 << (level-1);
        unlocked=Mathf.Min(3,level+1);
        PlayerPrefs.SetInt("TLP_Unlocked",unlocked); PlayerPrefs.Save();
        SaveBuildingProgress(); SaveWorld(); PlayWin();
        Say(level==3?"ALL SUPPLIES FOUND! RETURN TO STREET.":"SUPPLIES COMPLETE! NEXT BUILDING UNLOCKED. EXIT [E]");
    }

}
