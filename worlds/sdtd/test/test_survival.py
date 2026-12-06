from unittest import TestCase

from .bases import SurvivalTestBase
from ..catalog import CACHE_BASE, FIXED, ITEMS, MAX_CACHES
from ..options import CacheCount


class TestCatalog(TestCase):
    def test_identifiers(self) -> None:
        self.assertEqual(len(set(ITEMS.values())), len(ITEMS))
        self.assertEqual(len(set(FIXED.values())), len(FIXED))
        self.assertFalse(set(FIXED.values()) & set(range(CACHE_BASE + 1, CACHE_BASE + MAX_CACHES + 1)))

    def test_cache_counts(self) -> None:
        for i, count in enumerate((60, 120, 240, 500, 1000, 2000)):
            with self.subTest(count=count):
                self.assertEqual(CacheCount(i).total, count)


class TestSurvival(SurvivalTestBase):
    options = {"cache_count": "short", "goal": "first_horde"}

    def test_permit_required(self) -> None:
        self.assertBeatable(False)
        self.collect_by_name("Survival Permit")
        self.assertBeatable(True)

    def test_pool_and_protocol(self) -> None:
        self.assertEqual(len(self.world.active_locations()), 105)
        self.assertEqual(self.world.fill_slot_data(), {"protocol": 3, "cache_count": 60, "goal": 2, "goal_groups": [[7110014]], "goal_any": False, "death_link": False, "horde_count": 1})
        for _ in range(50):
            self.assertNotEqual(self.world.get_filler_item_name(), "Survival Permit")


class TestEpic(SurvivalTestBase):
    options = {"cache_count": "epic", "goal": "level_40"}

    def test_epic_size(self) -> None:
        self.assertEqual(len(self.world.active_locations()), 2045)
        self.assertEqual(self.world.fill_slot_data()["goal"], 3)

class TestStartingPermit(SurvivalTestBase):
    options = {
        "cache_count": "short",
        "goal": "level_10",
        "start_inventory_from_pool": {"Survival Permit": 1},
    }

    def test_pool_option_is_recognized(self) -> None:
        self.assertEqual(self.world.options.start_inventory_from_pool.value, {"Survival Permit": 1})
        self.assertEqual(self.world.create_item("Survival Permit").code, ITEMS["Survival Permit"])

class TestConfigurableChecks(SurvivalTestBase):
    options = {"cache_count": "short", "maximum_trader_tier": 2, "craft_checks": False,
               "biome_checks": False, "loot_progression_limit": 0, "extra_goals": ["trader_missions"]}

    def test_locations_and_goals(self) -> None:
        names = self.world.active_locations()
        self.assertEqual(len(names), 74)
        self.assertFalse(any(n.startswith(("Craft:", "Biome:", "Quest: Trader: Tier 3")) for n in names))
        data = self.world.fill_slot_data()
        self.assertEqual(len(data["goal_groups"]), 2)
        self.assertEqual(len(data["goal_groups"][1]), 9)
        self.assertFalse(data["goal_any"])
        cache = self.multiworld.get_location("Loot: Cache 001", self.player)
        self.assertFalse(cache.item_rule(self.world.create_item("Survival Permit")))
        self.assertTrue(cache.item_rule(self.world.create_item("resourceWood")))

class TestAnyGoal(SurvivalTestBase):
    options = {"cache_count": "short", "extra_goals": ["all_biomes"], "goal_requirement": "any"}

    def test_goal_groups(self) -> None:
        data = self.world.fill_slot_data()
        self.assertTrue(data["goal_any"])
        self.assertEqual(sorted(map(len, data["goal_groups"])), [1, 5])
class TestExtendedOptions(SurvivalTestBase):
    options = {"cache_count": "short", "maximum_trader_tier": 2,
               "biome_quest_biomes": ["Forest", "Desert"], "horde_count": 3,
               "starting_kit": "beginner", "death_link": True, "trap_chance": 20, "progressive_equipment": True, "combat_checks": True}

    def test_extensions(self) -> None:
        names = self.world.active_locations()
        self.assertIn("Biome Quest: Forest: Tier 2", names)
        self.assertIn("Biome Quest: Desert: Tier 1", names)
        self.assertNotIn("Biome Quest: Forest: Tier 3", names)
        self.assertNotIn("Biome Quest: Snow: Tier 1", names)
        self.assertIn("Milestone: Survive Horde Night 3", names)
        self.assertNotIn("Milestone: Survive Horde Night 4", names)
        data = self.world.fill_slot_data()
        self.assertEqual(data["goal_groups"], [[7110014, 7110202, 7110203]])
        self.assertTrue(data["death_link"])
        loc = self.multiworld.get_location("Biome Quest: Desert: Tier 1", self.player)
        self.assertFalse(loc.item_rule(self.world.create_item("Survival Permit")))
        self.assertTrue(self.world.create_item("Slow Trap").trap)
        names = [item.name for item in self.multiworld.precollected_items[self.player]]
        self.assertIn("resourceWood", names)
        self.assertIn("medicalFirstAidBandage", names)
    def test_progressive_rewards(self) -> None:
        for name, count in {"Progressive Tool": 3, "Progressive Melee Weapon": 3, "Progressive Vehicle": 5}.items():
            self.assertEqual(sum(item.name == name and item.player == self.player for item in self.multiworld.itempool), count)
            self.assertFalse(self.world.create_item(name).advancement)
    def test_combat_checks(self) -> None:
        names = self.world.active_locations()
        self.assertEqual(len([n for n in names if n.startswith("Combat:")]), 12)
        loc = self.multiworld.get_location("Combat: Kill Demolisher", self.player)
        self.assertFalse(loc.item_rule(self.world.create_item("Survival Permit")))

class TestAirdrops(SurvivalTestBase):
    options = {"cache_count": "short", "airdrop_count": "ten"}

    def test_airdrop_locations(self) -> None:
        names = self.world.active_locations()
        self.assertEqual(len([n for n in names if n.startswith("Airdrop:")]), 10)
        loc = self.multiworld.get_location("Airdrop: Supply Crate 010", self.player)
        self.assertEqual(loc.address, 7110410)
        self.assertEqual(self.world.fill_slot_data()["protocol"], 4)
        self.assertFalse(loc.item_rule(self.world.create_item("Survival Permit")))
        self.assertTrue(loc.item_rule(self.world.create_item("resourceWood")))
