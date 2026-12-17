using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public partial class PatrolGame : MonoBehaviour
{
    bool UpdateZombies(float dt)
    {
        spawnClock += dt;
        if (spawnClock >= nextSpawnDelay)
        {
            spawnClock = 0f;
            nextSpawnDelay = 10f;
            SpawnZombieAtEdge();
        }
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            Zombie z = zombies[i];
            if (z.dead)
            {
                z.deathClock += dt;
                if (z.deathClock >= CorpseLifetime) zombies.RemoveAt(i);
                continue;
            }
            z.hurtClock = Mathf.Max(0f, z.hurtClock - dt);
            z.attackClock = Mathf.Max(0f, z.attackClock - dt);
            if (onStreet) EnsureFreeStreetPosition(ref z.pos, ZombieRadius);
            float dist = Vector2.Distance(player, z.pos);
            bool streetProtected = onStreet && Time.time < streetGraceUntil;
            bool chasing = !streetProtected && dist < (onStreet ? 3.3f : 8f);
            float attackDistance = .52f;

            foreach (var c in crates)
            {
                if (Mathf.Abs(player.x - c.pos.x) < .30f + ZombieRadius &&
                    Mathf.Abs(player.y - c.pos.y) < .30f + ZombieRadius)
                {
                    attackDistance = .85f;
                    break;
                }
            }
            z.wanderAngle += dt * (.55f + .1f * (i % 5));
            Vector2 wander = new Vector2(Mathf.Cos(z.wanderAngle + z.phase), Mathf.Sin(z.wanderAngle + z.phase));

            Vector2 desired = chasing ? player : (onStreet ? z.anchor + wander * 1.5f : Vector2.Lerp(z.pos + wander * 2f, player, .45f));
            desired.x = Mathf.Clamp(
            desired.x, .5f + ZombieRadius, 15.5f - ZombieRadius);

            desired.y = Mathf.Clamp(
            desired.y, .5f + ZombieRadius, 9.5f - ZombieRadius);
            z.pathClock -= dt;
            if (z.pathClock <= 0f || Vector2.Distance(z.pos, z.waypoint) < .08f)
            {
                z.waypoint = FindNextWaypoint(z.pos, desired);
                z.pathClock = chasing ? .25f : .55f;
            }
            Vector2 direction = z.waypoint - z.pos;
            if (direction.sqrMagnitude > .0001f)
            {
                direction.Normalize();
                float zombieMoveSpeed = chasing ? 1.05f : .45f;
                if (z.fat) zombieMoveSpeed *= .65f;
                Vector2 step = Vector2.ClampMagnitude(
                z.waypoint - z.pos, zombieMoveSpeed * dt);
                Vector2 candidate = z.pos + new Vector2(step.x, 0f);
                if (!Blocked(candidate, ZombieRadius)) z.pos = candidate;
                candidate = z.pos + new Vector2(0f, step.y);
                if (!Blocked(candidate, ZombieRadius)) z.pos = candidate;
                z.facing = direction;
            }
            z.animClock += dt * (chasing ? 9f : 5f);
            if (!streetProtected && Vector2.Distance(player, z.pos) < attackDistance)
            {
                z.attackClock = .4f;
                Caught();
                return true;
            }
        }
        return false;
    }
}
