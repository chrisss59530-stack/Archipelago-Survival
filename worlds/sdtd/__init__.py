from typing import Any

from BaseClasses import Item, ItemClassification, Location, Region
from worlds.AutoWorld import World
from worlds.generic.Rules import add_item_rule

from .catalog import CACHE_BASE, FIXED, ITEMS, MAX_CACHES, BIOME_QUESTS, HORDE_CHECKS, PROGRESSIVE_REWARDS, COMBAT_CHECKS, AIRDROP_BASE, AIRDROP_CHECKS
from .options import SurvivalOptions
from .web_world import SurvivalWebWorld

GOALS = (
    "Milestone: Level 10",
    "Milestone: Level 20",
    "Milestone: Survive First Horde Night",
    "Milestone: Level 40",
)


class SurvivalItem(Item):
    game = "7 Days to Die"


class SurvivalLocation(Location):
    game = "7 Days to Die"


class SurvivalWorld(World):
    """Explore, craft and survive while exchanging discoveries with other games."""

    game = "7 Days to Die"
    web = SurvivalWebWorld()
    options_dataclass = SurvivalOptions
    options: SurvivalOptions
    item_name_to_id = ITEMS
    location_name_to_id = {
        **FIXED,
        **{f"Loot: Cache {i:03d}": CACHE_BASE + i for i in range(1, MAX_CACHES + 1)},
    }
    item_name_groups = {
        "Magazines": {name for name in ITEMS if name.endswith("SkillMagazine")},
        "Resources": {name for name in ITEMS if name.startswith("resource")},
    }
    location_name_groups = {
        "Loot": {name for name in location_name_to_id if name.startswith("Loot:")},
        "Crafting": {name for name in FIXED if name.startswith("Craft:")},
        "Biomes": {name for name in FIXED if name.startswith("Biome:")},
        "Trader quests": {name for name in FIXED if name.startswith("Quest:")},
        "Airdrops": set(AIRDROP_CHECKS), "Biome quests": set(BIOME_QUESTS), "Combat": set(COMBAT_CHECKS), "Blood moons": set(HORDE_CHECKS) | {GOALS[2]},
    }

    def active_locations(self) -> dict[str, int]:
        fixed = {name: code for name, code in FIXED.items()
                 if not (name in AIRDROP_CHECKS and code - AIRDROP_BASE > self.options.airdrop_count.value)
                 and not (name in COMBAT_CHECKS and not self.options.combat_checks)
                 and not (name in BIOME_QUESTS and (not self.options.trader_checks or name.split(":")[1].strip() not in self.options.biome_quest_biomes.value or int(name.rsplit(" ", 1)[1]) > self.options.maximum_trader_tier.value))
                 and not (name in HORDE_CHECKS and int(name.rsplit(" ", 1)[1]) > self.options.horde_count.value)
                 and not (name.startswith("Biome:") and not self.options.biome_checks)
                 and not (name.startswith("Craft:") and not self.options.craft_checks)
                 and not (name.startswith("Quest:") and (not self.options.trader_checks
                     or int(name.split(":")[2].strip().split()[1]) > self.options.maximum_trader_tier.value))}
        return {**fixed, **{f"Loot: Cache {i:03d}": CACHE_BASE + i
                           for i in range(1, self.options.cache_count.total + 1)}}

    def goal_groups(self) -> list[list[str]]:
        names = ("level_10", "level_20", "first_horde", "level_40")
        selected = {names[self.options.goal.value], *self.options.extra_goals.value}
        active = self.active_locations()
        groups = []
        for name in sorted(selected):
            if name in names:
                group = [GOALS[names.index(name)]]
                if name == "first_horde":
                    group.extend(n for n in active if n in HORDE_CHECKS)
            elif name == "all_biomes":
                group = [n for n in active if n.startswith("Biome:")]
            else:
                group = [n for n in active if n.startswith("Quest:")]
            if not group:
                raise ValueError(f"{self.player_name}: goal {name} has no enabled checks")
            groups.append(group)
        return groups

    def create_item(self, name: str) -> SurvivalItem:
        classification = (ItemClassification.progression if name == "Survival Permit" else
                          ItemClassification.trap if name == "Slow Trap" else
                          ItemClassification.filler if name.startswith(("resource", "food")) else ItemClassification.useful)
        return SurvivalItem(name, classification, ITEMS[name], self.player)

    def get_filler_item_name(self) -> str:
        # Only repeatable rewards; the permit must never be selected as filler.
        if self.random.randrange(100) < self.options.trap_chance.value:
            return "Slow Trap"
        names = [name for name in ITEMS if name not in {"Survival Permit", "Slow Trap", *PROGRESSIVE_REWARDS}]
        weights = [self.options.resource_weight.value if n.startswith("resource") else
                   self.options.magazine_weight.value if n.endswith("SkillMagazine") else 1 for n in names]
        return self.random.choices(names, weights=weights, k=1)[0]

    def create_regions(self) -> None:
        menu = Region("Menu", self.player, self.multiworld)
        survival = Region("Survival", self.player, self.multiworld)
        survival.add_locations(self.active_locations(), SurvivalLocation)
        victory = SurvivalLocation(self.player, "Survival Complete", None, survival)
        survival.locations.append(victory)
        victory.place_locked_item(SurvivalItem("Victory", ItemClassification.progression, None, self.player))
        menu.connect(survival)
        self.multiworld.regions.extend([menu, survival])

    def create_items(self) -> None:
        count = len(self.active_locations())
        pool = ["Survival Permit", *[name for name in ITEMS if name not in {"Survival Permit", "Slow Trap", *PROGRESSIVE_REWARDS}]]
        if self.options.progressive_equipment:
            pool.extend(name for name, (_, quantity) in PROGRESSIVE_REWARDS.items() for _ in range(quantity))
        kits = ((), ("resourceWood", "resourceCloth", "foodCanChili", "medicalFirstAidBandage"),
                ("resourceScrapIron", "resourceGlue", "foodCanSham", "medicalFirstAidKit"),
                ("resourceLeather", "resourceDuctTape", "foodCanChili", "medicalFirstAidBandage", "vehiclesSkillMagazine"))
        for name in kits[self.options.starting_kit.value]:
            self.multiworld.push_precollected(self.create_item(name))
        pool.extend(self.get_filler_item_name() for _ in range(count - len(pool)))
        self.multiworld.itempool.extend(self.create_item(name) for name in pool)

    def set_rules(self) -> None:
        # Vanilla equipment is not AP-locked. Protect time-consuming locations from
        # advancement placement instead of pretending that vanilla XP is an AP item.
        for name, code in self.active_locations().items():
            late_loot = code > CACHE_BASE and code - CACHE_BASE > self.options.loot_progression_limit.value
            late_fixed = (name.startswith("Quest:") and int(name.split(":")[2].strip().split()[1]) > 2
                          or name.startswith("Craft:") and name not in {"Craft: Wooden Club", "Craft: Stone Axe", "Craft: Campfire"}
                          or name.startswith("Biome:") and name != "Biome: Forest"
                          or name in {"Milestone: Level 20", "Milestone: Level 40", "Milestone: Survive First Horde Night"})
            if name in AIRDROP_CHECKS or name in COMBAT_CHECKS or name in BIOME_QUESTS or name in HORDE_CHECKS or late_loot or (self.options.protect_late_checks and late_fixed):
                add_item_rule(self.multiworld.get_location(name, self.player), lambda item: not item.advancement)
        groups = [[self.multiworld.get_location(name, self.player) for name in group] for group in self.goal_groups()]
        combine = any if self.options.goal_requirement.value == 1 else all
        victory = self.multiworld.get_location("Survival Complete", self.player)
        victory.access_rule = lambda state: state.has("Survival Permit", self.player) and combine(
            all(location.can_reach(state) for location in group) for group in groups)
        self.multiworld.completion_condition[self.player] = lambda state: state.has("Victory", self.player)

    def fill_slot_data(self) -> dict[str, Any]:
        return {"protocol": 4 if self.options.airdrop_count.value else 3, "cache_count": self.options.cache_count.total, "goal": self.options.goal.value,
                "goal_groups": [[FIXED[name] for name in group] for group in self.goal_groups()],
                "goal_any": self.options.goal_requirement.value == 1,
                "death_link": bool(self.options.death_link), "horde_count": self.options.horde_count.value}