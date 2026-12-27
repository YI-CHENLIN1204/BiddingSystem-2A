namespace 崴正.Services
{
    public static class TwoAScopePolicy
    {
        // 目前暫定的「細項數量偵錯」範圍。
        // 廠商確認前先聚焦在結構體工程中的鋼筋、混凝土。
        private static readonly HashSet<string>
            QuantityEstimableMajorCategories =
                new(
                    new[]
                    {
                        "結構體工程"
                    },
                    StringComparer.OrdinalIgnoreCase
                );


        private static readonly HashSet<string>
            QuantityDetectionCategories =
                new(
                    new[]
                    {
                        "鋼筋",
                        "混凝土"
                    },
                    StringComparer.OrdinalIgnoreCase
                );


        // 目前暫定的「大項估算 / 價格異常」單位。
        private static readonly HashSet<string>
            QuantityHistoryMaterialNames =
                new(
                    new[]
                    {
                        "鋼筋",
                        "混凝土"
                    },
                    StringComparer.OrdinalIgnoreCase
                );


        private static readonly HashSet<string>
            PriceEstimationMajorCategories =
                new(
                    new[]
                    {
                        "結構體工程"
                    },
                    StringComparer.OrdinalIgnoreCase
                );


        private static readonly HashSet<string>
            KnownMajorCategories =
                new(
                    new[]
                    {
                        "假設工程",
                        "安全觀測工程",
                        "輕隔間工程",
                        "配合使照工程",
                        "拆除工程",
                        "土方及基礎工程",
                        "鋼骨鋼構工程",
                        "結構體工程",
                        "防水工程",
                        "內外牆裝修工程",
                        "地坪裝修工程",
                        "天花板裝修工程",
                        "外部裝修工程",
                        "門窗工程",
                        "景觀工程",
                        "水電工程",
                        "泥作工程",
                        "空調工程",
                        "金屬工程",
                        "屋頂工程",
                        "弱電工程",
                        "消防工程",
                        "基礎工程",
                        "給排水工程",
                        "裝修工程",
                        "電氣工程",
                        "雜項工程"
                    },
                    StringComparer.OrdinalIgnoreCase
                );


        // Explicit source-heading aliases observed in real final tender spreadsheets.
        // Keep unknown headings unresolved rather than guessing an estimable scope.
        private static readonly Dictionary<string, string> MajorCategoryAliases =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["土方工程"] = "土方及基礎工程",
                ["基礎工程(擋土柱及安全支撐工程)"] = "土方及基礎工程",
                ["平頂裝修工程"] = "天花板裝修工程",
                ["牆面裝修工程"] = "內外牆裝修工程"
            };

        private static string? NormalizeMajorCategory(string? category)
        {
            if (string.IsNullOrWhiteSpace(category))
                return null;

            var normalized = category.Trim();
            if (KnownMajorCategories.Contains(normalized))
                return normalized;

            return MajorCategoryAliases.TryGetValue(normalized, out var canonical)
                ? canonical
                : null;
        }

        // Explicit non-material charge: an accidentally matched rebar material
        // must never turn this transportation subsidy into a quantity baseline.
        public static bool IsExplicitSupplyAndInstall(string? itemName, string? spec) =>
            HasSupplyAndInstallWording(itemName) || HasSupplyAndInstallWording(spec);

        // Match bundled services explicitly. Bare terms such as 泵送 or 加工
        // do not imply that the listed quantity includes both services.
        private static readonly System.Text.RegularExpressions.Regex BundledServices = new(
            @"供料[及與](?:施工|安裝)|連工帶料|工料合計|材料[及與](?:加工(?:及|與)?綁紮|綁紮)|含(?:泵送|泵浦輸送)[及與](?:澆置|澆灌)|(?:預拌)?混凝土\s*[及與]\s*壓送搗築|鋼筋\s*[及與]\s*綁紮");
        private static readonly System.Text.RegularExpressions.Regex NegatedBundlePrefix = new(
            @"(?:不含|未含|不包含|不包括|不計|不|非|另列|另計)[\s：:]*$");
        private static readonly System.Text.RegularExpressions.Regex SeparateBundleSuffix = new(
            @"^[\s（(：:、]*(?:分開|分別|分項|各自|另行|另)(?:計價|列計|列項|列計價)");

        private static bool HasSupplyAndInstallWording(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            foreach (System.Text.RegularExpressions.Match match in BundledServices.Matches(text))
            {
                // An exception applies only to its own wording, not another affirmative bundle.
                if (!NegatedBundlePrefix.IsMatch(text[..match.Index]) &&
                    !SeparateBundleSuffix.IsMatch(text[(match.Index + match.Length)..]))
                    return true;
            }
            return false;
        }

        public static bool ExcludesMaterialQuantity(string? itemName, string? spec) =>
            IsExplicitNonMaterialCharge(itemName) || IsExplicitSupplyAndInstall(itemName, spec);

        public static bool IsExplicitNonMaterialCharge(string? itemName)
        {
            return !string.IsNullOrWhiteSpace(itemName) &&
                (itemName.Contains("鋼筋不足噸數運費補貼", StringComparison.OrdinalIgnoreCase) ||
                 (itemName.Contains("鋼筋組立用", StringComparison.OrdinalIgnoreCase) &&
                  (itemName.Contains("室內架", StringComparison.OrdinalIgnoreCase) ||
                   itemName.Contains("中欄杆", StringComparison.OrdinalIgnoreCase) ||
                   itemName.Contains("安全母索", StringComparison.OrdinalIgnoreCase) ||
                   itemName.Contains("鐵爬梯", StringComparison.OrdinalIgnoreCase))));
        }

        public static IReadOnlyCollection<string>
            GetKnownMajorCategories()
        {
            return KnownMajorCategories
                .OrderBy(x => x)
                .ToArray();
        }


        public static IReadOnlyCollection<string>
            GetEstimableMajorCategories()
        {
            return GetQuantityEstimableMajorCategories();
        }


        public static IReadOnlyCollection<string>
            GetQuantityEstimableMajorCategories()
        {
            return QuantityEstimableMajorCategories
                .OrderBy(x => x)
                .ToArray();
        }


        public static IReadOnlyCollection<string>
            GetQuantityDetectionCategories()
        {
            return QuantityDetectionCategories
                .OrderBy(x => x)
                .ToArray();
        }


        public static IReadOnlyCollection<string>
            GetPriceEstimationMajorCategories()
        {
            return PriceEstimationMajorCategories
                .OrderBy(x => x)
                .ToArray();
        }


        public static bool
            IsKnownMajorCategory(
                string? majorCategory)
        {
            if (string.IsNullOrWhiteSpace(
                    majorCategory))
            {
                return false;
            }

            return KnownMajorCategories
                .Contains(
                    majorCategory.Trim()
                );
        }


        public static bool
            IsEstimableMajorCategory(
                string? majorCategory)
        {
            return IsQuantityEstimableMajorCategory(
                majorCategory
            );
        }


        public static bool
            IsQuantityEstimableMajorCategory(
                string? majorCategory)
        {
            if (string.IsNullOrWhiteSpace(
                    majorCategory))
            {
                return false;
            }

            return QuantityEstimableMajorCategories
                .Contains(
                    majorCategory.Trim()
                );
        }


        public static bool
            IsQuantityDetectionCategory(
                string? detectionCategory)
        {
            if (string.IsNullOrWhiteSpace(
                    detectionCategory))
            {
                return false;
            }

            return QuantityDetectionCategories
                .Contains(
                    detectionCategory.Trim()
                );
        }


        public static bool
            IsQuantityHistoryMaterial(
                string? materialName)
        {
            if (string.IsNullOrWhiteSpace(
                    materialName))
            {
                return false;
            }

            return QuantityHistoryMaterialNames
                .Contains(
                    materialName.Trim()
                );
        }


        public static bool
            IsPriceEstimationMajorCategory(
                string? majorCategory)
        {
            if (string.IsNullOrWhiteSpace(
                    majorCategory))
            {
                return false;
            }

            return PriceEstimationMajorCategories
                .Contains(
                    majorCategory.Trim()
                );
        }


        public static string?
            ResolveEffectiveMajorCategory(
                string? overrideCategory,
                params string?[] sourceCategories)
        {
            if (!string.IsNullOrWhiteSpace(
                    overrideCategory))
            {
                var resolvedOverride = NormalizeMajorCategory(overrideCategory);
                if (resolvedOverride != null)
                    return resolvedOverride;
            }

            return ResolveMajorCategory(
                sourceCategories
            );
        }


        public static string?
            ResolveMajorCategory(
                params string?[] categories)
        {
            foreach (var category
                in categories)
            {
                if (string.IsNullOrWhiteSpace(
                        category))
                {
                    continue;
                }

                var normalized = NormalizeMajorCategory(category);
                if (normalized != null)
                    return normalized;
            }

            return null;
        }
    }
}
