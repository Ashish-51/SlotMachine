# Unity Slot Machine

A three-reel slot game built with Unity 6 and C#.

## How to run
1. Open the project in Unity 6.7 LTS (6000.7.1f1).
2. Choose **Slot Machine > Build Scene** (needed once).
3. Press **Play** and click the lever. A 16:9 Game view looks best.

## Rules
- A spin wins when the middle row shows three matching symbols.
- Bets: 10G, 50G or 100G. Starting balance: 500G.
- The payout is the bet multiplied by the symbol value, and includes the stake.

| Symbol | Copies on each 10-stop reel | Chance of three | Multiplier | Return |
|---|---|---|---|---|
| Cherry | 4 | 6.4% | 5 | 0.32 |
| Bell | 3 | 2.7% | 10 | 0.27 |
| BAR | 2 | 0.8% | 25 | 0.20 |
| Seven | 1 | 0.1% | 150 | 0.15 |
| **Total** | 10 | **10.0%** | | **94%** |

## Design notes
- **Fairness:** the game picks every stop with a cryptographic random generator and
  rejection sampling, before the animation begins.
- **Separation:** `SlotMath` holds the rules, `Reel` draws, `SlotMachine` runs the game,
  and `SlotSceneBuilder` assembles the scene.
- **Animation:** each reel accelerates, holds speed, brakes and bounces. Reels stop from left to right.
- **Extras:** bet selection, paytable popup, balance refill and a flashing win label.

## Limitations
The game has no sound and does not save the balance between sessions.
