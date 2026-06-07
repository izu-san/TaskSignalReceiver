using System.Reflection;
using Game.Content.Features.Signals.Simulation;
using Game.Core.Simulation;

internal static class ReceiverConfigAccessor
{
    private static readonly FieldInfo Field = typeof(GlobalSignalReceiverSimulation).GetField(
        "Config",
        BindingFlags.Instance | BindingFlags.NonPublic);

    public static object GetValue(GlobalSignalReceiverSimulation simulation)
    {
        return Field.GetValue(simulation);
    }
}

internal static class ShapeIdManagerAccessor
{
    private static readonly FieldInfo Field = typeof(ShapeRegistry).GetField(
        "ShapeIdManager",
        BindingFlags.Instance | BindingFlags.NonPublic);

    public static IShapeIdManager Get(ShapeRegistry registry)
    {
        return (IShapeIdManager)Field.GetValue(registry);
    }
}
