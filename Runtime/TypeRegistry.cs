#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine.Scripting;

namespace TypeRegistries
{
    [Preserve]
    public abstract class TypeRegistry
    {
        public const string RootNamespace = nameof(TypeRegistries);

        /// <summary>
        /// The base type that this registry tracks derived types for.
        /// </summary>
        public abstract Type DerivedFrom { get; }

        /// <summary>
        /// Instantiates a new instance.
        /// </summary>
        public TypeRegistry()
        {
        }

        /// <summary>
        /// Overrides to exclude certain derived types from being registered.
        /// </summary>
        public virtual bool Exclude(Type derivedType)
        {
            return false;
        }

        /// <summary>
        /// Called after all types have been registered.
        /// </summary>
        public virtual void FinalizeRegistration()
        {
        }

        /// <summary>
        /// The path to the generated registry loader file.
        /// </summary>
        public string GetFileName()
        {
            return GetFileName(DerivedFrom);
        }

        public string GetTypeName()
        {
            return GetTypeName(DerivedFrom);
        }

        public string GetFullTypeName()
        {
            return GetFullTypeName(DerivedFrom);
        }

        /// <summary>
        /// The path to the generated registry loader file.
        /// </summary>
        public static string GetFileName(Type derivedFrom)
        {
            return $"Assets/Generated Code/{GetTypeName(derivedFrom)}.g.cs";
        }

        public static string GetTypeName(Type derivedFrom)
        {
            return $"{derivedFrom.Name}RegistryLoader";
        }

        public static string GetFullTypeName(Type derivedFrom)
        {
            return $"{RootNamespace}.{GetTypeName(derivedFrom)}";
        }
    }

    /// <summary>
    /// Stores all types that derive from <typeparamref name="T"/>, including abstract types.
    /// </summary>
    [Preserve]
    public abstract class TypeRegistry<T> : TypeRegistry where T : class
    {
        private static readonly List<Type> all = new();

        /// <summary>
        /// All <typeparamref name="T"/> types registered.
        /// </summary>
        public static IReadOnlyList<Type> RegisteredTypes => all;

        /// <summary>
        /// Amount of types registered.
        /// </summary>
        public static int Count => all.Count;

        public override Type DerivedFrom => typeof(T);

        /// <summary>
        /// Registers the given <typeparamref name="T"/>.
        /// </summary>
        public virtual void RegisterType(Type type)
        {
            ThrowIfNotDerivedFrom(type);
            ThrowIfAlreadyRegistered(type);

            all.Add(type);
        }

        /// <summary>
        /// Gets the index of the given <paramref name="type"/>.
        /// </summary>
        public static int IndexOf(Type type)
        {
            return all.IndexOf(type);
        }

        /// <summary>
        /// Gets the index of the given <typeparamref name="X"/>.
        /// </summary>
        public static int IndexOf<X>() where X : T
        {
            return IndexOf(typeof(X));
        }

        /// <summary>
        /// Checks if the given <paramref name="type"/> is registered.
        /// </summary>
        public static bool Contains(Type type)
        {
            return all.Contains(type);
        }

        /// <summary>
        /// Checks if the given type name="X"/> is registered.
        /// </summary>
        public static bool Contains<X>() where X : T
        {
            return all.Contains(typeof(X));
        }

        /// <summary>
        /// Retrieves a registered type at the given <paramref name="index"/>.
        /// </summary>
        public static Type GetType(int index)
        {
            ThrowIfOutOfRange(index);

            return all[index];
        }

        [Conditional("DEBUG")]
        private static void ThrowIfAlreadyRegistered(Type type)
        {
            if (all.Contains(type))
            {
                throw new InvalidOperationException($"Type {type.FullName} is already registered in the {typeof(T).FullName} registry");
            }
        }

        [Conditional("DEBUG")]
        private static void ThrowIfNotDerivedFrom(Type type)
        {
            if (!typeof(T).IsAssignableFrom(type))
            {
                throw new InvalidOperationException($"Type {type.FullName} does not derive from {typeof(T).FullName} and cannot be registered in its registry");
            }
        }

        [Conditional("DEBUG")]
        private static void ThrowIfOutOfRange(int index)
        {
            if (index < 0 || index >= all.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} is out of range for the {typeof(T).FullName} registry");
            }
        }
    }
}