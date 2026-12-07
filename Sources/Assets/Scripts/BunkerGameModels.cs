using System;
using System.Collections.Generic;

namespace Bunker17
{
    [Serializable]
    public sealed class GameState
    {
        public int Day = 1;
        public int Survivors = 6;
        public int Food = 18;
        public int Energy = 12;
        public int Medicine = 2;

        public bool GeneratorWorking = true;
        public bool RadioWorking = true;
        public bool IllnessActive;
        public bool CoordinatesSent;

        public int ConsecutiveFoodShortages;
        public int UntreatedIllnessNights;

        public bool PowerSavingTonight;
        public bool IllnessStabilizedTonight;
        public bool BlackoutLastNight;

        public string LastLog = "The shelter is waiting for your first decision.";

        public int NightlyFoodCost => (Survivors + 1) / 2;
        public int NightlyEnergyCost => PowerSavingTonight ? 0 : (GeneratorWorking ? 1 : 2);
        public bool InfirmaryPowered => Energy > 0 && !PowerSavingTonight;
    }

    public sealed class EventChoice
    {
        public readonly string Title;
        public readonly string Description;
        public readonly Func<GameState, bool> IsAvailable;
        public readonly string Requirement;
        public readonly Action<GameState, List<string>> Apply;

        public EventChoice(
            string title,
            string description,
            Action<GameState, List<string>> apply,
            Func<GameState, bool> isAvailable = null,
            string requirement = "")
        {
            Title = title;
            Description = description;
            Apply = apply;
            IsAvailable = isAvailable ?? (_ => true);
            Requirement = requirement;
        }
    }

    public sealed class BunkerEvent
    {
        public readonly int Id;
        public readonly string Title;
        public readonly string Description;
        public readonly List<EventChoice> Choices;

        public BunkerEvent(int id, string title, string description, params EventChoice[] choices)
        {
            Id = id;
            Title = title;
            Description = description;
            Choices = new List<EventChoice>(choices);
        }
    }

    public static class GameContent
    {
        public static BunkerEvent CreateEvent(int id, GameState state)
        {
            switch (id)
            {
                case 1:
                    state.GeneratorWorking = false;
                    return new BunkerEvent(
                        1,
                        "GENERATOR STALLS",
                        "The generator coughs, slows, and settles into an uneven rhythm. It still provides power, but it will consume twice as much energy tonight.",
                        new EventChoice(
                            "Repair the generator",
                            "Restore normal energy use.",
                            (s, log) =>
                            {
                                s.GeneratorWorking = true;
                                log.Add("The generator was repaired.");
                            }),
                        new EventChoice(
                            "Search for medicine",
                            "Gain 2 medicine. The generator remains faulty.",
                            (s, log) =>
                            {
                                s.Medicine += 2;
                                log.Add("The supply run recovered 2 medicine.");
                            }),
                        new EventChoice(
                            "Enter power-saving mode",
                            "Use no energy tonight. The infirmary will be unpowered.",
                            (s, log) =>
                            {
                                s.PowerSavingTonight = true;
                                log.Add("The shelter entered power-saving mode.");
                            }));

                case 2:
                    return new BunkerEvent(
                        2,
                        "SPOILED RATIONS",
                        "Several food containers have swollen in storage. Keeping them may stretch the supplies, but nobody trusts the smell.",
                        new EventChoice(
                            "Discard the spoiled food",
                            "Lose 2 food and avoid illness.",
                            (s, log) =>
                            {
                                s.Food -= 2;
                                log.Add("2 spoiled food were discarded.");
                            },
                            s => s.Food >= 2,
                            "Requires 2 food"),
                        new EventChoice(
                            "Sterilize the containers",
                            "Spend 1 energy and preserve the food.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                log.Add("1 energy was used to sterilize the rations.");
                            },
                            s => s.Energy >= 1,
                            "Requires 1 energy"),
                        new EventChoice(
                            "Keep using them",
                            "Save the food, but illness begins.",
                            (s, log) =>
                            {
                                s.IllnessActive = true;
                                s.UntreatedIllnessNights = 0;
                                log.Add("The group kept the food. A fever began spreading.");
                            }));

                case 3:
                    state.IllnessActive = true;
                    return new BunkerEvent(
                        3,
                        "FEVER IN THE SHELTER",
                        "A survivor is feverish. Two untreated nights will cost a life. The infirmary can help only while it has power.",
                        new EventChoice(
                            "Use medicine",
                            "Consume 1 medicine and cure the illness.",
                            (s, log) =>
                            {
                                s.Medicine -= 1;
                                s.IllnessActive = false;
                                s.UntreatedIllnessNights = 0;
                                log.Add("The illness was treated successfully.");
                            },
                            s => s.Medicine >= 1 && s.InfirmaryPowered,
                            "Requires 1 medicine and a powered infirmary"),
                        new EventChoice(
                            "Order bed rest",
                            "Spend 1 food to stabilize the patient for tonight.",
                            (s, log) =>
                            {
                                s.Food -= 1;
                                s.IllnessStabilizedTonight = true;
                                log.Add("The patient was stabilized with food and rest.");
                            },
                            s => s.Food >= 1,
                            "Requires 1 food"),
                        new EventChoice(
                            "Ignore the fever",
                            "Spend nothing. The untreated-night counter advances.",
                            (s, log) => log.Add("The fever was left untreated.")));

                case 4:
                    return new BunkerEvent(
                        4,
                        "COLLAPSED STORAGE SHELF",
                        "A corroded shelf has collapsed behind a stack of crates. There is time to recover one useful cache.",
                        new EventChoice(
                            "Recover food",
                            "Spend 1 energy and gain 2 food.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                s.Food += 2;
                                log.Add("The group recovered 2 food for 1 energy.");
                            },
                            s => s.Energy >= 1,
                            "Requires 1 energy"),
                        new EventChoice(
                            "Recover medicine",
                            "Spend 1 energy and gain 1 medicine.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                s.Medicine += 1;
                                log.Add("The group recovered 1 medicine for 1 energy.");
                            },
                            s => s.Energy >= 1,
                            "Requires 1 energy"),
                        new EventChoice(
                            "Leave it alone",
                            "Avoid the unstable shelving.",
                            (s, log) => log.Add("The collapsed shelf was left untouched.")));

                case 5:
                    return new BunkerEvent(
                        5,
                        "NOISE AT THE AIRLOCK",
                        "Metal scrapes against the outer door. It might be a loose supply pack, or another part of the entrance giving way.",
                        new EventChoice(
                            "Investigate outside",
                            "Spend 1 energy and recover 3 food.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                s.Food += 3;
                                log.Add("A supply pack yielded 3 food for 1 energy.");
                            },
                            s => s.Energy >= 1,
                            "Requires 1 energy"),
                        new EventChoice(
                            "Barricade the door",
                            "Spend 1 food worth of packing material.",
                            (s, log) =>
                            {
                                s.Food -= 1;
                                log.Add("1 food was sacrificed to reinforce the airlock storage.");
                            },
                            s => s.Food >= 1,
                            "Requires 1 food"),
                        new EventChoice(
                            "Ignore the noise",
                            "Damaged storage may cost up to 2 food.",
                            (s, log) =>
                            {
                                int lost = Math.Min(2, s.Food);
                                s.Food -= lost;
                                log.Add(lost > 0 ? $"Damaged storage ruined {lost} food." : "There was no food left to damage.");
                            }));

                case 6:
                    return new BunkerEvent(
                        6,
                        "SUPPLY CRATE SIGNAL",
                        "A weak locator signal points to a sealed emergency crate near the surface access tunnel.",
                        new EventChoice(
                            "Retrieve food",
                            "Spend 2 energy and gain 6 food.",
                            (s, log) =>
                            {
                                s.Energy -= 2;
                                s.Food += 6;
                                log.Add("The supply run returned with 6 food.");
                            },
                            s => s.Energy >= 2,
                            "Requires 2 energy"),
                        new EventChoice(
                            "Retrieve medicine",
                            "Spend 2 energy and gain 2 medicine.",
                            (s, log) =>
                            {
                                s.Energy -= 2;
                                s.Medicine += 2;
                                log.Add("The supply run returned with 2 medicine.");
                            },
                            s => s.Energy >= 2,
                            "Requires 2 energy"),
                        new EventChoice(
                            "Stay inside",
                            "Take no risk and spend nothing.",
                            (s, log) => log.Add("The group ignored the supply signal.")));

                case 7:
                    return new BunkerEvent(
                        7,
                        "VENTILATION FAILURE",
                        "The ventilation fan is shaking the generator line. It can be repaired, bypassed, or left to strain the system.",
                        new EventChoice(
                            "Repair the ventilation",
                            "Spend 1 energy and restore the generator.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                s.GeneratorWorking = true;
                                log.Add("Ventilation and generator operation were restored.");
                            },
                            s => s.Energy >= 1,
                            "Requires 1 energy"),
                        new EventChoice(
                            "Bypass it for tonight",
                            "Use no nightly energy, but disable the infirmary.",
                            (s, log) =>
                            {
                                s.PowerSavingTonight = true;
                                log.Add("Ventilation was bypassed in power-saving mode.");
                            }),
                        new EventChoice(
                            "Ignore the vibration",
                            "The generator becomes faulty.",
                            (s, log) =>
                            {
                                s.GeneratorWorking = false;
                                log.Add("The strain left the generator faulty.");
                            }));

                case 8:
                    state.RadioWorking = false;
                    return new BunkerEvent(
                        8,
                        "DAMAGED RADIO WIRING",
                        "The transmitter cuts out. Without repairs, the shelter cannot send usable coordinates on day seven.",
                        new EventChoice(
                            "Repair with electrical parts",
                            "Spend 2 energy and restore the radio.",
                            (s, log) =>
                            {
                                s.Energy -= 2;
                                s.RadioWorking = true;
                                log.Add("The radio was repaired with electrical parts.");
                            },
                            s => s.Energy >= 2,
                            "Requires 2 energy"),
                        new EventChoice(
                            "Use medical insulation",
                            "Spend 1 medicine and restore the radio.",
                            (s, log) =>
                            {
                                s.Medicine -= 1;
                                s.RadioWorking = true;
                                log.Add("Medical material was used to repair the radio.");
                            },
                            s => s.Medicine >= 1,
                            "Requires 1 medicine"),
                        new EventChoice(
                            "Postpone the repair",
                            "The radio remains broken.",
                            (s, log) => log.Add("The radio repair was postponed.")));

                case 9:
                    return new BunkerEvent(
                        9,
                        "EXHAUSTED GROUP",
                        "The long confinement is taking its toll. Work has slowed and everyone needs a reason to keep going.",
                        new EventChoice(
                            "Serve an extra meal",
                            "Spend 2 food to raise spirits.",
                            (s, log) =>
                            {
                                s.Food -= 2;
                                log.Add("An extra meal restored the group's spirits.");
                            },
                            s => s.Food >= 2,
                            "Requires 2 food"),
                        new EventChoice(
                            "Take a rest day",
                            "Use no nightly energy, but disable the infirmary.",
                            (s, log) =>
                            {
                                s.PowerSavingTonight = true;
                                log.Add("The shelter took a quiet power-saving rest day.");
                            }),
                        new EventChoice(
                            "Push through",
                            "Spend 1 energy to keep the shelter operating normally.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                log.Add("The group pushed through at a cost of 1 energy.");
                            },
                            s => s.Energy >= 1,
                            "Requires 1 energy"));

                case 10:
                    return new BunkerEvent(
                        10,
                        "LEAKING MEDICINE CABINET",
                        "Condensation is dripping through the infirmary cabinet. The remaining medicine will not stay dry for long.",
                        new EventChoice(
                            "Seal the cabinet",
                            "Spend 1 energy and preserve the medicine.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                log.Add("The medicine cabinet was sealed.");
                            },
                            s => s.Energy >= 1,
                            "Requires 1 energy"),
                        new EventChoice(
                            "Improvise supplies",
                            "Spend 1 food and gain 1 medicine.",
                            (s, log) =>
                            {
                                s.Food -= 1;
                                s.Medicine += 1;
                                log.Add("The medic converted 1 food into 1 usable treatment.");
                            },
                            s => s.Food >= 1,
                            "Requires 1 food"),
                        new EventChoice(
                            "Do nothing",
                            "Lose 1 medicine if any remains.",
                            (s, log) =>
                            {
                                int lost = Math.Min(1, s.Medicine);
                                s.Medicine -= lost;
                                log.Add(lost == 1 ? "1 medicine was ruined by the leak." : "The empty cabinet had nothing left to lose.");
                            }));

                case 11:
                    return new BunkerEvent(
                        11,
                        "ROUTINE MAINTENANCE",
                        "For once, no new emergency demands attention. The group can spend the day improving its position.",
                        new EventChoice(
                            "Repair the generator",
                            "Restore normal generator operation.",
                            (s, log) =>
                            {
                                s.GeneratorWorking = true;
                                log.Add("Routine work restored the generator.");
                            },
                            s => !s.GeneratorWorking,
                            "Available while the generator is faulty"),
                        new EventChoice(
                            "Check the inventory",
                            "Careful accounting recovers 1 food.",
                            (s, log) =>
                            {
                                s.Food += 1;
                                log.Add("The inventory check recovered 1 food.");
                            }),
                        new EventChoice(
                            "Reduce power use",
                            "Use no nightly energy, but disable the infirmary.",
                            (s, log) =>
                            {
                                s.PowerSavingTonight = true;
                                log.Add("The shelter entered power-saving mode.");
                            }));

                case 12:
                    return new BunkerEvent(
                        12,
                        "FINAL TRANSMISSION",
                        "The evacuation aircraft is listening. This is the last chance to transmit Bunker 17's coordinates.",
                        new EventChoice(
                            "Transmit the coordinates",
                            "Spend 2 energy and send the full location data.",
                            (s, log) =>
                            {
                                s.Energy -= 2;
                                s.CoordinatesSent = true;
                                log.Add("The complete bunker coordinates were transmitted.");
                            },
                            s => s.RadioWorking && s.Energy >= 2,
                            "Requires a working radio and 2 energy"),
                        new EventChoice(
                            "Send a short SOS",
                            "Spend 1 energy. The signal lacks usable coordinates.",
                            (s, log) =>
                            {
                                s.Energy -= 1;
                                log.Add("A short SOS was sent, but it contained no usable coordinates.");
                            },
                            s => s.RadioWorking && s.Energy >= 1,
                            "Requires a working radio and 1 energy"),
                        new EventChoice(
                            "Remain silent",
                            "Spend nothing and abandon the transmission.",
                            (s, log) => log.Add("The group remained silent.")));

                default:
                    throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown bunker event.");
            }
        }
    }
}
