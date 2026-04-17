# Generated Type Registries

Enables accessing specific types at runtime without reflection, compatible with IL2CPP and trimming.

### Installation

Use the following URL in Unity's package manager:
```
https://github.com/popcron/generated-type-registries.git
```

### Using

Create a type that contains all registered types by inheriting from `TypeRegistry<T>`:
```cs
public sealed class ItemTypesRegistry : TypeRegistry<IItem>
{
}
```

Then generate the code using the "Tools/Generate Type Registries" menu item:


Now all types can be accessed statically:
```cs
public interface IItem { }
public class Apple : IItem { }
public class Cherry : IItem { }

int appleIndex = ItemTypesRegistry.IndexOf<Apple>();
Type appleType = ItemTypesRegistry.GetType(appleIndex);
```