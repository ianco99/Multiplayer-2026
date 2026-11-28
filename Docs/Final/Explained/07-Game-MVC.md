# The game: MVC on top of the framework

Unity project `Multijugador-2026`, three assemblies:

| Assembly | Engine | Contents |
|---|---|---|
| `Shooter.Architecture` | none (`noEngineReferences`) | models, rule controllers, events, tables, `ShooterGameplay` and `MenuGameplay` roots, `ClientSession` |
| `Shooter.View` | Unity | `ArenaGameplayView` / `MenuGameplayView`, views, Unity controllers (input, CharacterController, raycasts, NavMesh), runtime UI |
| `Shooter.Editor` | Editor | prefab/scene builders, project setup, build tools |

## Models (the only synced things)

| Model | typeID | Authority | Synced |
|---|---|---|---|
| `PlayerModel` | 10 | server / owner | position, yaw, pitch (Sortable); grounded, weapon, buff (Important); health (Important-Sortable); `WeaponState[]` (struct array); `isDead` (Critical) |
| `PlayerInputModel` | 11, `[OwnerAuthority]` | the owner | move, look (Sortable); fire held, jump/reload/switch sequence counters (Important) |
| `PowerUpModel` | 20 | server / power-up host | position, active, activation count (Important-Sortable), respawn seconds (Simple) |

RPCs: `PlayerModel.ReceiveDamage` and `ApplySpeedBuff` (Authority), `AnnounceRejection` and `PlayShotEffects` (Everyone), `PowerUpModel.RequestPickup` (Authority). Their bodies only raise events; the controllers decide (Request → Accepted/Rejected).

## Controllers

Engine-free, in `Architecture/Controllers`, each acting only on roots it is the authority of:

- `MatchControllerArchitecture`: on `PLAYING`, the server spawns both players, their inputs and the power-up (server authority) or each client requests its own and the lowest client id hosts the power-up (client authority); a death → `DeclareWinner(killer, KILL)`.
- `WeaponControllerArchitecture`: fire while held, cadence and magazine from table `Weapons`; **reload only while airborne**, **switch only on the ground**, otherwise `AnnounceRejection`.
- `DamageControllerArchitecture`: `ShotHitEvent` → `victim.ReceiveDamage`; on the victim's authority validates attacker identity and damage value, subtracts, kills.
- `PowerUpControllerArchitecture`: pickup by distance, respawn after a random 30–45 s from the match seed, then asks for a new point; `BuffControllerArchitecture`: ×1.5 move and jump for 10 s.

Unity controllers in `View/`: `PlayerInputControllerView` (Input System → local input model), `PlayerMotorControllerView` (CharacterController, 15 m/s, jump 5 m/s, gravity), `HitscanControllerView` (`Physics.RaycastNonAlloc` from the eye), `PowerUpSpawnPointControllerView` (random point → `NavMesh.SamplePosition` → `NavMesh.CalculatePath` from a spawn must be complete; no NavMesh agents).

## Frame order (`ArenaGameplayView.Update`)

```
gameplay.PullNetwork();            receive, apply, spawn/despawn, finish RPCs
playerInputControllerView.Tick();  local input into PlayerInputModel
playerMotorControllerView.Tick();  physics for roots this peer simulates
gameplay.TickLogic();              EventBus.Tick + rule controllers
gameplay.PushNetwork();            diff roots, send, resend, ping
hudView.Tick(); spectatorCameraView.Tick();
```

## Scenes and flow

`Menu` and one scene per map (`Arena`); the map id comes from the matchmaker ticket and becomes a scene name through table `Maps`. `ClientSession` is a persistent service that carries the name, the chosen transport and the pending match across scenes. Each scene has its own `NetworkService` (the matchmaker connection lives in the menu scene, the game connection in the arena). The dedicated server build contains only `Arena` and starts as a server when launched in batch mode.

## Data

`StreamingAssets/Blueprints/*.csv`: `Player` (300 HP, 15, 5), `Weapons` (pistol 12 / 0.4 s / 20, rifle 2 / 1.5 s / 70), `PowerUps`, `Arena Blocks` (60 × 60 m closed arena, low covers you can jump, tall covers only reachable buffed, two spawns), `Maps`, `Client` (authority of this build, matchmaker address), and the view tables `Network Prefabs View`, `Block Kinds View`, `Weapons View`.

## Verified

`SyncLab.exe --mode bot` plays real matches against the built Unity server (directly and through the matchmaker): both players spawn with 300 HP, the server moves capsules from client input, the power-up appears on a NavMesh point, grounded reload and airborne switch are rejected, airborne reload refills, hits reduce health, and the first kill ends the match. What still needs eyes: rendering, camera feel, UI layout, the client-authority match between two Unity clients.
