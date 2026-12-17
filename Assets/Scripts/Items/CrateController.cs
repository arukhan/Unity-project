using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public partial class PatrolGame : MonoBehaviour
{
    void UpdateCrates()
    {
        selectedCrate = -1;
        float nearest = 1.05f;

        for (int i = 0; i < crates.Count; i++)
        {
            if (!crates[i].opened)
            {
                float dist = Vector2.Distance(player, crates[i].pos);

                if (dist < nearest)
                {
                    nearest = dist;
                    selectedCrate = i;
                }
            }
        }

        if (selectedCrate >= 0 && Press(KeyCode.E))
        {
            Crate c = crates[selectedCrate];
            c.opened = true;
            boxSearchCount++;

            PlayCrateSearch(c.item >= 0 || c.item == -2);

            if (c.item == -2)
            {
                ammo += 5;
                Say("Found 5 bullets!");
            }
            else if (c.item < 0)
            {
                Say("Empty crate!");
            }
            else
            {
                collected[c.item]++;

                if (c.item == 8 && !upgradedRevolver)
                {
                    upgradedRevolver = true;
                    upgradeNoticeUntil = Time.time + 5.5f;
                }
                if (c.item == 9)
                    ammo += 6;

                Say("Found: " + itemNames[c.item]);
            }
            SaveWorld();
        }
    }
}