namespace BEShoe.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class SkipPermissionCheckAttribute : Attribute
    {
    }
}
