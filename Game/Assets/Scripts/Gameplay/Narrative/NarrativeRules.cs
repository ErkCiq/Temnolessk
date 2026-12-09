using System;

namespace Temnolessk.Gameplay.Narrative
{
    // The JSON may name only the operations implemented here; it cannot execute code.
    internal sealed class NarrativeCondition
    {
        private readonly string kind;
        private readonly int value;
        private readonly string name;

        private NarrativeCondition(string kind, int value, string name)
        {
            this.kind = kind;
            this.value = value;
            this.name = name;
        }

        internal static NarrativeCondition Parse(ConditionDocument data)
        {
            if (data == null) throw new ArgumentException("A condition cannot be null.");
            switch (data.kind)
            {
                case "gold_at_least":
                case "day_is":
                    if (data.value <= 0) throw new ArgumentException("The condition value must be positive.");
                    break;
                case "visited":
                case "not_visited":
                case "can_record_visit":
                    NarrativeRules.ParseLocation(data.name);
                    break;
                case "fact_true":
                case "fact_false":
                    NarrativeRules.ValidateFact(data.name);
                    break;
                case "first_day_evening":
                    break;
                case "night_location_is":
                    NarrativeRules.ParseNightLocation(data.name);
                    break;
                default:
                    throw new ArgumentException("Unsupported narrative condition: " + data.kind);
            }
            return new NarrativeCondition(data.kind, data.value, data.name);
        }

        internal bool IsMet(GameState state)
        {
            switch (kind)
            {
                case "gold_at_least": return state.Gold >= value;
                case "day_is": return state.Day == value;
                case "visited": return NarrativeRules.WasVisited(state, name);
                case "not_visited": return !NarrativeRules.WasVisited(state, name);
                case "can_record_visit": return NarrativeRules.CanRecordVisit(state, name);
                case "fact_true": return NarrativeRules.HasFact(state, name);
                case "fact_false": return !NarrativeRules.HasFact(state, name);
                case "first_day_evening": return state.IsFirstDayEvening;
                case "night_location_is": return state.NightLocation == NarrativeRules.ParseNightLocation(name);
                default: throw new InvalidOperationException("Unknown validated condition.");
            }
        }
    }

    internal sealed class NarrativeAction
    {
        private readonly string kind;
        private readonly int value;
        private readonly string name;

        private NarrativeAction(string kind, int value, string name)
        {
            this.kind = kind;
            this.value = value;
            this.name = name;
        }

        internal static NarrativeAction ParseSingle(ActionDocument[] actions)
        {
            if (actions == null || actions.Length == 0) return null;
            if (actions.Length != 1 || actions[0] == null)
                throw new ArgumentException("At most one state action is allowed per transition.");

            ActionDocument data = actions[0];
            switch (data.kind)
            {
                case "spend_gold":
                case "add_gold":
                    if (data.value <= 0) throw new ArgumentException("The action value must be positive.");
                    break;
                case "record_visit":
                    NarrativeRules.ParseLocation(data.name);
                    break;
                case "record_fact":
                    NarrativeRules.ValidateFact(data.name);
                    break;
                case "book_lodging":
                    NarrativeRules.ParseLodging(data.name);
                    break;
                case "resolve_hunters":
                    if (data.name != "victory" && data.name != "defeat")
                        throw new ArgumentException("Unsupported hunters outcome: " + data.name);
                    break;
                default:
                    throw new ArgumentException("Unsupported narrative action: " + data.kind);
            }
            return new NarrativeAction(data.kind, data.value, data.name);
        }

        internal bool CanApply(GameState state)
        {
            switch (kind)
            {
                case "spend_gold": return state.Gold >= value;
                case "add_gold": return value <= int.MaxValue - state.Gold;
                case "record_visit": return NarrativeRules.CanRecordVisit(state, name);
                case "record_fact": return true; // Re-entering a recorded fact is harmless.
                case "book_lodging": return state.CanBookFirstNightLodging(NarrativeRules.ParseLodging(name));
                case "resolve_hunters": return !state.HuntersCombatResolved;
                default: throw new InvalidOperationException("Unknown validated action.");
            }
        }

        internal bool TryApply(GameState state)
        {
            if (!CanApply(state)) return false;
            switch (kind)
            {
                case "spend_gold": return state.TrySpendGold(value);
                case "add_gold": state.AddGold(value); return true;
                case "record_visit": return state.TryRecordFirstVisit(NarrativeRules.ParseLocation(name));
                case "record_fact":
                    if (!NarrativeRules.HasFact(state, name)) NarrativeRules.RecordFact(state, name);
                    return true;
                case "book_lodging": return state.TryBookFirstNightLodging(NarrativeRules.ParseLodging(name));
                case "resolve_hunters": return state.TryRecordHuntersCombatResult(name == "victory");
                default: throw new InvalidOperationException("Unknown validated action.");
            }
        }
    }

    internal static class NarrativeRules
    {
        internal static FirstNightLodging ParseLodging(string name)
        {
            switch (name)
            {
                case "room": return FirstNightLodging.Room;
                case "stable": return FirstNightLodging.Stable;
                default: throw new ArgumentException("Unsupported lodging: " + name);
            }
        }

        internal static FirstNightLocation ParseNightLocation(string name)
        {
            switch (name)
            {
                case "street": return FirstNightLocation.Street;
                case "room": return FirstNightLocation.Room;
                case "stable": return FirstNightLocation.Stable;
                default: throw new ArgumentException("Unsupported night location: " + name);
            }
        }

        internal static FirstDayLocation ParseLocation(string name)
        {
            switch (name)
            {
                case "church": return FirstDayLocation.Church;
                case "casino": return FirstDayLocation.Casino;
                case "mayor_house": return FirstDayLocation.MayorHouse;
                default: throw new ArgumentException("Unsupported location: " + name);
            }
        }

        internal static bool WasVisited(GameState state, string name)
        {
            switch (ParseLocation(name))
            {
                case FirstDayLocation.Church: return state.VisitedChurch;
                case FirstDayLocation.Casino: return state.VisitedCasino;
                case FirstDayLocation.MayorHouse: return state.VisitedMayorHouse;
                default: throw new InvalidOperationException("Unknown validated location.");
            }
        }

        internal static bool CanRecordVisit(GameState state, string name)
        {
            return state.Day == 1 && state.LocationsVisited < 2 && !WasVisited(state, name);
        }

        internal static void ValidateFact(string name)
        {
            switch (name)
            {
                case "rum_consumed":
                case "casino_clue":
                case "crypt_found":
                case "deacon_letter_read":
                case "isolda_met":
                case "isolda_invitation":
                case "box_quest_active":
                case "first_night_location":
                case "night_fight_started": return;
                case "hunters_combat_resolved": return;
                default: throw new ArgumentException("Unsupported story fact: " + name);
            }
        }

        internal static bool HasFact(GameState state, string name)
        {
            switch (name)
            {
                case "rum_consumed": return state.IsIntoxicated;
                case "casino_clue": return state.CasinoClue;
                case "crypt_found": return state.CryptFound;
                case "deacon_letter_read": return state.MayorClue && state.LetterFound;
                case "isolda_met": return state.IsoldaMet;
                case "isolda_invitation": return state.IsoldaInvitation;
                case "box_quest_active": return state.BoxQuestActive;
                case "first_night_location": return state.NightLocation != FirstNightLocation.Unknown;
                case "night_fight_started": return state.NightFightStarted && state.NightWounded;
                case "hunters_combat_resolved": return state.HuntersCombatResolved;
                default: throw new InvalidOperationException("Unknown validated story fact.");
            }
        }

        internal static void RecordFact(GameState state, string name)
        {
            switch (name)
            {
                case "rum_consumed": state.RecordRumConsumed(); return;
                case "casino_clue": state.RecordCasinoClue(); return;
                case "crypt_found": state.RecordCryptFound(); return;
                case "deacon_letter_read": state.RecordDeaconLetterRead(); return;
                case "isolda_met": state.RecordIsoldaMet(); return;
                case "isolda_invitation": state.RecordInvitationAccepted(); return;
                case "box_quest_active": state.RecordBoxQuestAccepted(); return;
                case "first_night_location": state.RecordFirstNightLocation(); return;
                case "night_fight_started": state.RecordNightFightStarted(); return;
                default: throw new InvalidOperationException("Unknown validated story fact.");
            }
        }
    }
}
