namespace TypeRegistries
{
    public static class Template
    {
        public const string Source = @"
// {{Header}}
namespace {{RootNamespace}}
{
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoad]
#endif
    [UnityEngine.Scripting.Preserve]
    [UnityEngine.DefaultExecutionOrder({{DefaultExecutionOrder}})]
    public static class {{RegistryLoaderTypeName}}
    {
        private static bool hasRegistered;

        static {{RegistryLoaderTypeName}}()
        {
            RegisterAllTypes();
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void InitializeOnEditorLoad()
        {
            RegisterAllTypes();
        }
#endif

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnRuntime()
        {
            RegisterAllTypes();
        }

        public static void RegisterAllTypes()
        {
            if (hasRegistered)
            {
                return;
            }

            hasRegistered = true;
            System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
            {{TypeRegistryFullName}} {{RegistryLocalVariable}} = new();
{{RegisterSourceCode}}
            {{RegistryLocalVariable}}.FinalizeRegistration();
            stopwatch.Stop();{{EndOfFunction}}
        }
    }
}";
    }
}