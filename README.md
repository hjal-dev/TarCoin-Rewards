# TarCoin Rewards

Earn TarCoins by playing raids, completing tasks and unlocking achievements. Spend them in [Expansion Store](https://github.com/hjal-dev/ExpansionStore).

## Table of Contents

- [Features](#features)
- [Installation](#installation)
- [What pays TarCoins](#what-pays-tarcoins)
  - [Achievements](#achievements)
  - [Tasks](#tasks)
  - [TarCoins found in raid](#tarcoins-found-in-raid)
  - [Raids](#raids)
  - [Milestones](#milestones)
- [Settings](#settings)
  - [In the game](#in-the-game)
  - [Server](#server)
- [Reporting a problem](#reporting-a-problem)
- [Updating and uninstalling](#updating-and-uninstalling)
- [Build this repository](#build-this-repository)
- [Credits and licence](#credits-and-licence)

## Features

- TarCoins for achievements, tasks and surviving raids
- TarCoins to find on bosses and guards and in safes
- TarCoin amounts appear on achievements and task rewards
- Every amount can be changed or switched off

## Installation

Install [Expansion Store](https://github.com/hjal-dev/ExpansionStore) first.

1. Close the game and the server.
2. Unzip `TarCoinRewards-<version>.zip` into your SPT folder.
3. Start the server, then the game.

Achievements and tasks you already finished count right away.

## What pays TarCoins

### Achievements

| Rarity | TarCoins |
|---|---|
| Common | 200 |
| Rare | 500 |
| Legendary | 1 000 |

### Tasks

92 special tasks pay once:

| Tier | Tasks | TarCoins |
|---|---|---|
| Common | 22 | 200 |
| Rare | 45 | 500 |
| Legendary | 21 | 1 000 |
| Epic | 3 | 2 000 |
| Ultimate | 1 (Collector) | 5 000 |

Daily tasks pay 25 and weekly tasks 100. A task finished with a Task Skip token pays nothing. After a prestige you keep your TarCoins, and tasks pay again.

### TarCoins found in raid

Bosses always carry one. Guards have a 10% chance and safes 15%. Bring it out and 50 is added to your balance. The coin's description shows what it's worth.

### Raids

Only PMC raids you survive pay. Scav raids don't count.

| For | TarCoins |
|---|---|
| Surviving | 10 |
| The first one each day | 50 |
| 3, 5 and 10 in a row | 25, 50 and 150 |
| A PMC kill | 3, up to 30 a raid |
| A boss kill | 50 |
| A kill from 200 m or more | 15, up to 45 a raid |
| A car or co-op extract | 15 |

After 10 in a row the count starts over. A run-through pays nothing but keeps your count. Dying resets it.

### Milestones

Every 10 levels pay 100, and a trader at max loyalty pays 200. Each one pays once, and they count from when you install the mod.

## Settings

### In the game

F12 > TarCoin Rewards > **Show messages** turns the messages on or off.

### Server

`SPT_Runtime/user/mods/TarCoinRewards/config.json`, read when the server starts. 0 switches a reward off.

| Setting | Default | What it does |
|---|---|---|
| `achievements` | 200, 500, 1000 | TarCoins by rarity |
| `achievementOverrides` | empty | Own amount for one achievement: `"id": 750` |
| `tasks` | 200 to 5000 | TarCoins by tier |
| `bossesCarryTarCoin` | `true` | `false`: bosses carry none |
| `guardChancePercent` | 10 | Chance that a guard carries one, 0 to 100 |
| `safeChancePercent` | 15 | Chance that a safe has one, 0 to 100 |
| `foundTarCoinValue` | 50 | What one found TarCoin is worth |
| `surviveRaid` | 10 | A survived raid |
| `firstRaidOfDay` | 50 | The first one of the day |
| `survivalStreaks` | 3, 5, 10 | Raids in a row and what they pay: `"3": 25` |
| `pmcKill`, `pmcKillLimit` | 3, 30 | Each PMC, and the most in one raid |
| `bossKill` | 50 | Each boss |
| `longShot`, `longShotLimit` | 15, 45 | Each long shot, and the most in one raid |
| `longShotMeters` | 200 | How far a long shot has to be |
| `carOrCoopExtract` | 15 | A car or co-op extract |
| `dailyTask`, `weeklyTask` | 25, 100 | Daily and weekly tasks |
| `everyTenLevels`, `maxTraderLoyalty` | 100, 200 | One-time rewards |

Which tasks pay is in `tasks.json` in the same folder. To add one, copy a line and change the task's id, name and tier.

## Reporting a problem

Include steps to reproduce the issue and both logs:

- `BepInEx/LogOutput.log`, from the game
- the newest file in `SPT_Runtime/user/logs/spt`, from the server

Grab the logs before restarting the game.

## Updating and uninstalling

- **Updating:** keep the `data` folder. It remembers your raids in a row and one-time rewards.
- **Uninstalling:** delete both `TarCoinRewards` folders. Your balance goes down by what achievements and tasks gave. It comes back when you install the mod again.

## Build this repository

Clone `ExpansionStore` and `ExpansionStore-API` alongside this repo and set up Expansion Store’s references. Run `Build-Release.ps1` from this repo to build the install ZIP in `Release/`.

## Credits and licence

TarCoin icon by Battlestate Games.

The TarCoin item comes from Expansion Store. See the [Expansion Store credits](https://github.com/hjal-dev/ExpansionStore#credits-and-licence).

Licensed under CC BY-NC-SA 4.0. See [LICENSE.md](LICENSE.md).
