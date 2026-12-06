ITEMS = {
    "Survival Permit": 7100000,
    "resourceWood": 7100001,
    "resourceScrapIron": 7100002,
    "resourceClayLump": 7100003,
    "resourceCoal": 7100004,
    "resourceGunPowder": 7100005,
    "resourceCloth": 7100006,
    "resourceLeather": 7100007,
    "resourceDuctTape": 7100008,
    "resourceGlue": 7100009,
    "resourceForgedIron": 7100010,
    "resourceForgedSteel": 7100011,
    "foodCanChili": 7100012,
    "foodCanSham": 7100013,
    "medicalFirstAidBandage": 7100014,
    "medicalFirstAidKit": 7100015,
    "workstationSkillMagazine": 7100016,
    "vehiclesSkillMagazine": 7100017,
    "medicalSkillMagazine": 7100018,
    "harvestingToolsSkillMagazine": 7100019,
    "foodSkillMagazine": 7100020,
    "armorSkillMagazine": 7100021,
    "electricianSkillMagazine": 7100022,
    "repairToolsSkillMagazine": 7100023,
    "handgunsSkillMagazine": 7100024,
    "riflesSkillMagazine": 7100025,
    "toolCookingPot": 7100026,
    "toolCookingGrill": 7100027,
    "toolAnvil": 7100028,
    "toolForgeCrucible": 7100029,
}

FIXED = {
    "Biome: Forest": 7110001,
    "Biome: Desert": 7110002,
    "Biome: Snow": 7110003,
    "Biome: Wasteland": 7110004,
    "Biome: Burnt Forest": 7110005,
    "Craft: Wooden Club": 7110006,
    "Craft: Stone Axe": 7110007,
    "Craft: Campfire": 7110008,
    "Craft: Forge": 7110009,
    "Milestone: Level 5": 7110010,
    "Milestone: Level 10": 7110011,
    "Milestone: Level 20": 7110012,
    "Milestone: Level 40": 7110013,
    "Milestone: Survive First Horde Night": 7110014,
    "Quest: Trader: Tier 1: Clear": 7110015,
    "Quest: Trader: Tier 1: Fetch": 7110016,
    "Quest: Trader: Tier 1: Buried Supplies": 7110017,
    "Quest: Trader: Tier 2: Clear": 7110018,
    "Quest: Trader: Tier 2: Fetch": 7110019,
    "Quest: Trader: Tier 2: Buried Supplies": 7110020,
    "Quest: Trader: Tier 2: Infested Clear": 7110021,
    "Quest: Trader: Tier 2: Fetch and Clear": 7110022,
    "Quest: Trader: Tier 2: Restore Power": 7110023,
    "Quest: Trader: Tier 3: Clear": 7110024,
    "Quest: Trader: Tier 3: Fetch": 7110025,
    "Quest: Trader: Tier 3: Buried Supplies": 7110026,
    "Quest: Trader: Tier 3: Infested Clear": 7110027,
    "Quest: Trader: Tier 3: Fetch and Clear": 7110028,
    "Quest: Trader: Tier 3: Restore Power": 7110029,
    "Quest: Trader: Tier 4: Clear": 7110030,
    "Quest: Trader: Tier 4: Infested Clear": 7110031,
    "Quest: Trader: Tier 4: Fetch and Clear": 7110032,
    "Quest: Trader: Tier 4: Restore Power": 7110033,
    "Quest: Trader: Tier 5: Clear": 7110034,
    "Quest: Trader: Tier 5: Infested Clear": 7110035,
    "Quest: Trader: Tier 5: Fetch and Clear": 7110036,
    "Quest: Trader: Tier 6: Infested Clear": 7110037,
    "Craft: Workbench": 7110038,
    "Craft: Cement Mixer": 7110039,
    "Craft: Chemistry Station": 7110040,
    "Craft: Bicycle": 7110041,
    "Craft: Minibike": 7110042,
    "Craft: Motorcycle": 7110043,
    "Craft: 4x4 Truck": 7110044,
    "Craft: Gyrocopter": 7110045,
}

CACHE_BASE = 7120000
MAX_CACHES = 2000


# Stable extension IDs; never renumber legacy locations.
BIOME_NAMES = ('Forest', 'Desert', 'Snow', 'Wasteland', 'Burnt Forest')
BIOME_QUESTS = {f'Biome Quest: {biome}: Tier {tier}': 7110100 + index * 6 + tier
                for index, biome in enumerate(BIOME_NAMES) for tier in range(1, 7)}
HORDE_CHECKS = {f'Milestone: Survive Horde Night {n}': 7110200 + n for n in range(2, 11)}
FIXED.update(BIOME_QUESTS)
FIXED.update(HORDE_CHECKS)
ITEMS.update({'Slow Trap': 7100030})

PROGRESSIVE_REWARDS = {'Progressive Tool': (7100031, 3), 'Progressive Melee Weapon': (7100032, 3), 'Progressive Vehicle': (7100033, 5)}
ITEMS.update({name: data[0] for name, data in PROGRESSIVE_REWARDS.items()})

COMBAT_CHECKS = {f'Combat: Kill {n} Zombies': 7110300 + i for i, n in enumerate((10, 25, 50, 100, 200, 500, 1000), 1)}
COMBAT_CHECKS.update({f'Combat: Kill {name}': 7110310 + i for i, name in enumerate(('Feral', 'Radiated', 'Charged', 'Cop', 'Demolisher'), 1)})
FIXED.update(COMBAT_CHECKS)

AIRDROP_BASE = 7110400
AIRDROP_CHECKS = {f"Airdrop: Supply Crate {n:03d}": AIRDROP_BASE + n for n in range(1, 101)}
FIXED.update(AIRDROP_CHECKS)
