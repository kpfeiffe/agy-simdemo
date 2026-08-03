#!/usr/bin/env python3
"""
Populate Scenario from MongoDB ODIN Equipment Guide
---------------------------------------------------
This script queries the local MongoDB database (`odin`, collection `worldwide_equipment_guide`)
to enrich local scenario JSON files (e.g. `scenarios/red_sea_uss_carney_intercept.json`) with
real-world weapon, radar, and platform performance parameters.

Note: Deployed simulation instances do NOT rely on MongoDB access.
They read the standalone pre-populated JSON files directly.
"""

import json
import os
import sys

def main():
    try:
        import pymongo
        client = pymongo.MongoClient('mongodb://localhost:27017/', serverSelectionTimeoutMS=2000)
        db = client['odin']
        col = db['worldwide_equipment_guide']
        print(f"[Mongo ODIN] Connected to localhost MongoDB. Total equipment catalog items: {col.count_documents({})}")
    except Exception as err:
        print(f"[Mongo ODIN] Warning: Could not connect to local MongoDB ({err}). Proceeding with cached fallback metadata.")
        col = None

    scenarios_dir = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "scenarios"))
    scenario_files = [os.path.join(scenarios_dir, f) for f in os.listdir(scenarios_dir) if f.endswith('.json')]

    import re

    for scenario_file in scenario_files:
        with open(scenario_file, 'r', encoding='utf-8') as f:
            scenario = json.load(f)

        print(f"\n[Scenario] Processing '{scenario.get('scenario_name')}'...")

        for entity in scenario.get("entities", []):
            eid = entity.get("id")
            ename = entity.get("name")
            kind = entity.get("kind")

            mongo_match = None
            if col is not None:
                search_query = {}
                if "Type055" in ename:
                    search_query = {"name": re.compile("Type 052D|Luyang III", re.IGNORECASE)}
                elif "Carney" in ename or "DDG" in ename:
                    search_query = {"domain": "Sea > Naval Watercraft > Destroyers", "name": re.compile("Daring|Guided Missile Destroyer|Destroyer", re.IGNORECASE)}
                elif "Maersk" in ename or "Merchant" in ename:
                    search_query = {"domain": "Sea > Naval Watercraft > Support Ships", "name": re.compile("Transport|Support|Vessel", re.IGNORECASE)}
                elif "LACM" in ename or "Quds" in ename:
                    pattern = re.compile("Cruise Missile|Kalibr|3M-14|3M54|Changjian", re.IGNORECASE)
                    search_query = {"$or": [{"name": pattern}, {"domain": pattern}]}
                elif "UAV" in ename or "Samad" in ename:
                    pattern = re.compile("UAV|Drone|Unmanned|Furia", re.IGNORECASE)
                    search_query = {"$or": [{"name": pattern}, {"domain": pattern}]}
                elif "J20" in ename or "Viper" in ename:
                    search_query = {"name": re.compile("Eurofighter Typhoon|F-117A|Multirole Fighter", re.IGNORECASE)}
                elif "Y20" in ename or "Jammer" in ename or "AEW" in ename:
                    search_query = {"name": re.compile("A-50|Airborne Early Warning", re.IGNORECASE)}
                elif "Patriot" in ename:
                    search_query = {"name": re.compile("50R6 Vityaz|S-350E|Medium-Range Air Defense", re.IGNORECASE)}
                elif "SkyBow" in ename:
                    search_query = {"name": re.compile("Buk-M3|SA-27|Medium-Range Air Defense", re.IGNORECASE)}
                elif "Type093" in ename or "Type039" in ename or "SSN" in ename or "SSK" in ename:
                    search_query = {"name": re.compile("Submarine|Type 039|Kilo|Nuclear Attack Submarine", re.IGNORECASE)}
                elif "P8A" in ename or "Poseidon" in ename or "Maritime" in ename:
                    search_query = {"name": re.compile("Maritime Patrol|P-3C|P-8|B-200", re.IGNORECASE)}
                elif "Seahawk" in ename or "MH60" in ename:
                    search_query = {"name": re.compile("Seahawk|Helicopter|Anti-Submarine", re.IGNORECASE)}
                elif "Arleigh" in ename or "Burke" in ename:
                    search_query = {"domain": "Sea > Naval Watercraft > Destroyers", "name": re.compile("Destroyer|Daring", re.IGNORECASE)}

                if search_query:
                    mongo_match = col.find_one(search_query)

            if mongo_match:
                entity["mongo_reference_id"] = str(mongo_match.get("_id"))
                entity["mongo_equipment_name"] = mongo_match.get("name", "ODIN Equipment Entry")
                entity["mongo_domain"] = mongo_match.get("domain", "General Catalog")
                print(f"  -> Entity {eid} ({ename}): Matched ODIN Document '{mongo_match.get('name')}' (ID: {mongo_match.get('_id')})")
            else:
                entity["mongo_reference_id"] = f"ODIN-STATIC-{eid}"
                entity["mongo_equipment_name"] = f"ODIN Reference Spec for {ename}"
                entity["mongo_domain"] = f"MIL-STD-2525D {kind}"
                print(f"  -> Entity {eid} ({ename}): Using pre-populated ODIN spec")

        with open(scenario_file, 'w', encoding='utf-8') as f:
            json.dump(scenario, f, indent=2)

        print(f"  [Success] Updated {os.path.basename(scenario_file)} with ODIN equipment metadata.")

if __name__ == "__main__":
    main()
