using fyp_Humrah.Models;

namespace fyp_Humrah.BusinessLogic.Matching
{
    public static class PreferenceCompatibilityCalculator
    {
        // ==========================================
        // 1. COMPARE TWO PREFERENCES
        // ==========================================

        public static bool AreCompatible(
            JourneyPreference first,
            JourneyPreference second)
        {
            // Same preference ID honi chahiye
            if (first.PreferenceId != second.PreferenceId)
            {
                return false;
            }

            // Dono ki values compare karo
            bool sameValue =
                first.BooleanValue == second.BooleanValue &&
                first.NumberValue == second.NumberValue;

            if (sameValue)
            {
                return true;
            }

            // Agar aik participant flexible hai
            // to woh doosre ki preference accept kar sakta hai
            return first.AllowCompromise ||
                   second.AllowCompromise;
        }


        // ==========================================
        // 2. VALIDATE GROUP PREFERENCES
        // ==========================================

        public static bool IsGroupCompatible(
            List<List<JourneyPreference>> participants,
            Dictionary<int, Preference> catalog,
            int totalLuggageBags)
        {
            // smokingPreferenceId temporary parameter hai
            // Existing service calls ko break nahi karna

            if (participants.Count == 0 ||
                totalLuggageBags < 0)
            {
                return false;
            }

            foreach (var preferences in participants)
            {
                // Duplicate preferences prevent karna
                HashSet<int> ids = new HashSet<int>();

                foreach (var preference in preferences)
                {
                    if (!preference.PreferenceId.HasValue)
                    {
                        return false;
                    }

                    int id = preference.PreferenceId.Value;

                    // Preference valid aur unique honi chahiye
                    if (!ids.Add(id) ||
                        !catalog.TryGetValue(
                            id,
                            out var definition))
                    {
                        return false;
                    }

                    // Boolean preference validate karo
                    if (definition.ValueType == "Boolean")
                    {
                        if (!preference.BooleanValue.HasValue ||
                            preference.NumberValue.HasValue)
                        {
                            return false;
                        }
                    }

                    // Existing numeric preferences support karo
                    else if (definition.ValueType == "Number")
                    {
                        if (!preference.NumberValue.HasValue ||
                            preference.NumberValue.Value < 0 ||
                            preference.BooleanValue.HasValue)
                        {
                            return false;
                        }

                        // Purane luggage limits preserve karo
                        if (definition.PreferenceCode ==
                            "RIDER_MAX_LUGGAGE")
                        {
                            if (totalLuggageBags >
                                preference.NumberValue.Value &&
                                !preference.AllowCompromise)
                            {
                                return false;
                            }
                        }
                        else if (!preference.AllowCompromise)
                        {
                            return false;
                        }
                    }

                    else
                    {
                        return false;
                    }
                }
            }

            // Tamam participants ka common agreement nikalo
            var agreement = ResolveBooleanAgreement(
                participants,
                catalog,
                new Dictionary<int, bool>()
            );

            // Null ka matlab preferences mein conflict hai
            return agreement != null;
        }


        // ==========================================
        // 3. RESOLVE COMMON BOOLEAN AGREEMENT
        // ==========================================

        public static Dictionary<int, bool>?
            ResolveBooleanAgreement(
                List<List<JourneyPreference>> participants,
                Dictionary<int, Preference> catalog,
                Dictionary<int, bool> lockedValues)
        {
            if (participants.Count == 0)
            {
                return null;
            }

            // Existing confirmed agreements preserve karo
            Dictionary<int, bool> agreement =
                new Dictionary<int, bool>(lockedValues);

            // AC actual vehicle capability hai
            var acDefinition = catalog.Values
                .FirstOrDefault(p =>
                    p.PreferenceCode == "DRIVER_AC_AVAILABLE"
                );

            int? acId = acDefinition?.PreferenceId;

            if (acId.HasValue)
            {
                // Participants list mein driver pehle hoga
                var driverAc = participants[0]
                    .FirstOrDefault(p =>
                        p.PreferenceId == acId.Value
                    );

                if (driverAc != null)
                {
                    if (!driverAc.BooleanValue.HasValue)
                    {
                        return null;
                    }

                    bool available =
                        driverAc.BooleanValue.Value;

                    // Confirmed AC agreement change nahi karna
                    if (agreement.TryGetValue(
                            acId.Value,
                            out bool existingAc) &&
                        existingAc != available)
                    {
                        return null;
                    }

                    agreement[acId.Value] = available;
                }
            }

            // ======================================
            // PEHLE STRICT PREFERENCES APPLY KARO
            // ======================================

            foreach (var person in participants)
            {
                foreach (var preference in person)
                {
                    if (!preference.PreferenceId.HasValue)
                    {
                        return null;
                    }

                    int id = preference.PreferenceId.Value;

                    if (!catalog.TryGetValue(
                            id,
                            out var definition))
                    {
                        return null;
                    }

                    if (definition.ValueType != "Boolean")
                    {
                        continue;
                    }

                    if (!preference.BooleanValue.HasValue ||
                        preference.NumberValue.HasValue)
                    {
                        return null;
                    }

                    // Flexible preference baad mein handle hogi
                    if (preference.AllowCompromise)
                    {
                        continue;
                    }

                    // Unconfirmed AC capability promise nahi karni
                    if (acId == id &&
                        !agreement.ContainsKey(id))
                    {
                        return null;
                    }

                    bool value =
                        preference.BooleanValue.Value;

                    // Strict preference existing agreement
                    // se conflict nahi karni chahiye
                    if (agreement.TryGetValue(
                            id,
                            out bool existingValue) &&
                        existingValue != value)
                    {
                        return null;
                    }

                    agreement[id] = value;
                }
            }

            // ======================================
            // AB FLEXIBLE PREFERENCES APPLY KARO
            // ======================================

            foreach (var person in participants)
            {
                foreach (var preference in person)
                {
                    int id = preference.PreferenceId!.Value;

                    if (catalog[id].ValueType != "Boolean")
                    {
                        continue;
                    }

                    // AC unknown ho to availability assume na karo
                    if (acId == id &&
                        !agreement.ContainsKey(id))
                    {
                        continue;
                    }

                    // Existing strict ya locked value change nahi karna
                    if (agreement.ContainsKey(id))
                    {
                        continue;
                    }

                    // Driver first hai, isliye uski flexible
                    // preference ko initial priority milegi
                    agreement[id] =
                        preference.BooleanValue!.Value;
                }
            }

            // Empty dictionary bhi valid agreement ho sakti hai
            return agreement;
        }
    }
}