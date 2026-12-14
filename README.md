# Australian Lottery Simulator

A Windows desktop app (WPF, .NET 10) that simulates Australian lotteries:
**TattsLotto**, **Oz Lotto** and **Powerball**.

## What it does

1. Pick a game with the **Game** selector in the top-right corner.
2. Press **Simulate** to draw a random winning result and start generating tickets at full speed.
3. The app continuously generates random tickets in the background and tallies winners and payouts for every prize division.
4. While it runs, the same button becomes **Stop** — press it again to halt at any time. It also stops automatically when a ticket wins **Division 1**.
5. Press **Simulate** again for a fresh draw.

The UI shows:

- The winning numbers, plus the supplementary numbers or Powerball
- Every prize division with its match requirement and official odds
- The number of winning tickets in each division
- The prize paid per winner and the total payout for each division
- Overall totals: tickets played, rate, elapsed time and total payout
- Cost per ticket, total spend and the net gain/loss (payout minus spend), coloured green for a gain and red for a loss
- An editable Division 1 prize field (with **Set** / **Auto** and a link to the official site)

## Games and rules

| Game | Draw | Divisions | Division 1 odds |
| --- | --- | --- | --- |
| TattsLotto | 6 winning + 2 supplementary from 45 | 6 | 1 in 8,145,060 |
| Oz Lotto | 7 winning + 3 supplementary from 47 | 7 | 1 in 62,891,499 |
| Powerball | 7 winning from 35 + 1 Powerball from 20 | 9 | 1 in 134,490,400 |

Odds are calculated from the division rules, not hard-coded, and match the official tables:

**TattsLotto** (overall 1 in 42)

| Division | Match requirement | Odds (1 in) |
| --- | --- | --- |
| 1 | 6 winning numbers | 8,145,060 |
| 2 | 5 winning + 1 supplementary | 678,755 |
| 3 | 5 winning numbers | 36,690 |
| 4 | 4 winning numbers | 733 |
| 5 | 3 winning + 1 or 2 supplementary | 298 |
| 6 | 3 winning numbers | 53 |

**Oz Lotto** (overall 1 in 51)

| Division | Match requirement | Odds (1 in) |
| --- | --- | --- |
| 1 | 7 winning numbers | 62,891,499 |
| 2 | 6 winning + 1 supplementary | 2,994,834 |
| 3 | 6 winning numbers | 242,825 |
| 4 | 5 winning + 1 or 2 supplementary | 26,271 |
| 5 | 5 winning numbers | 4,497 |
| 6 | 4 winning numbers | 182 |
| 7 | 3 winning + 1, 2 or 3 supplementary | 71 |

**Powerball** (overall 1 in 44)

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

Prize amounts are realistic simulated dividends, randomised per draw. Division 1 pays a random amount in a realistic jackpot range for each game (TattsLotto $1M–$4M, Oz Lotto $4M–$20M, Powerball $5M–$30M); lower divisions pay typical fixed amounts.

## Controls

- **Game** – switch between TattsLotto, Oz Lotto and Powerball. Switching while a simulation is running stops it and resets the tallies.
- **Winning numbers** – leave the main and supplementary/Powerball balls blank and **Simulate** draws a random result each time. Type your own numbers into the balls (press **Tab** to move to the next one, or **Random** to fill them all) and the simulation uses that fixed result instead; **Clear** returns to random draws.
- **Simulate / Stop** – a single button. Press **Simulate** to draw the winning numbers and start generating tickets; it immediately becomes **Stop** while the simulation is running. Press it again to stop and keep the tallies. There is no speed selector — the simulation always runs at full speed, so a Division 1 winner is typically found in roughly 1–10 seconds depending on the game.
- **Division 1 prize** – enter the actual advertised jackpot so the simulation pays out that amount instead of a random one. Accepted formats include `6000000`, `$6,000,000` and `6M`; press **Set** to apply it, or **Auto** to return to a randomly simulated prize. The value is remembered separately for each game. It can be changed while a simulation is running and the payout/net figures update immediately.
- **Check site** – opens the official TattsLotto page in your browser. The site does not expose its live jackpot to plain HTTP requests (the page is rendered client-side and its API rejects unauthenticated calls), so an automatic fetch is not reliable — hence the editable field.

## Ticket generator

The **Ticket generator** sits beside the winning numbers and always works for the game currently selected in the simulator, so there is no separate game selector for it. Press **Generate ticket** to create a quick-pick ticket without running the simulation. The ticket starts with the game's standard number count (6 for TattsLotto, 7 for Oz Lotto and Powerball). Use the **− / +** buttons (or type a number) to select more main numbers and generate a system ticket: a TattsLotto ticket with 8 numbers, for example, covers 28 standard games. The summary shows the system size, how many standard games it covers and the total cost. Powerball tickets also show a red Powerball drawn from the separate 1–20 barrel. Each game's number count and last generated ticket are remembered when you switch games.

### Recent-number weighting

Turn on **Recent weighting** to make the generator avoid numbers drawn recently. The app fetches the two latest draws for the selected game from The Lott's public results endpoint (the data behind `https://www.thelott.com/tattslotto/results`) using `WinHttpHandler`. The latest draw's winning and supplementary numbers (8 for TattsLotto) get a 50% acceptance rate, or can be set to **ignore**; the previous draw's numbers get 25% or 50%. Numbers in both draws take the lower rate. The fetched numbers and draw numbers are shown below the controls, and the summary is marked `weighted`. If the site blocks the automatic fetch, enter the numbers yourself as `latest numbers | previous numbers` and press **Use entered**.

## Running

Open `LotterySimulator.slnx` in Visual Studio and press **F5**, or run:

```powershell
dotnet run --project LotterySimulator.csproj
```

Only one instance of the app runs at a time. Launching it again — including from a copy of the executable in a different folder or under a different name — restores and focuses the already-open window and exits the new launch immediately.

### Single-file release build

Build in **Release** (Visual Studio's Release configuration, or `dotnet build -c Release`). In addition to the normal build output, the project automatically publishes a self-contained executable at:

```
bin\Release\LotterySimulator.exe
```

Copy that one file to any Windows x64 machine and run it — the .NET runtime and every WPF assembly are bundled inside, so nothing else needs to be installed or copied alongside it. The file is around 140 MB and has no companion `.dll`, `.deps.json` or `.runtimeconfig.json`. Debug builds are unchanged (they still produce the usual framework-dependent output for fast iteration). **Clean** (or **Clean Solution**) deletes every compiled artefact for both Debug and Release, including `bin\Release\LotterySimulator.exe` and the entire `obj\` folder. The `bin\Debug` and `bin\Release` folders themselves are kept but emptied, so cleaning still works when a terminal or Explorer window is sitting in one of them. It also removes the `bin\Release\net10.0-windows` and `bin\Debug\net10.0-windows` subfolders that Visual Studio's design-time build recreates after a clean, leaving both folders empty. The next build performs a restore again automatically.

## Project structure

```
Games/TattsLotto.cs          TattsLotto definition
Games/OzLotto.cs             Oz Lotto definition
Games/Powerball.cs           Powerball definition
Games/GameCatalog.cs         Registry of games for the selector
Models/LotteryGame.cs        Game rules + combinatorial odds calculation
Models/PrizeDivision.cs      One prize division definition
Models/LotteryDraw.cs        A drawn result and its prize amounts
Simulation/SimulationEngine.cs   Background ticket generator and tallier
ViewModels/MainViewModel.cs  UI state, timer and bindings
MainWindow.xaml              Dark-themed WPF UI
```

## Adding another game

Add a new definition in `Games/` using the same `LotteryGame` / `PrizeDivision` shape and register it in `Games/GameCatalog.cs`. The odds calculator and simulation engine work from the division rules, so no engine changes are needed. `BonusKind` supports both supplementary numbers drawn from the main barrel and a separate bonus ball with its own pool.
