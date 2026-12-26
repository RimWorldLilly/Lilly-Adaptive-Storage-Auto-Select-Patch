using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using Verse;

namespace Lilly.AdaptiveStorageAutoSelect
{
    [StaticConstructorOnStartup]
    public class Startup
    {
        static Startup()
        {
            Log.Message("[Adaptive Storage Auto Select] RimWorld startup scanner invoked the patch entry point.");
            PatchBootstrap.Initialize();
        }
    }

    internal static class PatchBootstrap
    {
        private const string HarmonyId = "RimWorldLilly.AdaptiveStorageAutoSelect";
        private const string DialogType = "AdaptiveStorageGlobalSettings.Dialog_BuildingSettings";
        private const string FilterDrawerType = "AdaptiveStorageGlobalSettings.ASGS_ThingFilterUIDrawer";
        private const string SettingsType = "AdaptiveStorageGlobalSettings.ASGSSettings";
        private const string OverrideServiceType = "AdaptiveStorageGlobalSettings.OverrideService";
        private const string LifecycleType = "AdaptiveStorageGlobalSettings.FrameworkLifecycle";

        private static bool installed;
        private static bool watchingAssemblyLoads;
        private static bool waitingForTargetLogged;

        internal static void Initialize()
        {
            if (TryInstall())
            {
                return;
            }

            if (!watchingAssemblyLoads)
            {
                watchingAssemblyLoads = true;
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            if (args.LoadedAssembly != null
                && args.LoadedAssembly.GetName().Name.IndexOf("AdaptiveStorageGlobalSettings", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Log.Message("[Adaptive Storage Auto Select] Detected target assembly load: "
                    + args.LoadedAssembly.FullName);
            }

            if (TryInstall())
            {
                AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
                watchingAssemblyLoads = false;
            }
        }

        private static bool TryInstall()
        {
            if (installed)
            {
                return true;
            }

            Type dialogType = FindTargetType(DialogType);
            Type filterDrawerType = FindTargetType(FilterDrawerType);
            Type settingsType = FindTargetType(SettingsType);

            if (dialogType == null || filterDrawerType == null || settingsType == null)
            {
                if (!waitingForTargetLogged)
                {
                    waitingForTargetLogged = true;
                    Log.Warning("[Adaptive Storage Auto Select] Waiting for Adaptive Storage - Global Settings types. "
                        + "Dialog=" + (dialogType != null)
                        + ", FilterDrawer=" + (filterDrawerType != null)
                        + ", Settings=" + (settingsType != null)
                        + ". Check that the original mod is enabled and loaded.");
                }
                return false;
            }

            waitingForTargetLogged = false;

            try
            {
                Harmony harmony = new Harmony(HarmonyId);

                Patch(harmony, dialogType, DialogType, "DoWindowContents",
                    prefix: nameof(PatchMethods.EnterBuildingSettings),
                    finalizer: nameof(PatchMethods.LeaveBuildingSettings));

                Patch(harmony, dialogType, DialogType, "LateWindowOnGUI",
                    prefix: nameof(PatchMethods.EnterBuildingSettings),
                    finalizer: nameof(PatchMethods.LeaveBuildingSettings));

                Patch(harmony, filterDrawerType, FilterDrawerType, "Draw",
                    prefix: nameof(PatchMethods.DrawFilterHeader));

                Patch(harmony, dialogType, DialogType, "ApplyChanges",
                    postfix: nameof(PatchMethods.AfterApplyBuildingSettings));

                Patch(harmony, settingsType, SettingsType, "ExposeData",
                    postfix: nameof(PatchMethods.ExposeAutoSelectSettings));

                Patch(harmony, FindTargetType(OverrideServiceType), OverrideServiceType, "InitializeAndApplySettings",
                    postfix: nameof(PatchMethods.QueueAutoSelectSync));

                Patch(harmony, FindTargetType(OverrideServiceType), OverrideServiceType, "ApplyAllSavedSettingsCore",
                    postfix: nameof(PatchMethods.QueueAutoSelectSync));

                Patch(harmony, FindTargetType(LifecycleType), LifecycleType, "CompleteDefinitionReload",
                    postfix: nameof(PatchMethods.QueueAutoSelectSync));

                Patch(harmony, FindTargetType(LifecycleType), LifecycleType, "ReloadDefinitions",
                    postfix: nameof(PatchMethods.QueueAutoSelectSync));

                installed = true;
                Log.Message("[Adaptive Storage Auto Select] Startup completed; Harmony patches were registered.");
            }
            catch (Exception exception)
            {
                Log.Error("[Adaptive Storage Auto Select] Failed to install Harmony patches: " + exception);
                return false;
            }

            return installed;
        }

        private static Type FindTargetType(string fullTypeName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (Assembly assembly in assemblies)
            {
                Type exact = assembly.GetType(fullTypeName, false);
                if (exact != null)
                {
                    return exact;
                }
            }

            string shortName = fullTypeName.Substring(fullTypeName.LastIndexOf('.') + 1);
            foreach (Assembly assembly in assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    types = exception.Types;
                }
                catch
                {
                    continue;
                }

                Type match = types.FirstOrDefault(type => type != null && type.Name == shortName);
                if (match != null)
                {
                    Log.Warning("[Adaptive Storage Auto Select] Resolved " + shortName
                        + " using its runtime type name: " + match.FullName + ".");
                    return match;
                }
            }

            return null;
        }

        private static void Patch(
            Harmony harmony,
            Type targetType,
            string typeName,
            string methodName,
            string prefix = null,
            string postfix = null,
            string finalizer = null)
        {
            MethodInfo original = targetType == null ? null : AccessTools.Method(targetType, methodName);
            if (original == null)
            {
                Log.Warning("[Adaptive Storage Auto Select] Could not find " + typeName + "." + methodName
                    + "; this part of the patch will be unavailable.");
                return;
            }

            MethodInfo prefixMethod = prefix == null ? null : AccessTools.Method(typeof(PatchMethods), prefix);
            MethodInfo postfixMethod = postfix == null ? null : AccessTools.Method(typeof(PatchMethods), postfix);
            MethodInfo finalizerMethod = finalizer == null ? null : AccessTools.Method(typeof(PatchMethods), finalizer);

            harmony.Patch(
                original,
                prefix: prefixMethod == null ? null : new HarmonyMethod(prefixMethod),
                postfix: postfixMethod == null ? null : new HarmonyMethod(postfixMethod),
                finalizer: finalizerMethod == null ? null : new HarmonyMethod(finalizerMethod));

            Log.Message("[Adaptive Storage Auto Select] Patched " + typeName + "." + methodName + ".");
        }
    }

    internal static class PatchMethods
    {
        private const string ModTypeName = "AdaptiveStorageGlobalSettings.ASGSMod";
        private const string FilterCodecTypeName = "AdaptiveStorageGlobalSettings.FilterCodec";
        private const string SerializableFilterTypeName = "AdaptiveStorageGlobalSettings.SerializableFilter";

        private const string EnabledStorageDefsKey = "Lilly_AutoSelectAll_EnabledStorageDefs";
        private const string KnownItemDefsKey = "Lilly_AutoSelectAll_KnownItemDefs";
        private const char SnapshotRecordSeparator = '\t';
        private const char SnapshotItemSeparator = ';';
        private const string EncodedSnapshotPrefix = "b64:";
        private const float HeaderHeight = 28f;
        private const float CheckboxHeight = 24f;

        [ThreadStatic]
        private static ThingDef currentStorageDef;

        private static List<string> enabledStorageDefs = new List<string>();
        private static List<string> knownItemDefSnapshots = new List<string>();

        private static readonly ConditionalWeakTable<object, FilterEditState> EditStates =
            new ConditionalWeakTable<object, FilterEditState>();

        private static readonly HashSet<string> loggedWarnings = new HashSet<string>(StringComparer.Ordinal);
        private static MethodInfo checkboxLabeledMethod;
        private static ConstructorInfo rectConstructor;
        private static MemberInfo rectX;
        private static MemberInfo rectY;
        private static MemberInfo rectWidth;
        private static MemberInfo rectHeight;
        private static bool warnedAboutCheckboxReflection;

        private sealed class FilterEditState
        {
            public string StorageDefName;
            public bool Initialized;
            public bool? EnabledOverride;
            public bool NeedsSnapshotCommit;
            public bool ResetSnapshotOnCommit;
        }

        public static void EnterBuildingSettings(object __instance, out ThingDef __state)
        {
            __state = currentStorageDef;
            currentStorageDef = GetStorageDef(__instance);
            if (currentStorageDef == null)
            {
                LogOnce("missing-storage-context",
                    "[Adaptive Storage Auto Select] Building settings dialog was entered, but no ThingDef field/property was found on "
                    + (__instance == null ? "<null>" : __instance.GetType().FullName) + ".");
            }
            else
            {
                LogOnce("storage-context-found",
                    "[Adaptive Storage Auto Select] Building settings context resolved to " + currentStorageDef.defName + ".");
            }
        }

        public static Exception LeaveBuildingSettings(Exception __exception, ThingDef __state)
        {
            currentStorageDef = __state;
            return __exception;
        }

        public static void DrawFilterHeader(object[] __args)
        {
            if (currentStorageDef == null)
            {
                LogOnce("drawer-without-storage",
                    "[Adaptive Storage Auto Select] Filter drawer was called without an active building settings context; "
                    + "the dialog context hook may not match this ASGS version.");
                return;
            }

            if (__args == null || __args.Length < 2 || __args[1] == null)
            {
                LogOnce("drawer-argument-shape",
                    "[Adaptive Storage Auto Select] Filter drawer arguments did not match the expected (Rect, filter session) shape.");
                return;
            }

            try
            {
                LogOnce("drawer-called",
                    "[Adaptive Storage Auto Select] Filter drawer hook ran. Argument types: "
                    + string.Join(", ", __args.Select(argument => argument == null ? "<null>" : argument.GetType().FullName)) + ".");
                ThingFilter filter = GetWorkingFilter(__args[1]);
                if (filter == null)
                {
                    LogOnce("missing-working-filter",
                        "[Adaptive Storage Auto Select] Filter drawer hook ran, but its second argument did not expose a ThingFilter. Argument type: "
                        + __args[1].GetType().FullName + ".");
                    return;
                }

                string storageDefName = currentStorageDef.defName;
                FilterEditState state = EditStates.GetValue(__args[1], _ => new FilterEditState());
                state.StorageDefName = storageDefName;

                bool checkboxValue = state.EnabledOverride ?? IsAutoSelectEnabled(storageDefName);
                bool toggled;

                if (!TryDrawCheckboxAndMoveFilter(__args, ref checkboxValue, out toggled))
                {
                    LogOnce("checkbox-draw-failed",
                        "[Adaptive Storage Auto Select] Could not draw the checkbox for " + storageDefName
                        + ". Rect type: " + __args[0].GetType().FullName + ".");
                    return;
                }

                if (toggled)
                {
                    state.EnabledOverride = checkboxValue;
                    if (checkboxValue)
                    {
                        // Match the vanilla "Allow all" action once, when the user enables this option.
                        filter.SetAllowAll(null, false);
                        state.ResetSnapshotOnCommit = true;
                        state.NeedsSnapshotCommit = true;
                    }
                }

                bool enabled = state.EnabledOverride ?? IsAutoSelectEnabled(storageDefName);
                if (enabled && !state.Initialized && !state.ResetSnapshotOnCommit)
                {
                    HashSet<string> currentNames;
                    List<ThingDef> currentDefs = GetCurrentStorableDefs(out currentNames);
                    state.NeedsSnapshotCommit |= ReconcileFilter(currentStorageDef, filter, currentDefs, currentNames);
                }

                state.Initialized = true;
            }
            catch (Exception exception)
            {
                LogOnce("filter-header", "[Adaptive Storage Auto Select] Could not draw the per-storage filter option: " + exception);
            }
        }

        public static void AfterApplyBuildingSettings(object __instance)
        {
            ThingDef storageDef = GetStorageDef(__instance);
            if (storageDef == null || string.IsNullOrEmpty(storageDef.defName))
            {
                return;
            }

            string storageDefName = storageDef.defName;
            object filterSession = GetFilterSession(__instance);
            FilterEditState state = null;
            if (filterSession != null)
            {
                EditStates.TryGetValue(filterSession, out state);
            }

            bool previouslyEnabled = IsAutoSelectEnabled(storageDefName);
            bool enabled = state != null && state.EnabledOverride.HasValue
                ? state.EnabledOverride.Value
                : previouslyEnabled;

            if (state != null && state.EnabledOverride.HasValue)
            {
                SetAutoSelectEnabled(storageDefName, enabled);
            }

            if (!enabled)
            {
                if (previouslyEnabled || (state != null && state.EnabledOverride.HasValue))
                {
                    SaveAsgsSettings();
                }
                return;
            }

            // The edit session is the authoritative copy just committed by ASGS.
            ThingFilter filter = filterSession == null ? null : GetWorkingFilter(filterSession);
            if (filter == null)
            {
                filter = GetFixedStorageFilter(storageDef);
            }

            if (filter == null)
            {
                LogOnce("missing-filter-" + storageDefName,
                    "[Adaptive Storage Auto Select] Could not access the fixed storage filter for " + storageDefName + ".");
                SaveAsgsSettings();
                return;
            }

            HashSet<string> currentNames;
            List<ThingDef> currentDefs = GetCurrentStorableDefs(out currentNames);
            bool needsSnapshotCommit = state == null || !state.Initialized;

            if (needsSnapshotCommit)
            {
                needsSnapshotCommit = ReconcileFilter(storageDef, filter, currentDefs, currentNames);
            }

            if (state != null)
            {
                needsSnapshotCommit |= state.NeedsSnapshotCommit || state.ResetSnapshotOnCommit;
            }

            if (needsSnapshotCommit)
            {
                if (PersistFilterOverride(storageDef, filter))
                {
                    SetKnownItemDefs(storageDefName, currentNames);
                }
                SaveAsgsSettings();
            }
            else if (state != null && state.EnabledOverride.HasValue)
            {
                SaveAsgsSettings();
            }
        }

        public static void ExposeAutoSelectSettings()
        {
            EnsureLists();
            Scribe_Collections.Look(ref enabledStorageDefs, EnabledStorageDefsKey, LookMode.Value);
            Scribe_Collections.Look(ref knownItemDefSnapshots, KnownItemDefsKey, LookMode.Value);
            EnsureLists();
        }

        public static void QueueAutoSelectSync()
        {
            LongEventHandler.ExecuteWhenFinished(SyncAllEnabledStorageFilters);
        }

        private static bool TryDrawCheckboxAndMoveFilter(object[] args, ref bool value, out bool toggled)
        {
            toggled = false;
            object originalRect = args[0];
            if (originalRect == null)
            {
                return false;
            }

            Type rectType = originalRect.GetType();
            EnsureRectReflection(rectType);
            if (rectConstructor == null || checkboxLabeledMethod == null
                || rectX == null || rectY == null || rectWidth == null || rectHeight == null)
            {
                return false;
            }

            float x = ReadRectValue(rectX, originalRect);
            float y = ReadRectValue(rectY, originalRect);
            float width = ReadRectValue(rectWidth, originalRect);
            float height = ReadRectValue(rectHeight, originalRect);
            if (width <= 0f || height < HeaderHeight)
            {
                LogOnce("rect-too-small",
                    "[Adaptive Storage Auto Select] Filter drawer Rect is too small for the checkbox. "
                    + "Width=" + width + ", Height=" + height + ".");
                return false;
            }

            object checkboxRect = rectConstructor.Invoke(new object[] { x, y + 1f, width, CheckboxHeight });
            object[] checkboxArgs =
            {
                checkboxRect,
                "ASGS_AutoSelectAll".Translate().ToString(),
                value,
                false,
                null,
                null,
                false,
                false
            };

            checkboxLabeledMethod.Invoke(null, checkboxArgs);
            bool newValue = (bool)checkboxArgs[2];
            toggled = newValue != value;
            value = newValue;

            args[0] = rectConstructor.Invoke(new object[]
            {
                x,
                y + HeaderHeight,
                width,
                Math.Max(0f, height - HeaderHeight)
            });

            return true;
        }

        private static void EnsureRectReflection(Type rectType)
        {
            if (rectConstructor != null && checkboxLabeledMethod != null)
            {
                return;
            }

            try
            {
                rectConstructor = rectType.GetConstructor(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(float), typeof(float), typeof(float), typeof(float) },
                    null);

                // UnityEngine.Rect exposes these values as properties in some runtime builds
                // and as fields in reference/stub assemblies. Support both representations.
                rectX = FindRectMember(rectType, "x");
                rectY = FindRectMember(rectType, "y");
                rectWidth = FindRectMember(rectType, "width");
                rectHeight = FindRectMember(rectType, "height");

                checkboxLabeledMethod = typeof(Widgets)
                    .GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(method =>
                    {
                        if (method.Name != "CheckboxLabeled")
                        {
                            return false;
                        }

                        ParameterInfo[] parameters = method.GetParameters();
                        return parameters.Length == 8
                            && parameters[0].ParameterType == rectType
                            && parameters[1].ParameterType == typeof(string)
                            && parameters[2].ParameterType == typeof(bool).MakeByRefType();
                    });
            }
            catch (Exception exception)
            {
                LogOnce("checkbox-reflection", "[Adaptive Storage Auto Select] UI reflection setup failed: " + exception);
            }

            if ((rectConstructor == null || rectX == null || rectY == null || rectWidth == null
                 || rectHeight == null || checkboxLabeledMethod == null) && !warnedAboutCheckboxReflection)
            {
                warnedAboutCheckboxReflection = true;
                Log.Warning("[Adaptive Storage Auto Select] The storage filter checkbox could not be attached to this ASGS UI version. "
                    + "RectCtor=" + (rectConstructor != null)
                    + ", X=" + (rectX != null)
                    + ", Y=" + (rectY != null)
                    + ", Width=" + (rectWidth != null)
                    + ", Height=" + (rectHeight != null)
                    + ", CheckboxLabeled=" + (checkboxLabeledMethod != null) + ".");
            }
        }

        private static MemberInfo FindRectMember(Type rectType, string name)
        {
            FieldInfo field = AccessTools.Field(rectType, name);
            if (field != null)
            {
                return field;
            }

            PropertyInfo property = AccessTools.Property(rectType, name);
            if (property != null && property.CanRead && property.GetIndexParameters().Length == 0)
            {
                return property;
            }

            return null;
        }

        private static float ReadRectValue(MemberInfo member, object rect)
        {
            if (member is FieldInfo field)
            {
                return Convert.ToSingle(field.GetValue(rect));
            }

            if (member is PropertyInfo property)
            {
                return Convert.ToSingle(property.GetValue(rect, null));
            }

            throw new InvalidOperationException("Unsupported Rect member: " + (member == null ? "<null>" : member.Name));
        }

        private static ThingDef GetStorageDef(object instance)
        {
            if (instance == null)
            {
                return null;
            }

            string[] preferredNames = { "def", "buildingDef", "thingDef", "storageDef", "targetDef" };
            foreach (string name in preferredNames)
            {
                ThingDef value = GetMember(instance, name) as ThingDef;
                if (value != null)
                {
                    return value;
                }
            }

            foreach (FieldInfo field in instance.GetType().GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (typeof(ThingDef).IsAssignableFrom(field.FieldType))
                {
                    ThingDef value = field.GetValue(instance) as ThingDef;
                    if (value != null)
                    {
                        Log.Warning("[Adaptive Storage Auto Select] Resolved storage ThingDef through field "
                            + field.Name + ".");
                        return value;
                    }
                }
            }

            foreach (PropertyInfo property in instance.GetType().GetProperties(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (property.GetIndexParameters().Length == 0
                    && typeof(ThingDef).IsAssignableFrom(property.PropertyType))
                {
                    try
                    {
                        ThingDef value = property.GetValue(instance, null) as ThingDef;
                        if (value != null)
                        {
                            Log.Warning("[Adaptive Storage Auto Select] Resolved storage ThingDef through property "
                                + property.Name + ".");
                            return value;
                        }
                    }
                    catch
                    {
                        // Ignore unrelated throwing properties while scanning the dialog.
                    }
                }
            }

            return null;
        }

        private static object GetFilterSession(object instance)
        {
            if (instance == null)
            {
                return null;
            }

            string[] preferredNames = { "filterSession", "editSession", "session" };
            foreach (string name in preferredNames)
            {
                object value = GetMember(instance, name);
                if (value != null && GetWorkingFilter(value) != null)
                {
                    return value;
                }
            }

            foreach (FieldInfo field in instance.GetType().GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.FieldType.Name.IndexOf("FilterEditSession", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    object value = field.GetValue(instance);
                    if (value != null)
                    {
                        return value;
                    }
                }
            }

            return null;
        }

        private static ThingFilter GetWorkingFilter(object filterSession)
        {
            if (filterSession == null)
            {
                return null;
            }

            if (filterSession is ThingFilter directFilter)
            {
                return directFilter;
            }

            string[] names = { "Working", "working", "filter", "Filter" };
            foreach (string name in names)
            {
                object value = GetMember(filterSession, name);
                if (value is ThingFilter thingFilter)
                {
                    return thingFilter;
                }
            }

            return null;
        }

        private static ThingFilter GetFixedStorageFilter(ThingDef storageDef)
        {
            object building = GetMember(storageDef, "building");
            if (building == null)
            {
                return null;
            }

            object fixedSettings = GetMember(building, "fixedStorageSettings");
            if (fixedSettings == null)
            {
                return null;
            }

            return GetMember(fixedSettings, "filter") as ThingFilter;
        }

        private static object GetMember(object instance, string name)
        {
            if (instance == null)
            {
                return null;
            }

            Type type = instance.GetType();
            FieldInfo field = AccessTools.Field(type, name);
            if (field != null)
            {
                return field.GetValue(instance);
            }

            PropertyInfo property = AccessTools.Property(type, name);
            if (property != null && property.GetIndexParameters().Length == 0)
            {
                return property.GetValue(instance, null);
            }

            return null;
        }

        private static bool IsAutoSelectEnabled(string storageDefName)
        {
            EnsureLists();
            return enabledStorageDefs.Contains(storageDefName, StringComparer.Ordinal);
        }

        private static void SetAutoSelectEnabled(string storageDefName, bool enabled)
        {
            EnsureLists();
            enabledStorageDefs.RemoveAll(name => string.Equals(name, storageDefName, StringComparison.Ordinal));
            if (enabled)
            {
                enabledStorageDefs.Add(storageDefName);
            }
        }

        private static bool ReconcileFilter(
            ThingDef storageDef,
            ThingFilter filter,
            List<ThingDef> currentDefs,
            HashSet<string> currentNames)
        {
            if (storageDef == null || filter == null)
            {
                return false;
            }

            HashSet<string> knownNames;
            bool hasSnapshot = TryGetKnownItemDefs(storageDef.defName, out knownNames);
            if (!hasSnapshot)
            {
                // First use (or a missing snapshot): apply the same selection as vanilla's Allow all button.
                filter.SetAllowAll(null, false);
                return true;
            }

            foreach (ThingDef itemDef in currentDefs)
            {
                if (!knownNames.Contains(itemDef.defName))
                {
                    // Only newly introduced storable defs are selected. Existing manual exclusions remain intact.
                    filter.SetAllow(itemDef, true);
                }
            }

            return !knownNames.SetEquals(currentNames);
        }

        private static List<ThingDef> GetCurrentStorableDefs(out HashSet<string> names)
        {
            names = new HashSet<string>(StringComparer.Ordinal);
            List<ThingDef> result = new List<ThingDef>();

            foreach (ThingDef itemDef in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (itemDef == null || string.IsNullOrEmpty(itemDef.defName) || !itemDef.EverStorable(true))
                {
                    continue;
                }

                if (names.Add(itemDef.defName))
                {
                    result.Add(itemDef);
                }
            }

            return result;
        }

        private static bool TryGetKnownItemDefs(string storageDefName, out HashSet<string> names)
        {
            EnsureLists();
            names = new HashSet<string>(StringComparer.Ordinal);
            string prefix = storageDefName + SnapshotRecordSeparator;

            foreach (string record in knownItemDefSnapshots)
            {
                if (record == null || !record.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string items = record.Substring(prefix.Length);
                if (!string.IsNullOrEmpty(items))
                {
                    if (items.StartsWith(EncodedSnapshotPrefix, StringComparison.Ordinal))
                    {
                        // Base64 keeps arbitrary ThingDef names safe for XML 1.0 serialization.
                        string encodedItems = items.Substring(EncodedSnapshotPrefix.Length);
                        if (!string.IsNullOrEmpty(encodedItems))
                        {
                            foreach (string encodedName in encodedItems.Split(SnapshotItemSeparator))
                            {
                                if (string.IsNullOrEmpty(encodedName))
                                {
                                    continue;
                                }

                                try
                                {
                                    names.Add(Encoding.UTF8.GetString(Convert.FromBase64String(encodedName)));
                                }
                                catch (FormatException)
                                {
                                    // Retain the value rather than treating a damaged snapshot as a first-use snapshot.
                                    names.Add(encodedName);
                                    LogOnce("invalid-snapshot-encoding-" + storageDefName,
                                        "[Adaptive Storage Auto Select] A stored item snapshot entry could not be decoded; "
                                        + "the original value was retained.");
                                }
                            }
                        }
                    }
                    else
                    {
                        // Read legacy in-memory snapshots. U+001F is not valid in XML 1.0 and is never written again.
                        foreach (string itemName in items.Split('\u001f'))
                        {
                            if (!string.IsNullOrEmpty(itemName))
                            {
                                names.Add(itemName);
                            }
                        }
                    }
                }

                return true;
            }

            return false;
        }

        private static void SetKnownItemDefs(string storageDefName, HashSet<string> names)
        {
            EnsureLists();
            string prefix = storageDefName + SnapshotRecordSeparator;
            knownItemDefSnapshots.RemoveAll(record => record != null && record.StartsWith(prefix, StringComparison.Ordinal));

            string serializedNames = EncodedSnapshotPrefix + string.Join(
                SnapshotItemSeparator.ToString(),
                names.OrderBy(name => name, StringComparer.Ordinal)
                    .Select(name => Convert.ToBase64String(Encoding.UTF8.GetBytes(name))));

            knownItemDefSnapshots.Add(prefix + serializedNames);
        }

        private static void SyncAllEnabledStorageFilters()
        {
            EnsureLists();
            if (enabledStorageDefs.Count == 0)
            {
                return;
            }

            List<ThingDef> currentDefs = GetCurrentStorableDefs(out HashSet<string> currentNames);
            bool settingsChanged = false;
            List<string> storageNames = new List<string>(enabledStorageDefs);

            foreach (string storageDefName in storageNames)
            {
                try
                {
                    ThingDef storageDef = DefDatabase<ThingDef>.AllDefsListForReading
                        .FirstOrDefault(def => def != null && def.defName == storageDefName);
                    if (storageDef == null)
                    {
                        // Keep the setting dormant; the storage def may return after a mod is re-enabled.
                        continue;
                    }

                    ThingFilter filter = GetFixedStorageFilter(storageDef);
                    if (filter == null)
                    {
                        continue;
                    }

                    bool changed = ReconcileFilter(storageDef, filter, currentDefs, currentNames);
                    if (!changed)
                    {
                        continue;
                    }

                    if (PersistFilterOverride(storageDef, filter))
                    {
                        SetKnownItemDefs(storageDefName, currentNames);
                        settingsChanged = true;
                    }
                }
                catch (Exception exception)
                {
                    LogOnce("sync-" + storageDefName,
                        "[Adaptive Storage Auto Select] Could not update storage " + storageDefName + ": " + exception);
                }
            }

            if (settingsChanged)
            {
                SaveAsgsSettings();
            }
        }

        private static bool PersistFilterOverride(ThingDef storageDef, ThingFilter filter)
        {
            try
            {
                Type modType = AccessTools.TypeByName(ModTypeName);
                Type codecType = AccessTools.TypeByName(FilterCodecTypeName);
                Type serializableFilterType = AccessTools.TypeByName(SerializableFilterTypeName);
                if (modType == null || codecType == null || serializableFilterType == null)
                {
                    return false;
                }

                FieldInfo settingsField = AccessTools.Field(modType, "settings");
                if (settingsField == null)
                {
                    return false;
                }

                object modInstance = settingsField.IsStatic ? null : FindModInstance(modType);
                object settings = settingsField.GetValue(modInstance);
                if (settings == null)
                {
                    return false;
                }

                FieldInfo overridesField = AccessTools.Field(settings.GetType(), "filterOverrides");
                if (overridesField == null)
                {
                    return false;
                }

                IDictionary overrides = overridesField.GetValue(settings) as IDictionary;
                if (overrides == null)
                {
                    Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(typeof(string), serializableFilterType);
                    overrides = (IDictionary)Activator.CreateInstance(dictionaryType);
                    overridesField.SetValue(settings, overrides);
                }

                MethodInfo capture = AccessTools.Method(
                    codecType,
                    "Capture",
                    new[] { typeof(ThingFilter), serializableFilterType });

                if (capture == null)
                {
                    return false;
                }

                object previous = overrides.Contains(storageDef.defName) ? overrides[storageDef.defName] : null;
                object captured = capture.Invoke(null, new[] { (object)filter, previous });
                if (captured == null)
                {
                    return false;
                }

                overrides[storageDef.defName] = captured;
                return true;
            }
            catch (Exception exception)
            {
                LogOnce("persist-filter", "[Adaptive Storage Auto Select] Could not persist the updated storage filter: " + exception);
                return false;
            }
        }

        private static object FindModInstance(Type modType)
        {
            foreach (Mod mod in LoadedModManager.ModHandles)
            {
                if (mod != null && mod.GetType() == modType)
                {
                    return mod;
                }
            }

            return null;
        }

        private static void SaveAsgsSettings()
        {
            try
            {
                Type modType = AccessTools.TypeByName(ModTypeName);
                MethodInfo writeSettings = modType == null ? null : AccessTools.Method(modType, "WriteSettingsNow");
                if (writeSettings == null)
                {
                    return;
                }

                object target = writeSettings.IsStatic ? null : FindModInstance(modType);
                writeSettings.Invoke(target, null);
            }
            catch (Exception exception)
            {
                LogOnce("save-settings", "[Adaptive Storage Auto Select] Could not save the ASGS settings: " + exception);
            }
        }

        private static void EnsureLists()
        {
            enabledStorageDefs ??= new List<string>();
            knownItemDefSnapshots ??= new List<string>();
        }

        private static void LogOnce(string key, string message)
        {
            if (loggedWarnings.Add(key))
            {
                Log.Warning(message);
            }
        }
    }
}
