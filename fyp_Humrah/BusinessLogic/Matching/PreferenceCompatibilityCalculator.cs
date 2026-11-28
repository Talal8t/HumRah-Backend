using fyp_Humrah.Models;

namespace fyp_Humrah.BusinessLogic.Matching
{
    public static class PreferenceCompatibilityCalculator
    {
        // Do logon ki aik preference compare karna
        public static bool AreCompatible(
            JourneyPreference first,
            JourneyPreference second)
        {
            // Different preference types compare nahi karne
            if (first.PreferenceId != second.PreferenceId)
            {
                return false;
            }

            bool sameValue =
                first.BooleanValue == second.BooleanValue &&
                first.NumberValue == second.NumberValue;

            // Dono ki preference same hai
            if (sameValue)
            {
                return true;
            }

            // Different preference mein dono ki
            // compromise permission honi chahiye
            if (first.AllowCompromise &&
                second.AllowCompromise)
            {
                return true;
            }

            // Kisi aik ki bhi strict preference violate hui
            return false;
        }

        public static Dictionary<int, bool>?
    ResolveBooleanAgreement(
        List<List<JourneyPreference>> participants,
        Dictionary<int, Preference> catalog,
        Dictionary<int, bool> lockedValues)
        {
            // Purane confirmed agreements preserve karna
            Dictionary<int, bool> agreement =
                new Dictionary<int, bool>(
                    lockedValues
                );

            // Pehle tamam strict preferences apply karna
            foreach (var person in participants)
            {
                foreach (var preference in person)
                {
                    int id = preference.PreferenceId!.Value;

                    if (catalog[id].ValueType != "Boolean" ||
                        preference.AllowCompromise)
                    {
                        continue;
                    }

                    bool value =
                        preference.BooleanValue!.Value;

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

            // Agar sab flexible hain toh driver ki preference
            // ko pehli priority dena
            foreach (var person in participants)
            {
                foreach (var preference in person)
                {
                    int id = preference.PreferenceId!.Value;

                    if (catalog[id].ValueType != "Boolean")
                    {
                        continue;
                    }

                    if (!agreement.ContainsKey(id))
                    {
                        agreement[id] =
                            preference.BooleanValue!.Value;
                    }
                }
            }

            return agreement;
        }
        // Tamam passengers aur driver ki compatibility
        public static bool IsGroupCompatible(
            List<List<JourneyPreference>> participants,
            Dictionary<int, Preference> catalog,
            int smokingPreferenceId,
            int totalLuggageBags)
        {
            // Har participant ki preference validate karna
            foreach (var preferences in participants)
            {
                // Smoking preference explicit honi chahiye
                bool hasSmokingPreference = preferences.Any(p =>
                    p.PreferenceId == smokingPreferenceId &&
                    p.BooleanValue.HasValue &&
                    !p.NumberValue.HasValue
                );

                if (!hasSmokingPreference)
                {
                    return false;
                }

                // Duplicate preferences prevent karna
                HashSet<int> ids = new HashSet<int>();

                foreach (var preference in preferences)
                {
                    if (!preference.PreferenceId.HasValue)
                    {
                        return false;
                    }

                    int id = preference.PreferenceId.Value;

                    if (!ids.Add(id) ||
                        !catalog.TryGetValue(
                            id,
                            out var definition))
                    {
                        return false;
                    }

                    // Boolean preference validate karna
                    if (definition.ValueType == "Boolean")
                    {
                        if (!preference.BooleanValue.HasValue ||
                            preference.NumberValue.HasValue)
                        {
                            return false;
                        }
                    }
                    else if (definition.ValueType == "Number")
                    {
                        if (!preference.NumberValue.HasValue ||
                            preference.NumberValue.Value < 0 ||
                            preference.BooleanValue.HasValue)
                        {
                            return false;
                        }

                        // Maximum luggage preference ko
                        // upper limit ke taur par check karna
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
                            // Unknown strict numeric rule
                            // ko silently ignore nahi karna
                            return false;
                        }
                    }
                    else
                    {
                        return false;
                    }
                }
            }

            // Har participant ko har doosre participant
            // ke saath compare karna
            for (int i = 0; i < participants.Count; i++)
            {
                for (int j = i + 1;
                    j < participants.Count;
                    j++)
                {
                    if (!ComparePreferenceLists(
                        participants[i],
                        participants[j],
                        catalog))
                    {
                        return false;
                    }
                }
            }

            return true;
        }


        // Do participants ki Boolean preferences compare karna
        private static bool ComparePreferenceLists(
            List<JourneyPreference> first,
            List<JourneyPreference> second,
            Dictionary<int, Preference> catalog)
        {
            foreach (var item in first)
            {
                int id = item.PreferenceId!.Value;

                // Numeric limits alag check ho chuki hain
                if (catalog[id].ValueType != "Boolean")
                {
                    continue;
                }

                var other = second.FirstOrDefault(p =>
                    p.PreferenceId == id
                );

                // Missing preference strict consent nahi hai
                if (other == null)
                {
                    if (!item.AllowCompromise)
                    {
                        return false;
                    }

                    continue;
                }

                if (!AreCompatible(item, other))
                {
                    return false;
                }
            }

            // Second participant ki woh preferences
            // check karna jo first mein available nahi
            foreach (var item in second)
            {
                int id = item.PreferenceId!.Value;

                if (catalog[id].ValueType != "Boolean")
                {
                    continue;
                }

                bool exists = first.Any(p =>
                    p.PreferenceId == id
                );

                if (!exists && !item.AllowCompromise)
                {
                    return false;
                }
            }

            return true;
        }
    }
}