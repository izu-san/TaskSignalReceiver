using System;
using System.Reflection;
using Game.Content.Features.Signals.Simulation;
using Game.Core.Simulation;

internal static class ReceiverConfigAccessor
{
    private static readonly FieldInfo Field = ReflectionAccessorUtils.RequireField<GlobalSignalReceiverSimulation>("Config");

    public static object GetValue(GlobalSignalReceiverSimulation simulation)
    {
        return Field.GetValue(simulation);
    }
}

internal static class ShapeIdManagerAccessor
{
    private static readonly FieldInfo Field = ReflectionAccessorUtils.RequireField<ShapeRegistry>("ShapeIdManager");

    public static IShapeIdManager Get(ShapeRegistry registry)
    {
        return (IShapeIdManager)Field.GetValue(registry);
    }
}

internal static class ReflectionAccessorUtils
{
    public static FieldInfo RequireField<T>(string name)
    {
        FieldInfo field = typeof(T).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new MissingFieldException(typeof(T).FullName, name);
        }

        return field;
    }

    public static MethodInfo RequireMethod(Type type, string name, BindingFlags bindingFlags)
    {
        MethodInfo method = type.GetMethod(name, bindingFlags);
        if (method == null)
        {
            throw new MissingMethodException(type.FullName, name);
        }

        return method;
    }
}
