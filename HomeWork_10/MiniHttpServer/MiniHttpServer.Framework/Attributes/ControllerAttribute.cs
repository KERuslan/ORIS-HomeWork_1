namespace MiniHttpServer.Framework.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ControllerAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Method)]
public sealed class GetAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Method)]
public sealed class PostAttribute : Attribute { }
