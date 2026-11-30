#if UNITY_EDITOR && !UNITY_LUNA
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MechanicPuzzle.Shared
{
    /// <summary>
    /// 编辑器与中台之间的完整关卡文档。
    ///
    /// MechanicLevelConfig 是运行时桥接器使用的已知字段模型；这个包装器额外保留
    /// 原始 JObject，因此导入、编辑、导出时不会丢掉 rounds、isCheckDie 或协议后续
    /// 增加的未知字段。未知字段永远不会被解释成新的玩法行为。
    /// </summary>
    public sealed class MechanicLevelDocument
    {
        private static readonly string[] KnownProperties =
        {
            "version", "target", "board", "stepCount", "curtains", "blockQueue", "blockGroupScatters"
        };

        private JObject sourceRoot;
        private bool hasSourceJson;

        public MechanicLevelConfig Config { get; private set; }

        public bool HasSourceJson => hasSourceJson;
        public bool HasVersion => sourceRoot != null && sourceRoot.Property("version") != null;
        public bool HasRounds => sourceRoot != null && sourceRoot["rounds"] is JArray;

        private MechanicLevelDocument(MechanicLevelConfig config, JObject root, bool source)
        {
            Config = config ?? new MechanicLevelConfig();
            sourceRoot = root;
            hasSourceJson = source;
        }

        public static MechanicLevelDocument CreateEmpty()
        {
            return new MechanicLevelDocument(new MechanicLevelConfig(), null, false);
        }

        public static MechanicLevelDocument FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return CreateEmpty();
            }

            JObject root = JObject.Parse(json);
            MechanicLevelConfig config = MechanicJsonCodec.FromJson(json);
            return new MechanicLevelDocument(config, root, true);
        }

        /// <summary>
        /// 用于 Inspector 的一次性替换，保留完整源文档而不是只序列化 Config。
        /// </summary>
        public void ReplaceConfig(MechanicLevelConfig config)
        {
            Config = config ?? new MechanicLevelConfig();
        }

        public string ToJson()
        {
            JObject root = sourceRoot != null
                ? (JObject)sourceRoot.DeepClone()
                : JObject.FromObject(Config ?? new MechanicLevelConfig());

            JObject known = JObject.FromObject(Config ?? new MechanicLevelConfig());
            foreach (string propertyName in KnownProperties)
            {
                // 对已有文档只替换原本存在的已知字段。这样 version 缺失的输入仍然
                // 缺失，版本 1/5/999 的值也会原样保留并可被编辑。
                if (!hasSourceJson || root.Property(propertyName) != null ||
                    (propertyName == "blockGroupScatters" && Config?.blockGroupScatters?.Count > 0))
                {
                    root[propertyName] = known[propertyName] != null
                        ? known[propertyName].DeepClone()
                        : JValue.CreateNull();
                }
            }

            return root.ToString(Formatting.Indented);
        }

        public bool TryGetUniformIsCheckDie(out bool value)
        {
            bool found = false;
            value = true;
            JArray rounds = sourceRoot?["rounds"] as JArray;
            if (rounds == null)
            {
                return false;
            }

            foreach (JToken round in rounds)
            {
                JArray groups = round?["groups"] as JArray;
                if (groups == null)
                {
                    continue;
                }

                foreach (JToken group in groups)
                {
                    JToken token = group?["isCheckDie"];
                    if (token == null || token.Type == JTokenType.Null)
                    {
                        continue;
                    }

                    bool current = token.Type == JTokenType.Boolean
                        ? token.Value<bool>()
                        : string.Equals(token.Value<string>(), "true", StringComparison.OrdinalIgnoreCase);
                    if (!found)
                    {
                        value = current;
                        found = true;
                    }
                    else if (value != current)
                    {
                        return false;
                    }
                }
            }

            return found;
        }

        public int CountIsCheckDieFields()
        {
            int count = 0;
            JArray rounds = sourceRoot?["rounds"] as JArray;
            if (rounds == null)
            {
                return 0;
            }

            foreach (JToken round in rounds)
            {
                JArray groups = round?["groups"] as JArray;
                if (groups == null)
                {
                    continue;
                }

                foreach (JToken group in groups)
                {
                    if (group?["isCheckDie"] != null)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// 仅修改原 JSON 中已有的 isCheckDie 字段，不创建 rounds，也不改变运行时语义。
        /// </summary>
        public bool TrySetIsCheckDie(bool value)
        {
            bool changed = false;
            if (sourceRoot == null)
            {
                return false;
            }

            JArray rounds = sourceRoot["rounds"] as JArray;
            if (rounds == null)
            {
                return false;
            }

            foreach (JToken round in rounds)
            {
                JArray groups = round?["groups"] as JArray;
                if (groups == null)
                {
                    continue;
                }

                foreach (JToken group in groups)
                {
                    if (group?["isCheckDie"] == null)
                    {
                        continue;
                    }

                    group["isCheckDie"] = value;
                    changed = true;
                }
            }

            return changed;
        }

        public IReadOnlyCollection<string> GetRootPropertyNames()
        {
            var names = new List<string>();
            if (sourceRoot != null)
            {
                foreach (JProperty property in sourceRoot.Properties())
                {
                    names.Add(property.Name);
                }
            }

            return names;
        }
    }
}
#endif
