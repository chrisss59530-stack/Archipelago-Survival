from dataclasses import dataclass

from Options import Choice, Range, Toggle, DefaultOnToggle, OptionSet, DeathLink, PerGameCommonOptions, StartInventoryPool

class CacheCount(Choice):
    """Number of distinct eligible containers to discover."""
    display_name = "Loot checks"
    option_short = 0
    option_standard = 1
    option_long = 2
    option_extended = 3
    option_marathon = 4
    option_epic = 5
    default = 3

    @property
    def total(self) -> int:
        return (60, 120, 240, 500, 1000, 2000)[self.value]

class Goal(Choice):
    """Receive the Survival Permit and complete the selected survival milestone."""
    display_name = "Survival objective"
    option_level_10 = 0
    option_level_20 = 1
    option_first_horde = 2
    option_level_40 = 3
    default = 2

class MaximumTraderTier(Range):
    """Only include trader mission checks up to this rank. Does not change vanilla trader progression."""
    display_name = "Maximum Trader Tier"
    range_start = 1
    range_end = 6
    default = 6

class TraderChecks(DefaultOnToggle):
    """Include trader mission locations."""
    display_name = "Trader Mission Checks"

class CraftChecks(DefaultOnToggle):
    """Include crafting locations."""
    display_name = "Crafting Checks"

class BiomeChecks(DefaultOnToggle):
    """Include biome exploration locations."""
    display_name = "Biome Checks"

class ExtraGoals(OptionSet):
    """Additional objectives, combined with the main survival objective."""
    display_name = "Additional Goals"
    valid_keys = frozenset({"level_10", "level_20", "first_horde", "level_40", "all_biomes", "trader_missions"})
    default = frozenset()

class GoalRequirement(Choice):
    """Complete every selected objective or any one of them. The Survival Permit is always required."""
    display_name = "Goal Requirements"
    option_all = 0
    option_any = 1
    default = 0

class LootProgressionLimit(Range):
    """Progression items may only appear in the first N numbered loot checks. Zero excludes progression from loot entirely."""
    display_name = "Loot Progression Limit"
    range_start = 0
    range_end = 2000
    default = 60

class ProtectLateChecks(DefaultOnToggle):
    """Prevent progression items on advanced crafts, high-level milestones, dangerous biome visits and trader missions above tier 2. Useful items are still allowed."""
    display_name = "Protect Late Checks"

class ResourceWeight(Range):
    """Relative filler draw weight for raw resources."""
    display_name = "Resource Reward Weight"
    range_start = 0
    range_end = 10
    default = 3

class MagazineWeight(Range):
    """Relative filler draw weight for skill magazines."""
    display_name = "Magazine Reward Weight"
    range_start = 0
    range_end = 10
    default = 2

class BiomeQuestBiomes(OptionSet):
    """Optional extra checks for finishing a trader mission of each enabled tier in each selected biome. Only select biomes with suitable POIs in your map. No advancement items are placed on these checks."""
    display_name = "Biome Quest Rewards (Experimental)"
    valid_keys = frozenset({"Forest", "Desert", "Snow", "Wasteland", "Burnt Forest"})
    default = frozenset()

class HordeCount(Range):
    """Number of distinct blood moon nights to survive for the horde goal. One check per night, counted from native survival events."""
    display_name = "Blood Moon Nights"
    range_start = 1
    range_end = 10
    default = 1

class StartingKit(Choice):
    """Bonus starting rewards in the AP inbox, not automatic native crafting unlocks."""
    display_name = "Starting Reward Kit"
    option_none = 0
    option_beginner = 1
    option_survivor = 2
    option_explorer = 3
    default = 0

class TrapChance(Range):
    """Percentage of filler draws replaced by a short slowing trap. Zero disables traps. Experimental; no forced item loss or damage."""
    display_name = "Trap Chance"
    range_start = 0
    range_end = 20
    default = 0

class ProgressiveEquipment(Toggle):
    """Include progressive physical tool, melee weapon and vehicle rewards. Native recipes and skills remain unlocked normally; this is not recipe gating."""
    display_name = "Progressive Equipment Rewards"

class CombatChecks(Toggle):
    """Include native zombie kill milestones and first kills of five enemy types. These optional checks never contain advancement items."""
    display_name = "Combat Checks"

class AirdropCount(Choice):
    """Optional checks for opening distinct native supply crates. Keep air drops enabled in the game. No advancement items are placed here."""
    display_name = "Airdrop Checks (Experimental)"
    option_disabled = 0
    option_five = 5
    option_ten = 10
    option_twenty = 20
    option_fifty = 50
    option_hundred = 100
    default = 0

@dataclass
class SurvivalOptions(PerGameCommonOptions):
    cache_count: CacheCount
    airdrop_count: AirdropCount
    goal: Goal
    maximum_trader_tier: MaximumTraderTier
    trader_checks: TraderChecks
    craft_checks: CraftChecks
    biome_checks: BiomeChecks
    extra_goals: ExtraGoals
    goal_requirement: GoalRequirement
    loot_progression_limit: LootProgressionLimit
    protect_late_checks: ProtectLateChecks
    resource_weight: ResourceWeight
    magazine_weight: MagazineWeight
    biome_quest_biomes: BiomeQuestBiomes
    horde_count: HordeCount
    starting_kit: StartingKit
    trap_chance: TrapChance
    combat_checks: CombatChecks
    progressive_equipment: ProgressiveEquipment
    death_link: DeathLink
    start_inventory_from_pool: StartInventoryPool