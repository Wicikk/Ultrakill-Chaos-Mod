using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace UltrakillChaosMod
{
    public class EventLogic
    {
        public Action<ChaosRuntime> OnStart;
        public Action<ChaosRuntime, float> OnTick;
        public Action<ChaosRuntime> OnEnd;
        public Func<bool> CustomCondition;

        public EventLogic(
            Action<ChaosRuntime> onStart,
            Action<ChaosRuntime, float> onTick = null,
            Action<ChaosRuntime> onEnd = null,
            Func<bool> customCondition = null)
        {
            OnStart = onStart;
            OnTick = onTick;
            OnEnd = onEnd;
            CustomCondition = customCondition;
        }
    }

    public static class EventLoader
    {
        public static List<ChallengeDef> LoadFromJson(Dictionary<string, EventLogic> logicMap)
        {
            string json = ReadEventsJsonText();
            List<ChallengeDef> result = new List<ChallengeDef>();
            if (string.IsNullOrEmpty(json)) return result;

            List<Dictionary<string, string>> rows = ParseJsonArrayOfObjects(json);
            for (int i = 0; i < rows.Count; i++)
            {
                Dictionary<string, string> row = rows[i];
                string id;
                if (!row.TryGetValue("id", out id) || string.IsNullOrEmpty(id)) continue;

                EventLogic logic;
                if (!logicMap.TryGetValue(id, out logic) || logic == null) continue;

                string displayName = row.ContainsKey("displayName") ? row["displayName"] : id.ToUpperInvariant();
                ChallengeTier tier = ParseTier(row.ContainsKey("tier") ? row["tier"] : "Medium");
                float duration = ParseFloat(row.ContainsKey("duration") ? row["duration"] : "0", 0f);
                bool reqCombat = ParseBool(row.ContainsKey("requiresActiveCombat") ? row["requiresActiveCombat"] : "false");
                string shortTag = (row.ContainsKey("shortTag") && row["shortTag"] != "null") ? row["shortTag"] : null;
                float weight = ParseFloat(row.ContainsKey("weightMultiplier") ? row["weightMultiplier"] : "1", 1f);

                result.Add(new ChallengeDef(
                    id, displayName, tier, duration,
                    logic.OnStart, logic.OnTick, logic.OnEnd,
                    reqCombat, shortTag, weight, logic.CustomCondition
                ));
            }
            return result;
        }

        private static string ReadEventsJsonText()
        {
            try
            {
                string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string extPath = Path.Combine(dllDir, "events.json");
                if (File.Exists(extPath))
                {
                    return File.ReadAllText(extPath, Encoding.UTF8);
                }
            }
            catch { }

            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("events.json"))
                {
                    if (s != null)
                    {
                        using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                        {
                            return sr.ReadToEnd();
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        private static ChallengeTier ParseTier(string raw)
        {
            try { return (ChallengeTier)Enum.Parse(typeof(ChallengeTier), raw, true); }
            catch { return ChallengeTier.Medium; }
        }

        private static float ParseFloat(string raw, float fallback)
        {
            float v;
            if (float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        private static bool ParseBool(string raw)
        {
            return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static List<Dictionary<string, string>> ParseJsonArrayOfObjects(string json)
        {
            List<Dictionary<string, string>> list = new List<Dictionary<string, string>>();
            int idx = 0;
            int len = json.Length;

            while (idx < len)
            {
                SkipWs(json, ref idx);
                if (idx >= len) break;
                if (json[idx] == '{')
                {
                    Dictionary<string, string> obj = ParseObject(json, ref idx);
                    if (obj != null) list.Add(obj);
                }
                else
                {
                    idx++;
                }
            }
            return list;
        }

        private static Dictionary<string, string> ParseObject(string json, ref int idx)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            idx++; // skip '{'
            int len = json.Length;
            while (idx < len)
            {
                SkipWs(json, ref idx);
                if (idx >= len) break;
                if (json[idx] == '}') { idx++; break; }
                if (json[idx] == ',') { idx++; continue; }

                string key = ReadString(json, ref idx);
                SkipWs(json, ref idx);
                if (idx < len && json[idx] == ':') idx++;
                SkipWs(json, ref idx);
                string val = ReadValue(json, ref idx);
                if (!string.IsNullOrEmpty(key)) dict[key] = val;
            }
            return dict;
        }

        private static string ReadString(string json, ref int idx)
        {
            if (idx >= json.Length || json[idx] != '"') return "";
            idx++;
            StringBuilder sb = new StringBuilder();
            while (idx < json.Length)
            {
                char c = json[idx++];
                if (c == '"') break;
                if (c == '\\' && idx < json.Length)
                {
                    char esc = json[idx++];
                    if (esc == 'n') sb.Append('\n');
                    else if (esc == 'r') sb.Append('\r');
                    else if (esc == 't') sb.Append('\t');
                    else if (esc == 'u' && idx + 4 <= json.Length)
                    {
                        int code;
                        if (int.TryParse(json.Substring(idx, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                        {
                            sb.Append((char)code);
                            idx += 4;
                        }
                        else sb.Append('u');
                    }
                    else sb.Append(esc);
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string ReadValue(string json, ref int idx)
        {
            if (idx >= json.Length) return "";
            if (json[idx] == '"') return ReadString(json, ref idx);
            StringBuilder sb = new StringBuilder();
            while (idx < json.Length)
            {
                char c = json[idx];
                if (c == ',' || c == '}' || c == ']' || char.IsWhiteSpace(c)) break;
                sb.Append(c);
                idx++;
            }
            return sb.ToString();
        }

        private static void SkipWs(string json, ref int idx)
        {
            while (idx < json.Length && (char.IsWhiteSpace(json[idx]) || json[idx] == '\uFEFF')) idx++;
        }
    }
}
