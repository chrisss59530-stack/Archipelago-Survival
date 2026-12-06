from BaseClasses import Tutorial
from worlds.AutoWorld import WebWorld
from Options import OptionGroup
from .options import (CacheCount, Goal, MaximumTraderTier, TraderChecks, CraftChecks, BiomeChecks,
                      ExtraGoals, GoalRequirement, LootProgressionLimit, ProtectLateChecks,
                      ResourceWeight, MagazineWeight, BiomeQuestBiomes, HordeCount, StartingKit,
                      TrapChance, ProgressiveEquipment, CombatChecks, AirdropCount)


class SurvivalWebWorld(WebWorld):
    game = "7 Days to Die"
    theme = "stone"
    game_info_languages = ["en", "fr"]
    option_groups = [
        OptionGroup("Survival Objectives", [Goal, ExtraGoals, GoalRequirement, HordeCount]),
        OptionGroup("Discovery Checks", [CacheCount, MaximumTraderTier, TraderChecks, CraftChecks, BiomeChecks, BiomeQuestBiomes, CombatChecks, AirdropCount]),
        OptionGroup("Progression Protection", [LootProgressionLimit, ProtectLateChecks]),
        OptionGroup("Rewards", [ResourceWeight, MagazineWeight, StartingKit, ProgressiveEquipment, TrapChance]),
    ]
    options_presets = {
        "Discovery": {"cache_count": "short", "maximum_trader_tier": 2, "starting_kit": "beginner", "loot_progression_limit": 30},
        "Standard": {"cache_count": "standard", "maximum_trader_tier": 4, "horde_count": 2, "starting_kit": "survivor"},
        "Hardcore": {"cache_count": "long", "maximum_trader_tier": 6, "horde_count": 3, "trap_chance": 5},
        "Epic": {"cache_count": "extended", "maximum_trader_tier": 6, "horde_count": 5, "extra_goals": ["trader_missions"], "progressive_equipment": True, "trap_chance": 10},
    }
    tutorials = [
        Tutorial("Multiworld Setup Guide", "Install and connect Archipelago Survival.", "English",
                 "setup_en.md", "setup/en", ["Chris"]),
        Tutorial("Multiworld Setup Guide", "Install and connect Archipelago Survival.", "French",
                 "setup_fr.md", "setup/fr", ["Chris"]),
    ]
