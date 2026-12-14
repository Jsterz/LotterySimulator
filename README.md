# Australian Lottery Simulator

![Windows 10/11](https://img.shields.io/badge/Windows-10%2F11-0078D6?logo=windows&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)

A WPF app that simulates **TattsLotto**, **Oz Lotto** and **Powerball** — predicting winners, prizes and payouts at full speed.

## How it works

1. Pick a game with the **Game** selector.
2. Press **Simulate** — a winning draw is picked and random tickets are generated flat-out.
3. Watch winners and payouts tally up per division. It stops automatically on a **Division 1** win, or press **Stop** any time.

**On screen:**

- 🎱 Winning numbers (+ supplementary / Powerball)
- 🏆 Winners, prize per winner and payout for every division
- 💲 Tickets played, rate, elapsed time, spend and net gain/loss (🟢 gain / 🔴 loss)
- 💰 Editable Division 1 prize (**Set** / **Auto**)

## Games

| Game | Draw | Divisions | Division 1 odds | Division 1 prize |
| --- | --- | --- | --- | --- |
| TattsLotto | 6 winning + 2 supplementary from 45 | 6 | 1 in 8,145,060 | $1M–$4M |
| Oz Lotto | 7 winning + 3 supplementary from 47 | 7 | 1 in 62,891,499 | $4M–$20M |
| Powerball | 7 winning from 35 + 1 Powerball from 20 | 9 | 1 in 134,490,400 | $5M–$30M |

> Odds are calculated from the division rules (not hard-coded) and match the official tables. Lower divisions pay typical fixed amounts, randomised per draw.

<details>
<summary><b>TattsLotto odds</b> — overall 1 in 42</summary>

| Division | Match requirement | Odds (1 in) |
| --- | --- | --- |
| 1 | 6 winning numbers | 8,145,060 |
| 2 | 5 winning + 1 supplementary | 678,755 |
| 3 | 5 winning numbers | 36,690 |
| 4 | 4 winning numbers | 733 |
| 5 | 3 winning + 1 or 2 supplementary | 298 |
| 6 | 3 winning numbers | 53 |

</details>

<details>
<summary><b>Oz Lotto odds</b> — overall 1 in 51</summary>

| Division | Match requirement | Odds (1 in) |
| --- | --- | --- |
| 1 | 7 winning numbers | 62,891,499 |
| 2 | 6 winning + 1 supplementary | 2,994,834 |
| 3 | 6 winning numbers | 242,825 |
| 4 | 5 winning + 1 or 2 supplementary | 26,271 |
| 5 | 5 winning numbers | 4,497 |
| 6 | 4 winning numbers | 182 |
| 7 | 3 winning + 1, 2 or 3 supplementary | 71 |

</details>

<details>
<summary><b>Powerball odds</b> — overall 1 in 44</summary>

| Division | Match requirement | Odds (1 in) |
| --- | --- | --- |
| 1 | 7 numbers + Powerball | 134,490,400 |
| 2 | 7 numbers | 7,078,443 |
| 3 | 6 numbers + Powerball | 686,176 |
| 4 | 6 numbers | 36,115 |
| 5 | 5 numbers + Powerball | 16,943 |
| 6 | 4 numbers + Powerball | 1,173 |
| 7 | 5 numbers | 892 |
| 8 | 3 numbers + Powerball | 188 |
| 9 | 2 numbers + Powerball | 66 |

</details>

## Controls

| Control | What it does |
| --- | --- |
| **Game** | Switch between TattsLotto, Oz Lotto and Powerball. Switching mid-simulation stops it and resets the tallies. |
| **Simulate / Stop** | One button: starts a draw and generates tickets at full speed (a Division 1 winner typically lands in ~1–10 s), then becomes **Stop**. No speed selector. |
| **Winning numbers** | Leave blank for a random draw, or type your own balls (**Tab** to move, **Random** to fill, **Clear** to reset). |
| **Division 1 prize** | Use the real advertised jackpot instead of a random one — accepts `6000000`, `$6,000,000`, `6M`. Remembered per game; editable live while running. **Auto** returns to random. |
| **Check site** | Opens the official TattsLotto page. Its live jackpot can't be fetched reliably, hence the editable field above. |

## Ticket generator

A quick-pick generator beside the winning numbers, always for the currently selected game:

- **Generate ticket** — standard count (6 for TattsLotto, 7 for Oz Lotto/Powerball)
- **− / +** — add numbers for a system ticket (e.g. 8 TattsLotto numbers = 28 standard games); the summary shows games covered and cost
- 🔴 Powerball tickets also draw a Powerball from the separate 1–20 barrel
- Each game's count and last ticket are remembered when switching games

### Recent-number weighting

**Recent weighting** makes generated tickets avoid recently drawn numbers:

| Source | Acceptance rate |
| --- | --- |
| Latest draw | 50% — or set to **ignore** |
| Previous draw | 25% or 50% |
| In both draws | Lower of the two rates |

- Numbers are fetched from The Lott's public results (`https://www.thelott.com/tattslotto/results`) via `WinHttpHandler` and shown under the controls; weighted summaries are marked `weighted`
- If the fetch is blocked, type them yourself as `latest numbers | previous numbers` and press **Use entered**

## Adding another game

Add a definition in `Games/` (same `LotteryGame` / `PrizeDivision` shape) and register it in `Games/GameCatalog.cs` — the odds calculator and simulation engine need no changes. `BonusKind` covers both supplementary numbers from the main barrel and a separate bonus ball with its own pool.
