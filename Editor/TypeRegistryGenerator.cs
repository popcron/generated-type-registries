#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TypeRegistries
{
    [InitializeOnLoad]
    internal static class TypeRegistryGenerator
    {
        private static readonly List<TypeRegistryState> typeRegistries = CollectTypeRegistries();
        private static readonly MethodInfo addMenuItemMethod;

        static TypeRegistryGenerator()
        {
            BindingFlags methodFindFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Type menuType = Type.GetType("UnityEditor.Menu, UnityEditor.CoreModule") ?? throw new InvalidOperationException("Failed to find UnityEditor.Menu type");
            addMenuItemMethod = menuType.GetMethod("AddMenuItem", methodFindFlags) ?? throw new InvalidOperationException("Failed to find AddMenuItem method on UnityEditor.Menu type");
            RegisterMenuItems();
        }

        [InitializeOnLoadMethod, RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
        }

        [MenuItem("Tools/Generate Type Registries/All", false, 0)]
        private static void GenerateAll()
        {
            if (typeRegistries.Count == 0)
            {
                Debug.LogWarning("No TypeRegistries found to generate.");
            }
            else
            {
                if (WriteGeneratedFiles())
                {
                    AssetDatabase.Refresh();
                }
            }
        }

        private static List<TypeRegistryState> CollectTypeRegistries()
        {
            List<TypeRegistryState> typeRegistries = new();
            foreach (TypeRegistry typeRegistry in GetTypeRegistries())
            {
                Type derivedFrom = typeRegistry.DerivedFrom;
                TypeRegistryState registryState = new(typeRegistry);
                foreach (Type derivedType in TypeCache.GetTypesDerivedFrom(derivedFrom))
                {
                    if (registryState.typeRegistry.Exclude(derivedType))
                    {
                        continue;
                    }

                    TextValue fullName = new(GetCSharpTypeName(derivedType));
                    registryState.registeredTypes.Add(fullName);
                }

                typeRegistries.Add(registryState);
            }

            return typeRegistries;
        }

        private static void AddMenuItem(string name, string shortcut, bool @checked, int priority, Action execute)
        {
            AddMenuItem(name, shortcut, @checked, priority, execute, () => true);
        }

        private static void AddMenuItem(string name, string shortcut, bool @checked, int priority, Action execute, Func<bool> validate)
        {
            object[] parameters = new object[6];
            parameters[0] = name;
            parameters[1] = shortcut;
            parameters[2] = @checked;
            parameters[3] = priority;
            parameters[4] = execute;
            parameters[5] = validate;
            addMenuItemMethod.Invoke(null, parameters);
        }

        private static void RegisterMenuItems()
        {
            foreach (TypeRegistryState state in typeRegistries)
            {
                Type registryType = state.typeRegistry.GetType();
                string niceName = ObjectNames.NicifyVariableName(registryType.Name);
                string menuItemPath = $"Tools/Generate Type Registries/{niceName}";
                AddMenuItem(menuItemPath, "", false, 20, () =>
                {
                    if (WriteGeneratedFiles())
                    {
                        AssetDatabase.Refresh();
                    }
                });
            }
        }

        private static bool WriteGeneratedFiles()
        {
            bool changed = false;
            foreach (TypeRegistryState state in typeRegistries)
            {
                Type registryType = state.typeRegistry.GetType();
                string assetPath = state.typeRegistry.GetFileName();
                string directory = Directory.GetParent(assetPath)!.FullName;
                Directory.CreateDirectory(directory);
                string sourceCode = state.GenerateSourceCode();
                if (File.Exists(assetPath))
                {
                    string existingSourceCode = File.ReadAllText(assetPath);
                    if (existingSourceCode == sourceCode)
                    {
                        continue;
                    }
                }

                File.WriteAllText(assetPath, sourceCode);
                changed = true;
            }

            return changed;
        }

        private static IEnumerable<TypeRegistry> GetTypeRegistries()
        {
            foreach (Type registryType in TypeCache.GetTypesDerivedFrom<TypeRegistry>())
            {
                if (registryType.IsAbstract || registryType.IsInterface)
                {
                    continue;
                }

                TypeRegistry? newInstance = null;
                try
                {
                    newInstance = Activator.CreateInstance(registryType, true) as TypeRegistry;
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to create instance of {registryType.FullName}: {e}");
                }

                if (newInstance is not null)
                {
                    yield return newInstance;
                }
            }
        }

        public static string GetCSharpTypeName(Type type)
        {
            if (!type.IsGenericType)
            {
                return type.FullName;
            }

            string fullName = type.GetGenericTypeDefinition().FullName;
            int backtickIndex = fullName.IndexOf('`');
            string baseName = fullName.Substring(0, backtickIndex);
            int arity = type.GetGenericArguments().Length;
            return baseName + "<" + new string(',', arity - 1) + ">";
        }
    }
}